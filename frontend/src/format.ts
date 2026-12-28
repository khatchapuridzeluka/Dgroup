import type { Currency } from "./api/client";

const whole = new Intl.NumberFormat("en-US", { maximumFractionDigits: 0 });
const cents = new Intl.NumberFormat("en-US", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
const loose = new Intl.NumberFormat("en-US", { maximumFractionDigits: 2 });
const compact = new Intl.NumberFormat("en-US", { notation: "compact", maximumFractionDigits: 1 });
const rates = new Intl.NumberFormat("en-US", { minimumFractionDigits: 2, maximumFractionDigits: 4 });

const symbols: Record<Currency, string> = { GEL: "₾", USD: "$" };

export const symbol = (currency: Currency) => symbols[currency];

export const number = (value: number) => loose.format(value);

/** An exchange rate: "2.70" or "2.7025". */
export const rate = (value: number) => rates.format(value);

/** "$1,500" or "₾12.50"; without cents when there are none. */
export function money(amount: number, currency: Currency): string {
  const digits = (Number.isInteger(Math.round(amount * 100) / 100) ? whole : cents).format(Math.abs(amount));
  return `${amount < 0 ? "−" : ""}${symbols[currency]}${digits}`;
}

/** For headlines, where the cents only get in the way. */
export const roundMoney = (amount: number, currency: Currency) => money(Math.round(amount), currency);

export function shortMoney(amount: number, currency: Currency): string {
  const size = Math.abs(amount);
  if (size >= 1_000_000) {
    return `${symbols[currency]}${loose.format(Math.round(amount / 10_000) / 100)}M`;
  }

  return size >= 1_000 ? `${symbols[currency]}${whole.format(amount / 1_000)}K` : money(amount, currency);
}

/** Without the currency, where there is little room: "134K", "1.2M" or "450". */
export const shortNumber = (amount: number) => (Math.abs(amount) >= 1_000 ? compact : whole).format(amount);

/** A share of a whole: "17%", or "<1%" for what would look like nothing. */
export function percent(part: number, whole: number): string {
  const share = whole === 0 ? 0 : (part / whole) * 100;
  return share > 0 && share < 1 ? "<1%" : `${Math.round(share)}%`;
}

/** "2026-12-07" as "07.12.2026". */
export const date = (iso: string) => `${iso.slice(8, 10)}.${iso.slice(5, 7)}.${iso.slice(0, 4)}`;

export function dateTime(iso: string): string {
  const moment = new Date(iso);
  return `${date(localIso(moment))} ${String(moment.getHours()).padStart(2, "0")}:${String(moment.getMinutes()).padStart(2, "0")}`;
}

/** A date of the local calendar as the API writes it: "2026-12-07". */
export const localIso = (moment: Date) =>
  `${moment.getFullYear()}-${String(moment.getMonth() + 1).padStart(2, "0")}-${String(moment.getDate()).padStart(2, "0")}`;

export const today = () => localIso(new Date());

export const monthEnd = (month: string) => localIso(new Date(Number(month.slice(0, 4)), Number(month.slice(5, 7)), 0));

export function fileSize(bytes: number): string {
  if (bytes < 1024) {
    return `${bytes} B`;
  }

  if (bytes < 1024 * 1024) {
    return `${Math.round(bytes / 1024)} KB`;
  }

  return `${(bytes / 1024 / 1024).toFixed(1)} MB`;
}
