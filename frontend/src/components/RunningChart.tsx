import { Area, AreaChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import type { Currency } from "../api/client";
import * as format from "../format";
import { monthName, useText } from "../text";
import { chart } from "../theme";
import { MonthTick } from "./MonthChart";

type RunningPoint = { month: string; value: number };

/** How the total grew, month after month. */
export function RunningChart({ points, currency, height }: { points: RunningPoint[]; currency: Currency; height: number }) {
  const t = useText();
  return (
    <div style={{ height }} className="[&_.recharts-surface]:outline-none">
      <ResponsiveContainer width="100%" height="100%">
        <AreaChart data={points} margin={{ top: 8, right: 12, bottom: 0, left: 0 }} accessibilityLayer>
          <CartesianGrid vertical={false} stroke={chart.grid} />
          <XAxis dataKey="month" axisLine={{ stroke: chart.grid }} tickLine={false} interval="preserveStartEnd" minTickGap={6} height={36} tick={<MonthTick first={points[0]?.month} />} />
          <YAxis
            width={52}
            axisLine={false}
            tickLine={false}
            tickCount={5}
            tick={{ fontSize: 12, fill: chart.axis }}
            tickFormatter={(value: number) => format.shortMoney(value, currency)}
          />
          <Tooltip
            cursor={{ stroke: chart.axis }}
            isAnimationActive={false}
            content={({ active, payload }) => {
              const point = active ? (payload[0]?.payload as RunningPoint | undefined) : undefined;
              return point === undefined ? null : (
                <div className="rounded-md bg-surface px-3 py-2 shadow-overlay">
                  <div className="text-xs text-faint">{monthName(t, point.month)}</div>
                  <b className="num font-semibold">{format.roundMoney(point.value, currency)}</b>
                </div>
              );
            }}
          />
          <Area
            dataKey="value"
            type="linear"
            stroke={chart.spent}
            strokeWidth={2}
            fill={chart.spent}
            fillOpacity={0.08}
            dot={points.length === 1}
            activeDot={{ r: 4, stroke: "var(--color-surface)", strokeWidth: 2 }}
            isAnimationActive={false}
          />
        </AreaChart>
      </ResponsiveContainer>
    </div>
  );
}
