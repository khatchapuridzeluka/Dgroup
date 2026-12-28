import { CartesianGrid, ResponsiveContainer, Scatter, ScatterChart, Tooltip, XAxis, YAxis, ZAxis } from "recharts";
import type { Unit, UnitStatus } from "../api/client";
import * as format from "../format";
import { useText } from "../text";
import { chart, statusColor } from "../theme";
import { unitLabel } from "./project";

const shapes = { Sold: "circle", Free: "diamond", Reserved: "square", Barter: "triangle" } as const;
const symbols: Record<UnitStatus, string> = { Sold: "●", Free: "◆", Reserved: "■", Barter: "▲" };

type UnitPoint = { area: number; pricePerM2: number; unit: Unit };

/** Every unit as a dot: further right is larger, higher is dearer per square metre. The state has its own shape as well as colour. */
export function UnitScatter({ units, height, onOpen }: { units: Unit[]; height: number; onOpen: (unit: Unit) => void }) {
  const t = useText();
  const used = (["Sold", "Reserved", "Barter", "Free"] as const).filter((status) => units.some((unit) => unit.status === status));
  const prices = units.map((unit) => unit.pricePerM2!);
  const lowest = Math.floor(Math.min(...prices) / 100);
  const ticks = Array.from({ length: Math.max(1, Math.ceil(Math.max(...prices) / 100) - lowest) + 1 }, (_, index) => (lowest + index) * 100);
  const axis = { axisLine: { stroke: chart.grid }, tickLine: false, tick: { fontSize: 12, fill: chart.axis } };
  return (
    <div className="[&_.recharts-surface]:outline-none">
      <div className="flex flex-wrap gap-x-4 gap-y-1 text-[13px] text-subtle">
        {used.map((status) => (
          <span key={status} className="flex items-center gap-1.5">
            <span style={{ color: statusColor[status] }} aria-hidden>
              {symbols[status]}
            </span>
            {t.unitStatus[status]}
          </span>
        ))}
      </div>
      <div style={{ height }}>
        <ResponsiveContainer width="100%" height="100%">
          <ScatterChart margin={{ top: 12, right: 12, bottom: 0, left: 0 }}>
            <CartesianGrid stroke={chart.grid} />
            <XAxis {...axis} type="number" dataKey="area" domain={[(low: number) => Math.floor(low / 10) * 10, (high: number) => Math.ceil(high / 10) * 10]} tickFormatter={(area: number) => t.units.areaValue(format.number(area))} />
            <YAxis
              {...axis}
              type="number"
              dataKey="pricePerM2"
              width={52}
              ticks={ticks}
              domain={[ticks[0], ticks[ticks.length - 1]]}
              tickFormatter={(price: number) => format.roundMoney(price, "USD")}
            />
            <ZAxis range={[110, 110]} />
            <Tooltip
              cursor={false}
              isAnimationActive={false}
              content={({ active, payload }) => {
                const unit = active ? (payload[0]?.payload as UnitPoint | undefined)?.unit : undefined;
                return unit === undefined ? null : (
                  <div className="rounded-md bg-surface px-3 py-2 shadow-overlay">
                    <b className="font-semibold">{unitLabel(t, unit)}</b>
                    <span className="ml-2 text-subtle">{t.unitStatus[unit.status]}</span>
                    <div className="num">{t.units.perM2Value(format.roundMoney(unit.pricePerM2!, "USD"))}</div>
                    <div className="num text-subtle">
                      {t.units.areaValue(format.number(unit.area!))}, {format.roundMoney(unit.price!, "USD")}
                    </div>
                  </div>
                );
              }}
            />
            {used.map((status) => (
              <Scatter
                key={status}
                data={units.filter((unit) => unit.status === status).map((unit): UnitPoint => ({ area: unit.area!, pricePerM2: unit.pricePerM2!, unit }))}
                fillOpacity={0.75}
                fill={statusColor[status]}
                stroke="var(--color-surface)"
                shape={shapes[status]}
                className="cursor-pointer"
                isAnimationActive={false}
                onClick={(point) => onOpen((point.payload as UnitPoint).unit)}
              />
            ))}
          </ScatterChart>
        </ResponsiveContainer>
      </div>
    </div>
  );
}
