import { localIso } from "./format";

/**
 * Reads an amount the way people type it: 1500, 1 500, 1,500.50, 1.500, 1500,5. Like in Excel it may be a small sum:
 * 12*35+100. Returns null when it is not a number. An exchange rate has more digits than money, so there 2.705 is no 2,705.
 */
export function parseAmount(text: string, digits = 2): number | null {
  const compact = text.replace(/[\s₾$=]/g, "").replace(/−/g, "-");
  if (compact === "") {
    return null;
  }

  const tokens = compact.match(/[\d.,]+|[-+*/()]/g);
  if (tokens === null || tokens.join("") !== compact) {
    return null;
  }

  let position = 0;
  const value = sum();
  const scale = 10 ** digits;
  return position === tokens.length && Number.isFinite(value) ? Math.round(value * scale) / scale : null;

  function sum(): number {
    let total = product();
    while (tokens![position] === "+" || tokens![position] === "-") {
      total = tokens![position++] === "+" ? total + product() : total - product();
    }
    return total;
  }

  function product(): number {
    let total = factor();
    while (tokens![position] === "*" || tokens![position] === "/") {
      total = tokens![position++] === "*" ? total * factor() : total / factor();
    }
    return total;
  }

  function factor(): number {
    const token = tokens![position++];
    if (token === "-") {
      return -factor();
    }

    if (token === "(") {
      const inner = sum();
      return tokens![position++] === ")" ? inner : NaN;
    }

    return token === undefined ? NaN : plainNumber(token, digits);
  }
}

const Thousands = /^[1-9]\d{0,2}(\.\d{3})+$/;

function plainNumber(text: string, digits: number): number {
  const comma = text.lastIndexOf(",");
  const dot = text.lastIndexOf(".");
  if (comma >= 0 && dot >= 0) {
    return Number(comma > dot ? text.replace(/\./g, "").replace(",", ".") : text.replace(/,/g, ""));
  }

  if (comma >= 0) {
    const isThousands = text.length - comma === 4 || text.split(",").length > 2;
    return Number(text.replace(/,/g, isThousands ? "" : "."));
  }

  return Number(digits < 3 && Thousands.test(text) ? text.replace(/\./g, "") : text);
}

/** Reads 7, 7.12, 07.12.26 and 07.12.2026; what is left out comes from today. Returns an ISO date, or null when it is none. */
export function parseDate(text: string, now = new Date()): string | null {
  const parts = text.trim().split(/[^\d]+/).filter(Boolean).map(Number);
  if (parts.length === 0 || parts.length > 3) {
    return null;
  }

  const day = parts[0];
  const month = parts[1] ?? now.getMonth() + 1;
  const year = parts[2] === undefined ? now.getFullYear() : parts[2] < 100 ? 2000 + parts[2] : parts[2];
  const date = new Date(year, month - 1, day);
  return date.getFullYear() === year && date.getMonth() === month - 1 && date.getDate() === day ? localIso(date) : null;
}

export function addDays(iso: string, days: number): string {
  return localIso(new Date(Number(iso.slice(0, 4)), Number(iso.slice(5, 7)) - 1, Number(iso.slice(8, 10)) + days));
}
