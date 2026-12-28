import { useEffect, useState } from "react";
import type { UnitType } from "../api/client";
import { useReprice, useUnits } from "../api/hooks";
import * as format from "../format";
import { errorText, useText } from "../text";
import { AmountInput } from "./inputs";
import { useProjectId } from "./project";
import { showToast } from "./toasts";
import { Button, Field, FormProblem, Modal, Segmented, Select } from "./ui";

/** A new price per square metre for the free units, with the value before and after while it is typed. */
export function RepriceDialog({ onClose }: { onClose: () => void }) {
  const t = useText();
  const projectId = useProjectId();
  const units = useUnits(projectId).data?.units ?? [];
  const preview = useReprice(projectId);
  const apply = useReprice(projectId);
  const [type, setType] = useState<Exclude<UnitType, "Parking">>("Apartment");
  const [floor, setFloor] = useState("");
  const [price, setPrice] = useState<number | null>(null);
  const floors = [...new Set(units.filter((unit) => unit.type === type && unit.status === "Free").map((unit) => unit.floor))].filter((known) => known != null).sort((a, b) => a - b);
  const request = { type, floor: floor === "" ? null : Number(floor), pricePerM2: price ?? 0 };
  const previewAsync = preview.mutate;

  useEffect(() => {
    if (price !== null && price > 0) {
      previewAsync({ type, floor: floor === "" ? null : Number(floor), pricePerM2: price, preview: true });
    }
  }, [type, floor, price, previewAsync]);

  const result = price !== null && price > 0 ? preview.data : undefined;
  return (
    <Modal
      title={t.units.reprice}
      onClose={onClose}
      footer={
        <>
          <Button variant="subtle" onClick={onClose}>
            {t.common.cancel}
          </Button>
          <Button
            variant="primary"
            disabled={result === undefined || result.count === 0 || apply.isPending}
            onClick={() =>
              void apply.mutateAsync({ ...request, preview: false }).then(({ count }) => {
                showToast({ tone: "good", text: t.units.repriced(count) });
                onClose();
              })
            }
          >
            {t.units.applyPrice}
          </Button>
        </>
      }
    >
      <p className="mb-4 text-subtle">{t.units.repriceText}</p>
      <div className="grid gap-4 sm:grid-cols-2">
        <div className="sm:col-span-2">
          <Segmented
            label={t.units.type}
            value={type}
            onChange={(next) => {
              setType(next);
              setFloor("");
            }}
            options={[
              { value: "Apartment", label: t.unitTypes.Apartment },
              { value: "Commercial", label: t.unitTypes.Commercial },
            ]}
          />
        </div>
        <Field label={t.units.newPerM2} required>
          {(field) => <AmountInput {...field} data-autofocus value={price} onChange={setPrice} />}
        </Field>
        <Field label={t.units.floor}>
          {(field) => (
            <Select {...field} value={floor} onChange={(event) => setFloor(event.target.value)}>
              <option value="">{t.units.allFloors}</option>
              {floors.map((option) => (
                <option key={option} value={option}>
                  {t.units.floorN(option)}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <FormProblem text={apply.error ? errorText(t, apply.error) : undefined} />
      </div>
      {result && (
        <dl className="mt-5 grid grid-cols-3 gap-px overflow-hidden rounded-lg border border-line bg-line">
          {[
            { label: t.units.before, value: result.valueBefore },
            { label: t.units.after, value: result.valueAfter },
            { label: t.units.difference, value: result.valueAfter - result.valueBefore },
          ].map((row) => (
            <div key={row.label} className="bg-surface px-3 py-2.5">
              <dt className="text-xs text-faint">{row.label}</dt>
              <dd className="mt-0.5 font-semibold">{format.roundMoney(row.value, "USD")}</dd>
            </div>
          ))}
          <div className="col-span-3 bg-sunken px-3 py-2 text-[13px] text-subtle">
            {t.units.willChange(result.count)}, {t.units.areaValue(format.number(result.area))}
          </div>
        </dl>
      )}
    </Modal>
  );
}
