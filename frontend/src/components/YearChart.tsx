import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import type { Currency } from "../api/client";
import * as format from "../format";
import { useText } from "../text";
import { chart } from "../theme";

type YearRow = { month: number; before?: number; now?: number };

/** The newest year next to the one before it, month by month. */
export function YearChart({
  points,
  currency,
  height,
  onSelect,
}: {
  points: { month: string; spent: number }[];
  currency: Currency;
  height: number;
  onSelect: (month: string) => void;
}) {
  const t = useText();
  const year = Number(points.at(-1)?.month.slice(0, 4) ?? 0);
  const spent = new Map(points.map((point) => [point.month, point.spent]));
  const key = (inYear: number, month: number) => `${inYear}-${String(month).padStart(2, "0")}-01`;
  const rows: YearRow[] = Array.from({ length: 12 }, (_, index) => ({
    month: index + 1,
    before: spent.get(key(year - 1, index + 1)),
    now: spent.get(key(year, index + 1)),
  }));
  const hasBefore = rows.some((row) => row.before !== undefined);
  const series = [
    ...(hasBefore ? [{ name: "before" as const, year: year - 1, color: chart.axis }] : []),
    { name: "now" as const, year, color: chart.spent },
  ];
  return (
    <div style={{ height }} className="flex flex-col [&_.recharts-surface]:outline-none">
      <div className="flex gap-4 text-[13px] text-subtle">
        {series.map((one) => (
          <span key={one.name} className="flex items-center gap-1.5">
            <span className="h-2.5 w-2.5 rounded-[2px]" style={{ background: one.color }} aria-hidden />
            {one.year}
          </span>
        ))}
      </div>
      <div className="min-h-0 flex-1">
        <ResponsiveContainer width="100%" height="100%">
          <BarChart data={rows} barGap={2} barCategoryGap="22%" margin={{ top: 8, right: 4, bottom: 0, left: 0 }} accessibilityLayer>
            <CartesianGrid vertical={false} stroke={chart.grid} />
            <XAxis
              dataKey="month"
              axisLine={{ stroke: chart.grid }}
              tickLine={false}
              tick={{ fontSize: 12, fill: chart.axis }}
              tickFormatter={(month: number) => t.monthsShort[month - 1]}
            />
            <YAxis
              width={52}
              axisLine={false}
              tickLine={false}
              tickCount={5}
              tick={{ fontSize: 12, fill: chart.axis }}
              tickFormatter={(value: number) => format.shortMoney(value, currency)}
            />
            <Tooltip
              cursor={{ fill: chart.hover }}
              isAnimationActive={false}
              content={({ active, payload }) => {
                const row = active ? (payload[0]?.payload as YearRow | undefined) : undefined;
                return row === undefined ? null : (
                  <div className="rounded-md bg-surface px-3 py-2 shadow-overlay">
                    <div className="mb-1 text-xs text-faint">{t.months[row.month - 1]}</div>
                    {series.map((one) => (
                      <div key={one.name} className="flex items-center gap-2">
                        <span className="h-0.5 w-3 rounded-full" style={{ background: one.color }} aria-hidden />
                        <b className="num font-semibold">{format.roundMoney(row[one.name] ?? 0, currency)}</b>
                        <span className="text-xs text-subtle">{one.year}</span>
                      </div>
                    ))}
                  </div>
                );
              }}
            />
            {series.map((one) => (
              <Bar
                key={one.name}
                dataKey={one.name}
                fill={one.color}
                maxBarSize={20}
                radius={[4, 4, 0, 0]}
                isAnimationActive={false}
                className="cursor-pointer"
                onClick={(_, index) => onSelect(key(one.year, index + 1))}
              />
            ))}
          </BarChart>
        </ResponsiveContainer>
      </div>
    </div>
  );
}
