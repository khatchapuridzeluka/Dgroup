import { Check } from "lucide-react";
import type { Unit, UnitStatus } from "../api/client";
import * as format from "../format";
import { useText } from "../text";
import { statusStyle } from "../theme";
import { unitLabel } from "./project";

const Statuses: UnitStatus[] = ["Sold", "Free", "Reserved", "Barter"];

/**
 * The building as it stands: its floors one over the other and every unit as wide as its area, so the drawing has the
 * real proportions. The ground is the thick line; the parking is under it. A sold unit's bar shows how much is paid.
 */
export function Building({
  units,
  small,
  selectedId,
  status,
  onSelect,
}: {
  units: Unit[];
  small?: boolean;
  selectedId?: string | null;
  status?: UnitStatus | null;
  onSelect: (unit: Unit) => void;
}) {
  const t = useText();
  const above = units.filter((unit) => unit.type !== "Parking");
  const parking = units.filter((unit) => unit.type === "Parking");
  const floors = [...new Set(above.map((unit) => unit.floor ?? 0))].sort((a, b) => b - a);
  return (
    <div className={small ? "" : "overflow-x-auto pb-1"}>
      <div className={small ? "" : "min-w-[860px]"}>
        {above.length > 0 && (
          <div className="flex">
            <div className={`shrink-0 ${small ? "w-6" : "w-9"}`} />
            <div className="h-1 flex-1 rounded-t-sm bg-brand-deep" aria-hidden />
          </div>
        )}
        {floors.map((floor) => (
          <div key={floor} className={`flex ${small ? "mt-[3px]" : "mt-1"}`}>
            <div className={`num flex shrink-0 items-center text-faint ${small ? "w-6 text-xs" : "w-9 font-medium"}`} title={t.units.floorN(floor)}>
              {floor === 0 ? "" : floor}
            </div>
            <div className={`flex min-w-0 flex-1 ${small ? "gap-[3px]" : "gap-1"}`}>
              {above
                .filter((unit) => (unit.floor ?? 0) === floor)
                .map((unit) => (
                  <UnitCell key={unit.id} unit={unit} small={small} isSelected={unit.id === selectedId} isDimmed={status != null && unit.status !== status} onSelect={onSelect} />
                ))}
            </div>
          </div>
        ))}
        {above.length > 0 && <div className={`h-[3px] bg-ink ${small ? "mt-[3px]" : "mt-1"}`} aria-hidden />}
        {parking.length > 0 && (
          <div className={`flex ${small ? "mt-[3px]" : "mt-1"}`}>
            <div className={`flex shrink-0 items-center text-faint ${small ? "w-6 text-xs" : "w-9 font-medium"}`} title={t.unitTypes.Parking}>
              P
            </div>
            <div className={`grid min-w-0 flex-1 gap-[3px] ${small ? "[grid-template-columns:repeat(16,minmax(0,1fr))]" : "[grid-template-columns:repeat(31,minmax(0,1fr))]"}`}>
              {parking.map((unit) => (
                <button
                  key={unit.id}
                  type="button"
                  title={unitTitle(t, unit)}
                  onClick={() => onSelect(unit)}
                  className={`num flex items-center justify-center rounded-[2px] border text-[10px] leading-none transition-colors duration-100 ${small ? "h-4" : "h-6 text-[11px]"} ${
                    statusStyle[unit.status].cell
                  } ${unit.id === selectedId ? "outline-2 outline-brand" : ""} ${status != null && unit.status !== status ? "opacity-25" : ""}`}
                >
                  <span className={small ? "sr-only" : ""}>{unit.number}</span>
                </button>
              ))}
            </div>
          </div>
        )}
      </div>
    </div>
  );
}

function unitTitle(t: ReturnType<typeof useText>, unit: Unit): string {
  return [
    unitLabel(t, unit),
    t.unitStatus[unit.status],
    unit.area && t.units.areaValue(format.number(unit.area)),
    unit.price && format.roundMoney(unit.price, "USD"),
    unit.buyerName,
    unit.paidPercent != null && t.units.paidPercent(unit.paidPercent),
  ]
    .filter(Boolean)
    .join(", ");
}

function UnitCell({
  unit,
  small,
  isSelected,
  isDimmed,
  onSelect,
}: {
  unit: Unit;
  small?: boolean;
  isSelected: boolean;
  isDimmed: boolean;
  onSelect: (unit: Unit) => void;
}) {
  const t = useText();
  const isPaid = unit.paidPercent === 100;
  return (
    <button
      type="button"
      title={unitTitle(t, unit)}
      aria-label={unitTitle(t, unit)}
      onClick={() => onSelect(unit)}
      style={{ flexGrow: unit.area ?? 50 }}
      className={`relative flex min-w-0 basis-0 flex-col overflow-hidden rounded-[3px] border text-left transition-colors duration-100 ${
        small ? "h-8 items-center justify-center" : "h-[76px] px-2 pb-3 pt-1.5"
      } ${statusStyle[unit.status].cell} ${isSelected ? "outline-2 outline-offset-1 outline-brand" : ""} ${isDimmed ? "opacity-25" : ""}`}
    >
      {small ? (
        <span className="num text-[11px] font-medium leading-none">{unit.number}</span>
      ) : (
        <>
          <span className="flex w-full items-center justify-between gap-1">
            <b className="num text-[15px] font-semibold leading-5">{unit.number}</b>
            {isPaid && <Check className="h-3.5 w-3.5 shrink-0" aria-hidden />}
          </span>
          <span className="w-full truncate text-xs text-ink">{unit.buyerName ?? (unit.price ? format.roundMoney(unit.price, "USD") : t.unitStatus[unit.status])}</span>
          <span className="num w-full truncate text-[11px] leading-4 text-faint">{unit.area ? t.units.areaValue(format.number(unit.area)) : ""}</span>
        </>
      )}
      {unit.paidPercent != null && (
        <span className={`absolute inset-x-0 bottom-0 bg-brand-soft ${small ? "h-[3px]" : "h-1"}`} aria-hidden>
          <span className="block h-full bg-brand" style={{ width: `${unit.paidPercent}%` }} />
        </span>
      )}
    </button>
  );
}

/** What the colours mean, with how many units have each; pressing one shows only those. */
export function StatusLegend({ units, status, onChange }: { units: Unit[]; status?: UnitStatus | null; onChange?: (status: UnitStatus | null) => void }) {
  const t = useText();
  return (
    <div className="flex flex-wrap gap-x-1 gap-y-1">
      {Statuses.map((option) => {
        const count = units.filter((unit) => unit.status === option).length;
        const content = (
          <>
            <span className={`h-3 w-3 shrink-0 rounded-[3px] ${statusStyle[option].dot}`} aria-hidden />
            {t.unitStatus[option]} <b className="num font-semibold text-ink">{count}</b>
          </>
        );
        if (count === 0) {
          return null;
        }

        return onChange === undefined ? (
          <span key={option} className="flex items-center gap-1.5 pr-2 text-[13px] text-subtle">
            {content}
          </span>
        ) : (
          <button
            key={option}
            type="button"
            aria-pressed={status === option}
            onClick={() => onChange(status === option ? null : option)}
            className={`flex h-8 items-center gap-1.5 rounded-md px-2 text-[13px] text-subtle transition-colors duration-100 hover:bg-neutral ${status === option ? "bg-brand-tint" : ""}`}
          >
            {content}
          </button>
        );
      })}
    </div>
  );
}
