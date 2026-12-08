import { type FormEvent, useState } from "react";
import type { Deal, DealKind, DealRequest } from "../api/client";
import { useUnits } from "../api/hooks";
import * as format from "../format";
import { useText } from "../text";
import { formError } from "./formError";
import { AmountInput, DateInput } from "./inputs";
import { Picker } from "./Picker";
import { unitLabel, useProjectId } from "./project";
import { Checkbox, Field, FormProblem, Input, Segmented, Textarea } from "./ui";

/** Sells, reserves or barters a unit, or changes such a deal. Without a unit given, a free one is chosen first. */
export function DealForm({
  id,
  deal,
  unitId: givenUnitId,
  error,
  onSubmit,
}: {
  id: string;
  deal?: Deal;
  unitId?: string;
  error: unknown;
  onSubmit: (unitId: string, request: DealRequest) => void;
}) {
  const t = useText();
  const units = useUnits(useProjectId()).data?.units ?? [];
  const free = units.filter((unit) => unit.status === "Free");
  const [unitId, setUnitId] = useState<string | null>(deal?.unitId ?? givenUnitId ?? null);
  const unit = units.find((known) => known.id === unitId);
  const [kind, setKind] = useState<DealKind>(deal?.kind ?? "Sale");
  const [buyerName, setBuyerName] = useState(deal?.buyerName ?? "");
  const [phone, setPhone] = useState(deal?.phone ?? "");
  const [price, setPrice] = useState<number | null>(deal?.price ?? unit?.listPrice ?? null);
  const [signedOn, setSignedOn] = useState<string | null>(deal === undefined ? format.today() : (deal.signedOn ?? null));
  const [firstPayment, setFirstPayment] = useState<number | null>(null);
  const [isMortgage, setIsMortgage] = useState(deal?.isMortgage ?? false);
  const [isRegistered, setIsRegistered] = useState(deal?.isRegistered ?? false);
  const [note, setNote] = useState(deal?.note ?? "");
  const [isUnitMissing, setIsUnitMissing] = useState(false);
  const errors = formError(t, error);

  const submit = (event: FormEvent) => {
    event.preventDefault();
    if (unitId === null) {
      setIsUnitMissing(true);
      return;
    }

    onSubmit(unitId, {
      kind,
      buyerName,
      phone,
      price: price ?? 0,
      signedOn,
      isMortgage,
      isRegistered,
      note,
      firstPayment: firstPayment === null ? null : { amount: firstPayment, date: signedOn },
    });
  };

  return (
    <form id={id} onSubmit={submit} className="grid gap-4 sm:grid-cols-2">
      {deal === undefined && givenUnitId === undefined && (
        <Field label={t.deals.unit} required className="sm:col-span-2" error={isUnitMissing && unitId === null ? t.deals.chooseUnit : errors.at("UnitHasDeal")}>
          {(field) => (
            <Picker
              {...field}
              data-autofocus
              placeholder={free.length === 0 ? t.deals.noFree : t.deals.chooseUnit}
              value={unitId}
              onChange={(next) => {
                setUnitId(next);
                setPrice(units.find((known) => known.id === next)?.listPrice ?? price);
              }}
              options={free.map((option) => ({
                id: option.id,
                label: unitLabel(t, option),
                hint: [option.area && t.units.areaValue(format.number(option.area)), option.price && format.roundMoney(option.price, "USD")].filter(Boolean).join(", "),
              }))}
            />
          )}
        </Field>
      )}
      <div className="sm:col-span-2">
        <Segmented
          label={t.deals.kind}
          value={kind}
          onChange={setKind}
          options={(Object.keys(t.dealKind) as DealKind[]).map((key) => ({ value: key, label: t.dealKind[key] }))}
        />
      </div>
      <Field label={t.deals.buyer} required error={errors.at("BuyerRequired")}>
        {(field) => (
          <Input {...field} data-autofocus={givenUnitId !== undefined || deal !== undefined} value={buyerName} onChange={(event) => setBuyerName(event.target.value)} />
        )}
      </Field>
      <Field label={t.deals.phone}>{(field) => <Input {...field} inputMode="tel" value={phone} onChange={(event) => setPhone(event.target.value)} />}</Field>
      <Field
        label={t.deals.price}
        required={kind === "Sale"}
        error={errors.at("PriceInvalid")}
        hint={price !== null && unit?.area ? t.units.perM2Value(format.roundMoney(price / unit.area, "USD")) : undefined}
      >
        {(field) => <AmountInput {...field} value={price} onChange={setPrice} />}
      </Field>
      <Field label={t.deals.signedOn} error={errors.at("DateInvalid")}>
        {(field) => <DateInput {...field} value={signedOn} onChange={setSignedOn} />}
      </Field>
      {deal === undefined && (
        <Field label={t.deals.firstPayment} error={errors.at("AmountRequired")}>
          {(field) => <AmountInput {...field} value={firstPayment} onChange={setFirstPayment} />}
        </Field>
      )}
      <div className="flex flex-wrap items-end gap-x-6 gap-y-2 pb-1.5">
        <Checkbox label={t.deals.mortgage} checked={isMortgage} onChange={(event) => setIsMortgage(event.target.checked)} />
        <Checkbox label={t.deals.registered} checked={isRegistered} onChange={(event) => setIsRegistered(event.target.checked)} />
      </div>
      <Field label={t.common.note} className="sm:col-span-2" error={errors.at("TextTooLong")}>
        {(field) => <Textarea {...field} rows={2} value={note} onChange={(event) => setNote(event.target.value)} />}
      </Field>
      <FormProblem text={errors.rest()} />
    </form>
  );
}
