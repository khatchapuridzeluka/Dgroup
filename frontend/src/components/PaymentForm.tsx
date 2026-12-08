import { type FormEvent, useState } from "react";
import type { PaymentMethod, PaymentRequest } from "../api/client";
import { useDeals } from "../api/hooks";
import * as format from "../format";
import { useText } from "../text";
import { formError } from "./formError";
import { AmountInput, DateInput } from "./inputs";
import { Picker } from "./Picker";
import { unitLabel, useProjectId } from "./project";
import { Field, FormProblem, Input, Select } from "./ui";

export function PaymentForm({
  id,
  dealId: givenDealId,
  error,
  onSubmit,
}: {
  id: string;
  dealId?: string;
  error: unknown;
  onSubmit: (dealId: string, request: PaymentRequest) => void;
}) {
  const t = useText();
  const deals = useDeals(useProjectId()).data?.deals ?? [];
  const [dealId, setDealId] = useState<string | null>(givenDealId ?? null);
  const [amount, setAmount] = useState<number | null>(null);
  const [date, setDate] = useState<string | null>(format.today());
  const [method, setMethod] = useState<PaymentMethod | "">("");
  const [note, setNote] = useState("");
  const [isDealMissing, setIsDealMissing] = useState(false);
  const deal = deals.find((known) => known.id === dealId);
  const errors = formError(t, error);

  const submit = (event: FormEvent) => {
    event.preventDefault();
    if (dealId === null) {
      setIsDealMissing(true);
      return;
    }

    onSubmit(dealId, { amount: amount ?? 0, date, method: method === "" ? null : method, note });
  };

  return (
    <form id={id} onSubmit={submit} className="grid gap-4 sm:grid-cols-2">
      <Field
        label={t.deals.paymentFor}
        required
        className="sm:col-span-2"
        error={isDealMissing && dealId === null ? t.deals.chooseBuyer : undefined}
        hint={deal === undefined ? undefined : `${t.deals.remaining}: ${format.money(deal.remaining, "USD")}`}
      >
        {(field) => (
          <Picker
            {...field}
            data-autofocus
            placeholder={t.deals.chooseBuyer}
            value={dealId}
            onChange={setDealId}
            options={[...deals]
              .sort((a, b) => Number(b.remaining > 0) - Number(a.remaining > 0))
              .map((option) => ({
                id: option.id,
                label: `${option.buyerName}, ${unitLabel(t, { type: option.unitType, number: option.unitNumber })}`,
                hint: option.isPaid ? t.deals.paidUp : format.money(option.remaining, "USD"),
              }))}
          />
        )}
      </Field>
      <Field label={`${t.common.amount}, $`} required error={errors.at("AmountRequired")}>
        {(field) => <AmountInput {...field} data-autofocus={givenDealId !== undefined} value={amount} onChange={setAmount} />}
      </Field>
      <Field label={t.common.date} error={errors.at("DateInvalid")}>
        {(field) => <DateInput {...field} value={date} onChange={setDate} />}
      </Field>
      <Field label={t.common.method}>
        {(field) => (
          <Select {...field} value={method} onChange={(event) => setMethod(event.target.value as PaymentMethod | "")}>
            <option value="">{t.common.noMethod}</option>
            {(Object.keys(t.method) as PaymentMethod[]).map((key) => (
              <option key={key} value={key}>
                {t.method[key]}
              </option>
            ))}
          </Select>
        )}
      </Field>
      <Field label={t.common.note} error={errors.at("TextTooLong")}>
        {(field) => <Input {...field} value={note} onChange={(event) => setNote(event.target.value)} />}
      </Field>
      <FormProblem text={errors.rest()} />
    </form>
  );
}
