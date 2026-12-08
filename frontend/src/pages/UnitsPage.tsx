import { useState } from "react";
import { useSearchParams } from "react-router";
import { Plus } from "lucide-react";
import type { Unit, UnitRequest, UnitStatus, UnitType } from "../api/client";
import { useDeals, useUnits, useUpdateUnit } from "../api/hooks";
import { useChangedIds } from "../api/live";
import { Building, StatusLegend } from "../components/Building";
import { AmountCell } from "../components/cells";
import { useCreate } from "../components/CreateDialog";
import { unitLabel, useProjectId } from "../components/project";
import { RepriceDialog } from "../components/RepriceDialog";
import { StatusLozenge } from "../components/StatusLozenge";
import { Button, EmptyState, Figure, Loading, LoadError, PageHeader, Panel, Segmented, Strip } from "../components/ui";
import { UnitAnalytics } from "../components/UnitAnalytics";
import { UnitDrawer } from "../components/UnitDrawer";
import * as format from "../format";
import { recall, remember } from "../storage";
import { useText } from "../text";

type View = "building" | "list" | "charts";

const views: View[] = ["building", "list", "charts"];

export function UnitsPage() {
  const t = useText();
  const projectId = useProjectId();
  const create = useCreate();
  const list = useUnits(projectId);
  const deals = useDeals(projectId).data?.deals;
  const [params, setParams] = useSearchParams();
  const [view, setView] = useState<View>(() => views.find((option) => option === recall("units")) ?? "building");
  const [isRepricing, setIsRepricing] = useState(false);
  const status = params.get("status") as UnitStatus | null;
  const type = params.get("type") as UnitType | null;

  const set = (name: string, value: string | null) =>
    setParams((current) => {
      const next = new URLSearchParams(current);
      if (value === null) {
        next.delete(name);
      } else {
        next.set(name, value);
      }
      return next;
    });

  if (list.isPending) {
    return <Loading rows={10} />;
  }

  if (list.data === undefined) {
    return <LoadError onRetry={() => void list.refetch()} />;
  }

  const { units, types, floors } = list.data;
  const opened = units.find((unit) => unit.id === params.get("unit"));
  return (
    <div className="flex flex-col gap-5">
      <PageHeader
        title={t.units.title}
        actions={
          <>
            <Button onClick={() => setIsRepricing(true)}>{t.units.reprice}</Button>
            <Button icon={<Plus />} onClick={() => create({ kind: "unit" })}>
              {t.units.add}
            </Button>
          </>
        }
      />
      {units.length === 0 ? (
        <EmptyState title={t.units.emptyTitle} text={t.units.emptyText} />
      ) : (
        <>
          {view !== "charts" && (
            <Strip>
              {types.map((summary) => (
                <Figure
                  key={summary.type}
                  label={t.unitTypes[summary.type]}
                  value={t.units.soldOf(summary.sold, summary.count)}
                  note={`${t.unitStatus.Free}: ${summary.free}, ${format.roundMoney(summary.freeValue, "USD")}`}
                />
              ))}
              {types
                .filter((summary) => summary.type === "Apartment" && summary.averagePerM2 != null)
                .map((summary) => (
                  <Figure
                    key="average"
                    label={t.units.averageSold}
                    value={format.roundMoney(summary.averagePerM2!, "USD")}
                    note={`${t.units.areaValue(format.number(summary.soldArea))}, ${format.roundMoney(summary.soldValue, "USD")}`}
                  />
                ))}
            </Strip>
          )}
          <div className="flex flex-wrap items-center justify-between gap-3">
            {view === "charts" ? (
              <Segmented label={t.units.type} value={type ?? "Apartment"} onChange={(next) => set("type", next)} options={types.map((option) => ({ value: option.type, label: t.unitTypes[option.type] }))} />
            ) : (
              <StatusLegend units={units} status={status} onChange={(next) => set("status", next)} />
            )}
            <Segmented
              label={t.units.view}
              value={view}
              onChange={(next) => {
                remember("units", next);
                setView(next);
              }}
              options={[
                { value: "building", label: t.units.building },
                { value: "list", label: t.units.list },
                { value: "charts", label: t.analytics.title },
              ]}
            />
          </div>
          {view === "charts" ? (
            <UnitAnalytics units={units} type={type ?? "Apartment"} onOpen={(unit) => set("unit", unit.id)} />
          ) : view === "building" ? (
            <>
              <Building units={units} status={status} selectedId={opened?.id} onSelect={(unit) => set("unit", unit.id)} />
              <FloorsTable floors={floors} />
            </>
          ) : (
            <UnitList units={units} status={status} type={type} onType={(next) => set("type", next)} onOpen={(unit) => set("unit", unit.id)} />
          )}
        </>
      )}
      {opened && <UnitDrawer unit={opened} deal={deals?.find((deal) => deal.unitId === opened.id)} onClose={() => set("unit", null)} />}
      {isRepricing && <RepriceDialog onClose={() => setIsRepricing(false)} />}
    </div>
  );
}

