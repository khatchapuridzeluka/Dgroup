import type { UnitStatus } from "./api/client";

export const chart = {
  spent: "#0c66e4",
  received: "#22a06b",
  grid: "#ebecf0",
  axis: "#626f86",
  hover: "#f1f2f4",
};

export const statusStyle: Record<UnitStatus, { cell: string; dot: string }> = {
  Free: { cell: "border-good bg-white text-good-ink hover:bg-good-tint", dot: "border border-good bg-white" },
  Sold: { cell: "border-brand-soft bg-brand-tint text-brand-strong hover:bg-brand-soft", dot: "bg-brand-soft" },
  Reserved: { cell: "border-warn-soft bg-warn-tint text-warn-ink hover:bg-warn-soft", dot: "bg-warn-soft" },
  Barter: { cell: "border-barter-soft bg-barter-tint text-barter-ink hover:bg-barter-soft", dot: "bg-barter-soft" },
};

/** The same states as solid marks in charts, always with their name next to them. */
export const statusColor: Record<UnitStatus, string> = { Sold: "#0c66e4", Reserved: "#cf9f02", Barter: "#8270db", Free: "#22a06b" };

/** The colours a category can have; the server keeps only the name. */
export const categoryColors = {
  blue: "#388bff",
  teal: "#2898bd",
  green: "#22a06b",
  lime: "#6a9a23",
  yellow: "#cf9f02",
  orange: "#e56910",
  red: "#e2483d",
  magenta: "#cd519d",
  purple: "#8270db",
  gray: "#8590a2",
} as const;

export const categoryColor = (name: string | undefined): string =>
  categoryColors[name as keyof typeof categoryColors] ?? categoryColors.gray;
