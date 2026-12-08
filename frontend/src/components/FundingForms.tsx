import { type FormEvent, useState } from "react";
import type { Currency, FundingEntryRequest, FundingEntryType, FundingKind, FundingSource, FundingSourceRequest } from "../api/client";
import { useFunding } from "../api/hooks";
import * as format from "../format";
import { useText } from "../text";
import { formError } from "./formError";
import { AmountInput, CurrencyToggle, DateInput } from "./inputs";
import { useProjectId } from "./project";
import { Field, FormProblem, Input, Segmented, Select, Textarea } from "./ui";

export function FundingSourceForm({
  id,
  source,
  error,
  onSubmit,
}: {
  id: string;
  source?: FundingSource;
  error: unknown;
  onSubmit: (request: FundingSourceRequest) => void;
}) {
  const t = useText();
  const [name, setName] = useState(source?.name ?? "");
  const [kind, setKind] = useState<FundingKind>(source?.kind ?? "Partner");
  const [sharePercent, setSharePercent] = useState<number | null>(source?.sharePercent ?? null);
  const [interestRate, setInterestRate] = useState<number | null>(source?.interestRate ?? null);
  const [note, setNote] = useState(source?.note ?? "");
  const errors = formError(t, error);

  const submit = (event: FormEvent) => {
    event.preventDefault();
    onSubmit({ name, kind, sharePercent, interestRate, note });
  };

  return (
    <form id={id} onSubmit={submit} className="grid gap-4 sm:grid-cols-2">
      <Field label={t.common.name} required error={errors.at("NameRequired")} className="sm:col-span-2">
        {(field) => <Input {...field} data-autofocus value={name} onChange={(event) => setName(event.target.value)} />}
      </Field>
      <div className="sm:col-span-2">
        <Segmented
          label={t.partners.kind}
          value={kind}
          onChange={setKind}
          options={(Object.keys(t.fundingKind) as FundingKind[]).map((key) => ({ value: key, label: t.fundingKind[key] }))}
        />
      </div>
      <Field label={t.partners.share} error={errors.at("PercentInvalid")}>
        {(field) => <AmountInput {...field} disabled={kind !== "Partner"} value={sharePercent} onChange={setSharePercent} />}
      </Field>
      <Field label={t.partners.rate}>{(field) => <AmountInput {...field} value={interestRate} onChange={setInterestRate} />}</Field>
      <Field label={t.common.note} className="sm:col-span-2" error={errors.at("TextTooLong")}>
        {(field) => <Textarea {...field} rows={2} value={note} onChange={(event) => setNote(event.target.value)} />}
      </Field>
      <FormProblem text={errors.rest()} />
    </form>
  );
}

export function FundingEntryForm({
  id,
  sourceId: givenSourceId = "",
  error,
  onSubmit,
}: {
  id: string;
  sourceId?: string;
  error: unknown;
  onSubmit: (sourceId: string, request: FundingEntryRequest) => void;
}) {
  const t = useText();
  const sources = useFunding(useProjectId()).data?.sources ?? [];
  const [sourceId, setSourceId] = useState(givenSourceId);
  const [type, setType] = useState<FundingEntryType>("Contribution");
  const [amount, setAmount] = useState<number | null>(null);
  const [currency, setCurrency] = useState<Currency>("USD");
  const [date, setDate] = useState<string | null>(format.today());
  const [note, setNote] = useState("");
  const errors = formError(t, error);
  const chosen = sourceId === "" ? (sources[0]?.id ?? "") : sourceId;

  const submit = (event: FormEvent) => {
    event.preventDefault();
    if (chosen !== "") {
      onSubmit(chosen, { type, amount: amount ?? 0, currency, date, note });
    }
  };

  return (
    <form id={id} onSubmit={submit} className="grid gap-4 sm:grid-cols-2">
      <Field label={t.recordType.FundingSource} required className="sm:col-span-2" hint={sources.length === 0 ? t.partners.emptyTitle : undefined}>
        {(field) => (
          <Select {...field} data-autofocus value={chosen} onChange={(event) => setSourceId(event.target.value)}>
            {sources.map((source) => (
              <option key={source.id} value={source.id}>
                {source.name}
              </option>
            ))}
          </Select>
        )}
      </Field>
      <div className="sm:col-span-2">
        <Segmented
          label={t.recordType.FundingEntry}
          value={type}
          onChange={setType}
          options={(Object.keys(t.entryType) as FundingEntryType[]).map((key) => ({ value: key, label: t.entryType[key] }))}
        />
      </div>
      <Field label={t.common.amount} required error={errors.at("AmountRequired")}>
        {(field) => (
          <span className="flex gap-2">
            <AmountInput {...field} value={amount} onChange={setAmount} />
            <CurrencyToggle value={currency} onChange={setCurrency} />
          </span>
        )}
      </Field>
      <Field label={t.common.date} error={errors.at("DateInvalid")}>
        {(field) => <DateInput {...field} value={date} onChange={setDate} />}
      </Field>
      <Field label={t.common.note} className="sm:col-span-2" error={errors.at("TextTooLong")}>
        {(field) => <Input {...field} value={note} onChange={(event) => setNote(event.target.value)} />}
      </Field>
      <FormProblem text={errors.rest()} />
    </form>
  );
}
