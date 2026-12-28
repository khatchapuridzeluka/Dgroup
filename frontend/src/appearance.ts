import { useSyncExternalStore } from "react";
import { recall, remember } from "./storage";

export const themes = ["light", "night", "silvermoon"] as const;

export type Theme = (typeof themes)[number];

const metaColor: Record<Theme, string> = { light: "#ffffff", night: "#16181c", silvermoon: "#1a1322" };

const listeners = new Set<() => void>();

function stored(): Theme {
  const value = recall("theme");
  return themes.includes(value as Theme) ? (value as Theme) : "light";
}

let current: Theme = stored();

function apply(theme: Theme) {
  const root = document.documentElement;
  if (theme === "light") {
    delete root.dataset.theme;
  } else {
    root.dataset.theme = theme;
  }
  document.querySelector('meta[name="theme-color"]')?.setAttribute("content", metaColor[theme]);
}

apply(current);

export function chooseTheme(theme: Theme) {
  current = theme;
  remember("theme", theme);
  apply(theme);
  listeners.forEach((listener) => {
    listener();
  });
}

export function useTheme(): Theme {
  return useSyncExternalStore(
    (listener) => {
      listeners.add(listener);
      return () => {
        listeners.delete(listener);
      };
    },
    () => current,
  );
}
