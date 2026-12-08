import { type FormEvent, useState } from "react";
import type { Unit, UnitRequest, UnitType } from "../api/client";
import { useUnits } from "../api/hooks";
import * as format from "../format";
import { useText } from "../text";
import { formError } from "./formError";
import { AmountInput } from "./inputs";
import { useProjectId } from "./project";
import { Field, FormProblem, Segmented, Textarea } from "./ui";

export function UnitForm({
  id,
  unit,
  error,
  onSubmit,
}: {
  id: string;
  unit?: Partial<Unit>;
  error: unknown;
  onSubmit: (request: UnitRequest) => void;
}) {
  const t = useText();
  const units = useUnits(useProjectId()).data?.units ?? [];
  const nextNumber = (type: UnitType) => Math.max(0, ...units.filter((known) => known.type === type).map((known) => known.number)) + 1;
  const [type, setType] = useState<UnitType>(unit?.type ?? "Apartment");
  const [number, setNumber] = useState<number | null>(unit?.number ?? null);
  const [floor, setFloor] = useState<number | null>(unit?.floor ?? null);
  const [area, setArea] = useState<number | null>(unit?.area ?? null);
  const [price, setPrice] = useState<number | null>(unit?.listPrice ?? null);
  const [note, setNote] = useState(unit?.note ?? "");
  const errors = formError(t, error);

  const submit = (event: FormEvent) => {
    event.preventDefault();
    onSubmit({ type, number: number ?? (unit?.id === undefined ? nextNumber(type) : 0), floor, area, price, note });
  };

  return (
    <form id={id} onSubmit={submit} className="grid gap-4 sm:grid-cols-2">
      <div className="sm:col-span-2">
        <Segmented
          label={t.units.type}
          value={type}
          onChange={setType}
          options={(Object.keys(t.unitType) as UnitType[]).map((key) => ({ value: key, label: t.unitType[key] }))}
        />
      </div>
      <Field label={t.units.number} required error={errors.at("UnitNumberTaken", "NumberInvalid")}>
        {(field) => <AmountInput {...field} data-autofocus placeholder={unit?.id === undefined ? String(nextNumber(type)) : undefined} value={number} onChange={setNumber} />}
      </Field>
      <Field label={t.units.floor}>{(field) => <AmountInput {...field} value={floor} onChange={setFloor} />}</Field>
      <Field label={t.units.area} error={errors.at("AreaInvalid")}>
        {(field) => <AmountInput {...field} value={area} onChange={setArea} />}
      </Field>
      <Field
        label={t.units.price}
        error={errors.at("PriceInvalid")}
        hint={price !== null && area !== null && area > 0 ? t.units.perM2Value(format.roundMoney(price / area, "USD")) : undefined}
      >
        {(field) => <AmountInput {...field} value={price} onChange={setPrice} />}
      </Field>
      <Field label={t.common.note} className="sm:col-span-2" error={errors.at("TextTooLong")}>
        {(field) => <Textarea {...field} rows={2} value={note} onChange={(event) => setNote(event.target.value)} />}
      </Field>
      <FormProblem text={errors.rest()} />
    </form>
  );
}
