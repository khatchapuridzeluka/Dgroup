import { type FormEvent, useState } from "react";
import type { Project, ProjectRequest } from "../api/client";
import { useLatestRate } from "../api/hooks";
import * as format from "../format";
import { useText } from "../text";
import { formError } from "./formError";
import { AmountInput } from "./inputs";
import { Field, FormProblem, Input } from "./ui";

const UsualRate = 2.7;

export function ProjectForm({
  id,
  project,
  error,
  onSubmit,
}: {
  id: string;
  project?: Partial<Project>;
  error: unknown;
  onSubmit: (request: ProjectRequest) => void;
}) {
  const t = useText();
  const { data: latest } = useLatestRate();
  const [name, setName] = useState(project?.name ?? "");
  const [address, setAddress] = useState(project?.address ?? "");
  const [cadastralCode, setCadastralCode] = useState(project?.cadastralCode ?? "");
  const [company, setCompany] = useState(project?.company ?? "");
  const [taxId, setTaxId] = useState(project?.taxId ?? "");
  const [usdRate, setUsdRate] = useState<number | null>(project?.usdRate ?? UsualRate);
  const [bankTarget, setBankTarget] = useState<number | null>(project?.bankTarget ?? null);
  const errors = formError(t, error);

  const submit = (event: FormEvent) => {
    event.preventDefault();
    onSubmit({ name, address, cadastralCode, company, taxId, usdRate: usdRate ?? 0, bankTarget });
  };

  return (
    <form id={id} onSubmit={submit} className="grid gap-4 sm:grid-cols-2">
      <Field label={t.settings.name} required error={errors.at("NameRequired")}>
        {(field) => <Input {...field} data-autofocus value={name} onChange={(event) => setName(event.target.value)} />}
      </Field>
      <Field label={t.settings.address}>{(field) => <Input {...field} value={address} onChange={(event) => setAddress(event.target.value)} />}</Field>
      <Field label={t.settings.company}>{(field) => <Input {...field} value={company} onChange={(event) => setCompany(event.target.value)} />}</Field>
      <Field label={t.settings.taxId}>{(field) => <Input {...field} inputMode="numeric" value={taxId} onChange={(event) => setTaxId(event.target.value)} />}</Field>
      <Field label={t.settings.cadastral}>{(field) => <Input {...field} value={cadastralCode} onChange={(event) => setCadastralCode(event.target.value)} />}</Field>
      <span className="hidden sm:block" />
      <Field label={t.settings.rate} required hint={latest?.usdRate != null ? t.settings.rateHint(format.rate(latest.usdRate), format.date(latest.date!)) : t.settings.rateMissing} error={errors.at("RateInvalid")}>
        {(field) => <AmountInput {...field} isRate value={usdRate} onChange={setUsdRate} />}
      </Field>
      <Field label={t.settings.bankTarget} hint={t.settings.bankTargetHint} error={errors.at("PriceInvalid")}>
        {(field) => <AmountInput {...field} value={bankTarget} onChange={setBankTarget} />}
      </Field>
      <FormProblem text={errors.rest()} />
    </form>
  );
}
