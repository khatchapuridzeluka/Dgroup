import { useState } from "react";
import { Bar, BarChart, CartesianGrid, Cell, ReferenceLine, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { ChartColumn, Table2 } from "lucide-react";
import type { Currency } from "../api/client";
import * as format from "../format";
import { monthName, useText } from "../text";
import { chart } from "../theme";
import { IconButton } from "./ui";

type MonthPoint = { month: string; spent: number; received?: number };

/** Columns per month, one series or two. Pressing a month opens its records; the same numbers are there as a table. */
export function MonthChart({
  points,
  currency,
  height,
  withReceived,
  average,
  isTable,
  selected,
  isReceived,
  onSelect,
}: {
  points: MonthPoint[];
  currency: Currency;
  height: number;
  withReceived?: boolean;
  average?: { value: number; label: string };
  isTable?: boolean;
  /** The month that stays bright while the others fade. */
  selected?: string;
  /** The one series is money that came in, not money spent. */
  isReceived?: boolean;
  onSelect?: (month: string) => void;
}) {
  const t = useText();
  const main = isReceived ? { label: t.overview.receivedSeries, color: chart.received } : { label: t.overview.spentSeries, color: chart.spent };
  if (isTable) {
    return (
      <div className="overflow-y-auto" style={{ height }}>
        <table className="sheet">
          <thead className="sticky top-0">
            <tr>
              <th>{t.overview.month}</th>
              <th className="right">{main.label}</th>
              {withReceived && <th className="right">{t.overview.receivedSeries}</th>}
            </tr>
          </thead>
          <tbody>
            {[...points].reverse().map((point) => (
              <tr key={point.month}>
                <td>
                  {onSelect ? (
                    <button type="button" className="text-brand hover:underline" onClick={() => onSelect(point.month)}>
                      {monthName(t, point.month)}
                    </button>
                  ) : (
                    monthName(t, point.month)
                  )}
                </td>
                <td className="right num">{format.roundMoney(point.spent, currency)}</td>
                {withReceived && <td className="right num">{format.roundMoney(point.received ?? 0, currency)}</td>}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    );
  }

  return (
    <div style={{ height }} className="[&_.recharts-surface]:outline-none">
      <ResponsiveContainer width="100%" height="100%">
        <BarChart
          data={points}
          barGap={2}
          barCategoryGap="22%"
          margin={{ top: 8, right: 4, bottom: 0, left: 0 }}
          accessibilityLayer
          onClick={(state) => {
            if (state.activeLabel !== undefined) {
              onSelect?.(String(state.activeLabel));
            }
          }}
          style={{ cursor: onSelect ? "pointer" : "default" }}
        >
          <CartesianGrid vertical={false} stroke={chart.grid} />
          <XAxis
            dataKey="month"
            axisLine={{ stroke: chart.grid }}
            tickLine={false}
            interval="preserveStartEnd"
            minTickGap={6}
            height={36}
            tick={<MonthTick first={points[0]?.month} />}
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
            content={({ active, payload }) =>
              active && payload.length > 0 ? <MonthTooltip point={payload[0].payload as MonthPoint} currency={currency} main={main} withReceived={withReceived} /> : null
            }
          />
          {average && average.value > 0 && (
            <ReferenceLine
              y={average.value}
              stroke={chart.axis}
              strokeWidth={1}
              label={{ value: average.label, position: "insideTopRight", fontSize: 12, fill: chart.axis }}
            />
          )}
          <Bar dataKey="spent" fill={main.color} maxBarSize={24} radius={[4, 4, 0, 0]} isAnimationActive={false}>
            {selected !== undefined && points.map((point) => <Cell key={point.month} fillOpacity={point.month === selected ? 1 : 0.35} />)}
          </Bar>
          {withReceived && <Bar dataKey="received" fill={chart.received} maxBarSize={24} radius={[4, 4, 0, 0]} isAnimationActive={false} />}
        </BarChart>
      </ResponsiveContainer>
    </div>
  );
}

export function MonthTick({ x, y, payload, first }: { x?: number; y?: number; payload?: { value: string }; first?: string }) {
  const t = useText();
  const month = payload?.value ?? "";
  const hasYear = month === first || month.slice(5, 7) === "01";
  return (
    <text x={x} y={(y ?? 0) + 10} textAnchor="middle" fontSize={12} fill={chart.axis}>
      <tspan x={x}>{t.monthsShort[Number(month.slice(5, 7)) - 1]}</tspan>
      {hasYear && (
        <tspan x={x} dy={14} fontWeight={600}>
          {month.slice(0, 4)}
        </tspan>
      )}
    </text>
  );
}

function MonthTooltip({
  point,
  currency,
  main,
  withReceived,
}: {
  point: MonthPoint;
  currency: Currency;
  main: { label: string; color: string };
  withReceived?: boolean;
}) {
  const t = useText();
  const rows = [
    { ...main, value: point.spent },
    ...(withReceived ? [{ label: t.overview.receivedSeries, value: point.received ?? 0, color: chart.received }] : []),
  ];
  return (
    <div className="rounded-md bg-surface px-3 py-2 shadow-overlay">
      <div className="mb-1 text-xs text-faint">
        {t.months[Number(point.month.slice(5, 7)) - 1]} {point.month.slice(0, 4)}
      </div>
      {rows.map((row) => (
        <div key={row.label} className="flex items-center gap-2">
          <span className="h-0.5 w-3 rounded-full" style={{ background: row.color }} aria-hidden />
          <b className="num font-semibold">{format.roundMoney(row.value, currency)}</b>
          <span className="text-xs text-subtle">{row.label}</span>
        </div>
      ))}
    </div>
  );
}

export function ChartLegend() {
  const t = useText();
  return (
    <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-[13px] text-subtle">
      <span className="flex items-center gap-1.5">
        <span className="h-2.5 w-2.5 rounded-[2px]" style={{ background: chart.spent }} aria-hidden />
        {t.overview.spentSeries}
      </span>
      <span className="flex items-center gap-1.5">
        <span className="h-2.5 w-2.5 rounded-[2px]" style={{ background: chart.received }} aria-hidden />
        {t.overview.receivedSeries}
      </span>
    </div>
  );
}

export function useTableToggle() {
  const t = useText();
  const [isTable, setIsTable] = useState(false);
  return {
    isTable,
    toggle: (
      <IconButton
        label={isTable ? t.common.showChart : t.common.showTable}
        icon={isTable ? <ChartColumn /> : <Table2 />}
        onClick={() => setIsTable(!isTable)}
      />
    ),
  };
}