function FloorsTable({ floors }: { floors: NonNullable<ReturnType<typeof useUnits>["data"]>["floors"] }) {
  const t = useText();
  return (
    <Panel title={t.units.byFloor}>
      <div className="overflow-x-auto px-4 pb-3 pt-1">
        <table className="sheet min-w-[680px]">
          <thead>
            <tr>
              <th>{t.units.floor}</th>
              <th className="right">{t.units.units}</th>
              <th className="right">{t.unitStatus.Sold}</th>
              <th className="right">{t.unitStatus.Free}</th>
              <th className="right">{t.units.area}</th>
              <th className="right">{t.units.soldValue}, $</th>
              <th className="right">{t.units.perM2}</th>
              <th className="right">{t.units.freeValue}, $</th>
            </tr>
          </thead>
          <tbody className="num">
            {floors.map((floor) => (
              <tr key={floor.floor ?? "none"}>
                <td>{floor.floor == null ? t.unitTypes.Parking : t.units.floorN(floor.floor)}</td>
                <td className="right">{floor.count}</td>
                <td className="right">{floor.sold}</td>
                <td className="right">{floor.free}</td>
                <td className="right">{floor.area === 0 ? "" : format.number(floor.area)}</td>
                <td className="right">{format.number(Math.round(floor.soldValue))}</td>
                <td className="right">{floor.averagePerM2 == null ? "" : format.number(Math.round(floor.averagePerM2))}</td>
                <td className="right">{format.number(Math.round(floor.freeValue))}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Panel>
  );
}

function UnitList({
  units,
  status,
  type,
  onType,
  onOpen,
}: {
  units: Unit[];
  status: UnitStatus | null;
  type: UnitType | null;
  onType: (type: UnitType | null) => void;
  onOpen: (unit: Unit) => void;
}) {
  const t = useText();
  const update = useUpdateUnit();
  const changed = useChangedIds();
  const shown = units.filter((unit) => (status === null || unit.status === status) && (type === null || unit.type === type));
  const save = (unit: Unit, change: Partial<UnitRequest>) =>
    update.mutate({
      id: unit.id,
      body: { type: unit.type, number: unit.number, floor: unit.floor, area: unit.area, price: unit.listPrice, note: unit.note, ...change },
    });
  return (
    <div>
      <Segmented
        label={t.units.type}
        value={type ?? "all"}
        onChange={(next) => onType(next === "all" ? null : next)}
        options={[
          { value: "all", label: t.common.all },
          ...(Object.keys(t.unitTypes) as UnitType[]).map((key) => ({ value: key, label: t.unitTypes[key] })),
        ]}
      />
      <div className="mt-3 overflow-x-auto xl:overflow-visible">
        <table className="sheet min-w-[820px]">
          <thead className="z-10 xl:sticky xl:top-0">
            <tr>
              <th className="w-44">{t.deals.unit}</th>
              <th className="w-36">{t.units.status}</th>
              <th className="right">{t.units.floor}</th>
              <th className="right">{t.units.area}</th>
              <th className="right">{t.units.price}</th>
              <th className="right">{t.units.perM2}</th>
              <th className="!pl-6">{t.units.buyer}</th>
              <th className="right">{t.units.remaining}, $</th>
            </tr>
          </thead>
          <tbody>
            {shown.map((unit) => (
              <tr key={unit.id} data-changed={changed.has(unit.id)} className="group">
                <td>
                  <button type="button" onClick={() => onOpen(unit)} className="font-medium text-brand hover:underline">
                    {unitLabel(t, unit)}
                  </button>
                </td>
                <td>
                  <StatusLozenge status={unit.status} />
                </td>
                <td className="right w-20">
                  <AmountCell optional label={t.units.floor} value={unit.floor ?? null} onSave={(floor) => save(unit, { floor })} />
                </td>
                <td className="right w-24">
                  <AmountCell optional label={t.units.area} value={unit.area ?? null} onSave={(area) => save(unit, { area })} />
                </td>
                <td className="right w-28 font-medium">
                  {unit.dealId == null ? (
                    <AmountCell optional label={t.units.price} value={unit.listPrice ?? null} onSave={(price) => save(unit, { price })} />
                  ) : (
                    <span className="num">{unit.price == null ? "" : format.number(unit.price)}</span>
                  )}
                </td>
                <td className="right num w-24 text-subtle">{unit.pricePerM2 == null ? "" : format.number(Math.round(unit.pricePerM2))}</td>
                <td className="max-w-0 truncate !pl-6">{unit.buyerName}</td>
                <td className="right num w-28">{unit.remaining ? format.number(unit.remaining) : ""}</td>
              </tr>
            ))}
          </tbody>
        </table>
        {shown.length === 0 && <EmptyState title={t.units.nothingFits} />}
      </div>
    </div>
  );
}
