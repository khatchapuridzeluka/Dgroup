import type { ReactNode } from "react";
import { chart } from "../theme";

type RankedRow = { key: string; label: ReactNode; value: number; text: string; note?: string; isSelected?: boolean };

/** Amounts from the largest to the smallest on one baseline: name and figure over a thin bar, and the row is the button. */
export function RankedBars({ rows, label, onSelect, className = "" }: { rows: RankedRow[]; label: string; onSelect: (key: string) => void; className?: string }) {
  const largest = Math.max(1, ...rows.map((row) => row.value));
  const hasSelection = rows.some((row) => row.isSelected);
  return (
    <ul aria-label={label} className={`flex flex-col ${className}`}>
      {rows.map((row) => (
        <li key={row.key}>
          <button
            type="button"
            aria-pressed={row.isSelected}
            onClick={() => onSelect(row.key)}
            className={`w-full rounded px-2 py-1.5 text-left transition-colors duration-100 hover:bg-neutral ${row.isSelected ? "bg-brand-tint" : ""}`}
          >
            <span className="flex items-baseline justify-between gap-3">
              <span className="min-w-0 truncate text-[13px]">{row.label}</span>
              <span className="num shrink-0 text-[13px] font-medium">
                {row.note && <span className="mr-2 font-normal text-faint">{row.note}</span>}
                {row.text}
              </span>
            </span>
            <span className="mt-1 block h-1.5">
              <span
                className="block h-full min-w-0.5 rounded-r-full"
                style={{ width: `${Math.max(0, (row.value / largest) * 100)}%`, background: chart.spent, opacity: hasSelection && !row.isSelected ? 0.35 : 1 }}
              />
            </span>
          </button>
        </li>
      ))}
    </ul>
  );
}
