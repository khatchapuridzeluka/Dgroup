/** Remembers small choices of this browser. A browser may forbid storage, and then they last as long as the page. */
const memory = new Map<string, string>();

export function remember(key: string, value: string) {
  memory.set(key, value);
  try {
    localStorage.setItem(`silvermoon.${key}`, value);
  } catch {
    return;
  }
}

export function recall(key: string): string | null {
  try {
    return localStorage.getItem(`silvermoon.${key}`) ?? memory.get(key) ?? null;
  } catch {
    return memory.get(key) ?? null;
  }
}
