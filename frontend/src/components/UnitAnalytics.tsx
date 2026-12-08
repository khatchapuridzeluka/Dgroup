import type { ReactNode } from "react";
import type { Unit, UnitGroup, UnitStatus, UnitType } from "../api/client";
import { useUnitAnalytics } from "../api/hooks";
import * as format from "../format";
import { useText } from "../text";
import { chart, statusColor } from "../theme";
import { unitLabel, useProjectId } from "./project";
import { RankedBars } from "./RankedBars";
import { SplitBar, Swatch } from "./SplitBar";
import { EmptyState, Figure, Loading, LoadError, Panel, Strip } from "./ui";
import { UnitScatter } from "./UnitScatter";

const ShownDebts = 10;
const statuses: UnitStatus[] = ["Sold", "Reserved", "Barter", "Free"];

const count = (group: UnitGroup, status: UnitStatus) => ({ Sold: group.sold, Reserved: group.reserved, Barter: group.barter, Free: group.free })[status];

/** One type of unit as charts: what it brings, and how the status and the price go with the floor and the size. */
export function UnitAnalytics({ units, type, onOpen }: { units: Unit[]; type: UnitType; onOpen: (unit: Unit) => void }) {
  const t = useText();
  const analytics = useUnitAnalytics(useProjectId(), type);
  const shown = units.filter((unit) => unit.type === type);

  if (analytics.isPending) {
    return <Loading rows={10} />;
  }

  if (analytics.data === undefined) {
    return <LoadError onRetry={() => void analytics.refetch()} />;
  }

  if (shown.length === 0) {
    return <EmptyState title={t.units.nothingFits} />;
  }

  const data = analytics.data;
  const money = (value: number) => format.roundMoney(value, "USD");
  const possible = data.received + data.remaining + data.freeValue;
  const income = [
    { label: t.unitCharts.received, value: data.received, color: chart.received },
    { label: t.unitCharts.owed, value: data.remaining, color: chart.spent },
    { label: t.unitCharts.free, value: data.freeValue, color: chart.axis },
  ];
  const debts = shown.filter((unit) => (unit.remaining ?? 0) > 0).sort((a, b) => b.remaining! - a.remaining!);
  const priced = shown.filter((unit) => unit.area != null && unit.pricePerM2 != null);
  const floors = data.floors.map((group) => ({ group, label: t.unitCharts.floor(group.floor!) }));
  const sizes = data.sizes.map((group) => ({ group, label: t.unitCharts.size(group.fromArea ?? null, group.toArea ?? null) }));
  return (
    <>
      <Strip>
        <Figure label={t.unitCharts.possible} value={money(possible)} note={t.unitCharts.possibleNote} />
        {statuses
          .filter((status) => count(data.all, status) > 0)
          .map((status) => (
            <Figure key={status} label={t.unitStatus[status]} value={count(data.all, status)} note={format.percent(count(data.all, status), shown.length)} />
          ))}
      </Strip>
      {(data.all.soldPerM2 != null || data.all.freePerM2 != null) && (
        <Strip>
          {data.all.soldPerM2 != null && <Figure label={t.unitCharts.soldPerM2} value={money(data.all.soldPerM2)} note={t.unitCharts.perM2} />}
          {data.all.freePerM2 != null && <Figure label={t.unitCharts.freePerM2} value={money(data.all.freePerM2)} note={t.unitCharts.perM2} />}
          {data.lowestSoldPerM2 != null && data.highestSoldPerM2 != null && (
            <Figure label={t.unitCharts.range} value={`${money(data.lowestSoldPerM2)} – ${money(data.highestSoldPerM2)}`} note={t.unitCharts.perM2} />
          )}
        </Strip>
      )}

      <Panel title={t.unitCharts.income} note={t.unitCharts.incomeNote}>
        <div className="p-4">
          <SplitBar parts={income} />
        </div>
      </Panel>

      {priced.length > 0 && (
        <Panel title={t.unitCharts.scatter} note={t.unitCharts.scatterNote}>
          <div className="p-4 pt-2">
            <UnitScatter height={300} units={priced} onOpen={onOpen} />
          </div>
        </Panel>
      )}

      {floors.length > 0 && (
        <div className="grid gap-5 lg:grid-cols-2">
          <GroupPanel title={t.unitCharts.byFloor} rows={floors} />
          {sizes.length > 0 && <GroupPanel title={t.unitCharts.bySize} rows={sizes} />}
        </div>
      )}

      {debts.length > 0 && (
        <Panel title={t.unitCharts.debts} note={t.unitCharts.debtsNote}>
          <div className="p-2">
            <RankedBars
              className="lg:block lg:columns-2 lg:gap-6 [&>li]:break-inside-avoid"
              label={t.unitCharts.debts}
              rows={debts.slice(0, ShownDebts).map((unit) => ({
                key: unit.id,
                label: `${unitLabel(t, unit)}, ${unit.buyerName}`,
                value: unit.remaining!,
                text: money(unit.remaining!),
                note: t.units.paidPercent(unit.paidPercent ?? 0),
              }))}
              onSelect={(id) => onOpen(debts.find((unit) => unit.id === id)!)}
            />
          </div>
        </Panel>
      )}
    </>
  );
}

/** Per floor or size: how many are in each state, and the price of a square metre sold and asked. */
function GroupPanel({ title, rows }: { title: string; rows: { group: UnitGroup; label: ReactNode }[] }) {
  const t = useText();
  const used = statuses.filter((status) => rows.some((row) => count(row.group, status) > 0));
  const price = (value: number | null | undefined) => (value == null ? "–" : format.roundMoney(value, "USD"));
  return (
    <Panel title={title}>
      <div className="px-4 pb-3 pt-2">
        <div className="mb-1 flex flex-wrap gap-x-4 gap-y-1 text-[13px] text-subtle">
          {used.map((status) => (
            <span key={status} className="flex items-center gap-1.5">
              <Swatch color={statusColor[status]} />
              {t.unitStatus[status]}
            </span>
          ))}
        </div>
        <table className="sheet">
          <thead>
            <tr>
              <th className="max-sm:hidden" />
              <th className="w-full" />
              <th className="right max-sm:!whitespace-normal">{t.unitCharts.soldShort}</th>
              <th className="right max-sm:!whitespace-normal">{t.unitCharts.askedShort}</th>
            </tr>
          </thead>
          <tbody>
            {rows.map(({ group, label }, index) => (
              <tr key={index}>
                <td className="whitespace-nowrap max-sm:hidden">{label}</td>
                <td className="max-sm:py-1">
                  <span className="mb-0.5 block text-[13px] sm:hidden">{label}</span>
                  <span className="flex h-5 gap-0.5">
                    {used
                      .filter((status) => count(group, status) > 0)
                      .map((status) => (
                        <span
                          key={status}
                          title={`${t.unitStatus[status]}: ${count(group, status)}`}
                          className="num flex min-w-0 items-center justify-center rounded-[3px] text-xs font-medium text-white"
                          style={{ flex: `${count(group, status)} 1 0`, background: statusColor[status] }}
                        >
                          {count(group, status)}
                        </span>
                      ))}
                  </span>
                </td>
                <td className="right num">{price(group.soldPerM2)}</td>
                <td className="right num">{price(group.freePerM2)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Panel>
  );
}
