import { useSyncExternalStore } from "react";

export type Toast = {
  id: number;
  text: string;
  tone: "good" | "bad" | "info";
  action?: { label: string; run: () => void };
};

const ShortMs = 4_000;
const LongMs = 9_000;
const MaxToasts = 4;

let toasts: readonly Toast[] = [];
let lastId = 0;
const listeners = new Set<() => void>();

function set(next: readonly Toast[]) {
  toasts = next;
  listeners.forEach((listener) => listener());
}

export function dismissToast(id: number) {
  set(toasts.filter((toast) => toast.id !== id));
}

/** Shows a short message in the corner. One with an action, such as undoing a deletion, stays longer. */
export function showToast(toast: Omit<Toast, "id">) {
  const id = ++lastId;
  set([...toasts, { ...toast, id }].slice(-MaxToasts));
  setTimeout(() => dismissToast(id), toast.action || toast.tone === "bad" ? LongMs : ShortMs);
}

export const useToasts = () =>
  useSyncExternalStore(
    (listener) => {
      listeners.add(listener);
      return () => listeners.delete(listener);
    },
    () => toasts,
  );
