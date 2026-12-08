import { type FormEvent, useState } from "react";
import type { BudgetItemRequest, BudgetStatus, Currency } from "../api/client";
import { useText } from "../text";
import { formError } from "./formError";
import { AmountInput, CurrencyToggle } from "./inputs";
import { Field, FormProblem, Input, Select, Textarea } from "./ui";

export function BudgetForm({ id, error, onSubmit }: { id: string; error: unknown; onSubmit: (request: BudgetItemRequest) => void }) {
  const t = useText();
  const [name, setName] = useState("");
  const [amount, setAmount] = useState<number | null>(null);
  const [currency, setCurrency] = useState<Currency>("USD");
  const [status, setStatus] = useState<BudgetStatus>("Planned");
  const [match, setMatch] = useState("");
  const [note, setNote] = useState("");
  const errors = formError(t, error);

  const submit = (event: FormEvent) => {
    event.preventDefault();
    onSubmit({ name, amount: amount ?? 0, currency, status, match, note });
  };

  return (
    <form id={id} onSubmit={submit} className="grid gap-4 sm:grid-cols-2">
      <Field label={t.common.name} required className="sm:col-span-2" error={errors.at("NameRequired")}>
        {(field) => <Input {...field} data-autofocus value={name} onChange={(event) => setName(event.target.value)} />}
      </Field>
      <Field label={t.common.amount} required error={errors.at("AmountRequired")}>
        {(field) => (
          <span className="flex gap-2">
            <AmountInput {...field} value={amount} onChange={setAmount} />
            <CurrencyToggle value={currency} onChange={setCurrency} />
          </span>
        )}
      </Field>
      <Field label={t.budget.status}>
        {(field) => (
          <Select {...field} value={status} onChange={(event) => setStatus(event.target.value as BudgetStatus)}>
            {(Object.keys(t.budgetStatus) as BudgetStatus[]).map((key) => (
              <option key={key} value={key}>
                {t.budgetStatus[key]}
              </option>
            ))}
          </Select>
        )}
      </Field>
      <Field label={t.budget.match} hint={t.budget.matchHint} className="sm:col-span-2">
        {(field) => <Input {...field} placeholder={t.budget.matchPlaceholder} value={match} onChange={(event) => setMatch(event.target.value)} />}
      </Field>
      <Field label={t.common.note} className="sm:col-span-2" error={errors.at("TextTooLong")}>
        {(field) => <Textarea {...field} rows={2} value={note} onChange={(event) => setNote(event.target.value)} />}
      </Field>
      <FormProblem text={errors.rest()} />
    </form>
  );
}
