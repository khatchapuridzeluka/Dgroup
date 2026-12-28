import { useLayoutEffect, useRef } from "react";
import type { Currency } from "../api/client";
import * as format from "../format";
import { monthName, useText } from "../text";
import { chart } from "../theme";

/** Categories down, months across: the darker the cell, the more was spent. Every amount is also written in its cell. */
export function CategoryMonths({
  categories,
  months,
  cells,
  currency,
  onSelect,
}: {
  categories: { id: string; name: string; value: number }[];
  months: string[];
  cells: { categoryId: string; month: string; value: number }[];
  currency: Currency;
  onSelect: (categoryId: string, month: string) => void;
}) {
  const t = useText();
  const box = useRef<HTMLDivElement>(null);
  useLayoutEffect(() => {
    box.current?.scrollTo({ left: box.current.scrollWidth });
  }, [months.length]);
  const values = new Map(cells.map((cell) => [cell.categoryId + cell.month, cell.value]));
  const largest = Math.max(1, ...cells.map((cell) => cell.value));
  return (
    <div ref={box} className="relative overflow-x-auto pb-4 pr-4 pt-2">
      <table className="w-full border-separate border-spacing-0.5 text-xs">
        <thead>
          <tr>
            <th className="sticky left-0 z-10 bg-surface pl-4" />
            {months.map((month, index) => (
              <th key={month} scope="col" className="min-w-11 px-0.5 pb-1 align-bottom font-normal text-faint">
                {(index === 0 || month.slice(5, 7) === "01") && <b className="block font-semibold">{month.slice(0, 4)}</b>}
                {t.monthsShort[Number(month.slice(5, 7)) - 1]}
              </th>
            ))}
            <th scope="col" className="pb-1 pl-3 text-right align-bottom font-semibold text-subtle">
              {t.analytics.sum}
            </th>
          </tr>
        </thead>
        <tbody>
          {categories.map((category) => (
            <tr key={category.id}>
              <th scope="row" className="sticky left-0 z-10 max-w-28 truncate bg-surface pl-4 pr-2 text-left text-[13px] font-normal sm:max-w-56" title={category.name}>
                {category.name}
              </th>
              {months.map((month) => {
                const value = values.get(category.id + month) ?? 0;
                const strength = value <= 0 ? 0 : 8 + 92 * Math.sqrt(value / largest);
                const name = `${category.name}, ${monthName(t, month)}: ${format.roundMoney(value, currency)}`;
                return (
                  <td key={month} className="p-0">
                    {value === 0 ? (
                      <span className="block h-7 rounded-[3px] bg-sunken" />
                    ) : (
                      <button
                        type="button"
                        title={name}
                        aria-label={name}
                        onClick={() => onSelect(category.id, month)}
                        className={`num block h-7 w-full rounded-[3px] px-0.5 text-[11px] outline-offset-1 hover:outline-2 hover:outline-focus ${strength > 60 ? "text-on-brand" : "text-ink"}`}
                        style={{ background: `color-mix(in srgb, ${chart.spent} ${strength}%, var(--color-surface))` }}
                      >
                        {format.shortNumber(value)}
                      </button>
                    )}
                  </td>
                );
              })}
              <td className="num whitespace-nowrap pl-3 text-right text-[13px] font-medium">{format.roundMoney(category.value, currency)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
