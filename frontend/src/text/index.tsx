import { createContext, type ReactNode, use, useEffect, useMemo, useState } from "react";
import { ApiError } from "../api/client";
import { recall, remember } from "../storage";
import { en } from "./en";
import { type Dictionary, ka } from "./ka";

type Language = "ka" | "en";

const dictionaries: Record<Language, Dictionary> = { ka, en };

let current: Dictionary = dictionaries[recall("language") === "en" ? "en" : "ka"];

/** The texts of the chosen language where there is no component to ask for them. */
export const currentText = () => current;

const TextContext = createContext<{ t: Dictionary; language: Language; switchLanguage: () => void }>({
  t: ka,
  language: "ka",
  switchLanguage: () => undefined,
});

export function TextProvider({ children }: { children: ReactNode }) {
  const [language, setLanguage] = useState<Language>(() => (recall("language") === "en" ? "en" : "ka"));
  useEffect(() => {
    document.documentElement.lang = language;
    current = dictionaries[language];
  }, [language]);

  const value = useMemo(
    () => ({
      t: dictionaries[language],
      language,
      switchLanguage: () => {
        const next = language === "ka" ? "en" : "ka";
        remember("language", next);
        setLanguage(next);
      },
    }),
    [language],
  );
  return <TextContext value={value}>{children}</TextContext>;
}

export const useText = () => use(TextContext).t;

export const useLanguage = () => use(TextContext);

/** The text for a failed request: the dictionary's when the server gave a code, otherwise that the server is off. */
export function errorText(t: Dictionary, error: unknown): string {
  if (error instanceof ApiError) {
    return error.code === undefined ? (error.status >= 500 ? t.common.serverOff : error.message) : t.errors[error.code];
  }

  return t.common.serverOff;
}

export const monthName = (t: Dictionary, iso: string) => `${t.monthsShort[Number(iso.slice(5, 7)) - 1]} ${iso.slice(0, 4)}`;
