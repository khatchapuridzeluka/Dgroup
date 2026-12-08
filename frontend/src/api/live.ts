import { HubConnectionBuilder, LogLevel } from "@microsoft/signalr";
import { useEffect, useSyncExternalStore } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { clientId, type DataChange } from "./client";

export type LiveState = "connecting" | "live" | "offline";

const HighlightMs = 2_400;
const RetryMs = 4_000;

let state: LiveState = "connecting";
let changed: ReadonlySet<string> = new Set();
const listeners = new Set<() => void>();

function notify() {
  listeners.forEach((listener) => listener());
}

function subscribe(listener: () => void) {
  listeners.add(listener);
  return () => listeners.delete(listener);
}

function setState(next: LiveState) {
  state = next;
  notify();
}

function highlight(ids: string[]) {
  changed = new Set([...changed, ...ids]);
  notify();
  setTimeout(() => {
    changed = new Set([...changed].filter((id) => !ids.includes(id)));
    notify();
  }, HighlightMs);
}

export const useLiveState = () => useSyncExternalStore(subscribe, () => state);

/** The ids of the records that changed a moment ago, here or in another window; their rows light up. */
export const useChangedIds = () => useSyncExternalStore(subscribe, () => changed);

/** Keeps this window in step with the others: after every change anywhere, what is on the screen is read again. */
export function useLiveUpdates(onForeignChange: (change: DataChange) => void) {
  const queryClient = useQueryClient();
  useEffect(() => {
    let isOpen = true;
    const connection = new HubConnectionBuilder()
      .withUrl("/api/live")
      .withAutomaticReconnect({ nextRetryDelayInMilliseconds: () => RetryMs })
      .configureLogging(LogLevel.None)
      .build();
    const refresh = () => queryClient.invalidateQueries({ queryKey: ["projects"] });

    connection.on("changed", (change: DataChange) => {
      highlight(change.recordIds);
      if (change.clientId !== clientId) {
        void refresh();
        onForeignChange(change);
      }
    });
    connection.on("rates", () => void refresh());
    connection.onreconnecting(() => setState("offline"));
    connection.onreconnected(() => {
      setState("live");
      void refresh();
    });

    const start = async () => {
      while (isOpen) {
        try {
          await connection.start();
          setState("live");
          return;
        } catch {
          if (isOpen) {
            setState("offline");
            await new Promise((resolve) => setTimeout(resolve, RetryMs));
          }
        }
      }
    };
    void start();
    return () => {
      isOpen = false;
      void connection.stop();
    };
  }, [queryClient, onForeignChange]);
}
