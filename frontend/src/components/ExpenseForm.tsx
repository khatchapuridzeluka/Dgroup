import { type FormEvent, useState } from "react";
import type { Currency, Expense, ExpenseNameSuggestion, ExpenseRequest, PaymentMethod } from "../api/client";
import { useCategories, useExpenseSuggestions } from "../api/hooks";
import * as format from "../format";
import { useText } from "../text";
import { formError } from "./formError";
import { AmountInput, CategoryInput, CurrencyToggle, DateInput, Suggest } from "./inputs";
import { useProjectId } from "./project";
import { Field, FormProblem, Segmented, Select, Textarea } from "./ui";

export function NameOption({ option }: { option: ExpenseNameSuggestion }) {
  const t = useText();
  return (
    <span className="flex items-baseline justify-between gap-4">
      <span className="truncate">{option.name}</span>
      <span className="num shrink-0 text-xs text-faint">{t.expenses.used(option.count)}</span>
    </span>
  );
}

export function ExpenseForm({
  id,
  expense,
  error,
  onSubmit,
}: {
  id: string;
  expense?: Partial<Expense>;
  error: unknown;
  onSubmit: (request: ExpenseRequest) => void;
}) {
  const t = useText();
  const projectId = useProjectId();
  const suggestions = useExpenseSuggestions(projectId).data;
  const categories = useCategories(projectId).data ?? [];
  const [name, setName] = useState(expense?.name ?? "");
  const [supplier, setSupplier] = useState(expense?.supplier ?? "");
  const [amount, setAmount] = useState<number | null>(expense?.amount ?? null);
  const [currency, setCurrency] = useState<Currency>(expense?.currency ?? "GEL");
  const [date, setDate] = useState<string | null>(expense?.date ?? format.today());
  const [typedCategory, setCategory] = useState<string>();
  const [isConstruction, setIsConstruction] = useState(expense?.isConstruction ?? true);
  const [method, setMethod] = useState<PaymentMethod | "">(expense?.method ?? "");
  const [paidBy, setPaidBy] = useState(expense?.paidBy ?? "");
  const [note, setNote] = useState(expense?.note ?? "");
  const category = typedCategory ?? categories.find((option) => option.id === expense?.categoryId)?.name ?? "";
  const isNewCategory = category.trim() !== "" && !categories.some((option) => option.name.toLowerCase() === category.trim().toLowerCase());
  const errors = formError(t, error);

  const submit = (event: FormEvent) => {
    event.preventDefault();
    onSubmit({
      name,
      supplier,
      amount: amount ?? 0,
      currency,
      date: date ?? format.today(),
      categoryId: expense?.categoryId ?? null,
      categoryName: category.trim() === "" ? null : category.trim(),
      isConstruction,
      method: method === "" ? null : method,
      paidBy,
      note,
    });
  };

  return (
    <form id={id} onSubmit={submit} className="grid gap-4 sm:grid-cols-2">
      <Field label={t.common.name} required className="sm:col-span-2" error={errors.at("NameRequired")}>
        {(field) => (
          <Suggest
            {...field}
            data-autofocus
            value={name}
            onChange={setName}
            options={suggestions?.names ?? []}
            text={(option) => option.name}
            render={(option) => <NameOption option={option} />}
            onPick={(option) => {
              setCurrency(option.currency);
              setIsConstruction(option.isConstruction);
              const used = categories.find((candidate) => candidate.id === option.categoryId);
              if (expense?.id === undefined && used !== undefined) {
                setCategory(used.name);
              }
            }}
          />
        )}
      </Field>
      <Field label={t.common.amount} required hint={t.common.amountHint} error={errors.at("AmountRequired")}>
        {(field) => (
          <span className="flex gap-2">
            <AmountInput {...field} value={amount} onChange={setAmount} />
            <CurrencyToggle value={currency} onChange={setCurrency} />
          </span>
        )}
      </Field>
      <Field label={t.common.date} required error={errors.at("DateInvalid")}>
        {(field) => <DateInput {...field} value={date} onChange={setDate} />}
      </Field>
      <Field label={t.expenses.supplier}>
        {(field) => <Suggest {...field} value={supplier} onChange={setSupplier} options={suggestions?.suppliers ?? []} text={(option) => option} />}
      </Field>
      <Field
        label={t.expenses.category}
        hint={isNewCategory ? t.expenses.newCategory(category.trim()) : t.expenses.categoryHint}
        error={errors.at("CategoryMissing")}
      >
        {(field) => <CategoryInput {...field} value={category} onChange={setCategory} categories={categories} maxLength={60} placeholder={t.expenses.categoryPlaceholder} />}
      </Field>
      <div className="sm:col-span-2">
        <Segmented
          label={t.expenses.kind}
          value={isConstruction ? "construction" : "other"}
          onChange={(kind) => setIsConstruction(kind === "construction")}
          options={[
            { value: "construction", label: t.expenses.constructionFull },
            { value: "other", label: t.expenses.otherFull },
          ]}
        />
      </div>
      <Field label={t.expenses.paidBy}>
        {(field) => <Suggest {...field} value={paidBy} onChange={setPaidBy} options={suggestions?.paidBy ?? []} text={(option) => option} />}
      </Field>
      <Field label={t.common.method}>
        {(field) => (
          <Select {...field} value={method} onChange={(event) => setMethod(event.target.value as PaymentMethod | "")}>
            <option value="">{t.common.noMethod}</option>
            {(Object.keys(t.method) as PaymentMethod[])
              .filter((key) => key !== "Mortgage")
              .map((key) => (
                <option key={key} value={key}>
                  {t.method[key]}
                </option>
              ))}
          </Select>
        )}
      </Field>
      <Field label={t.common.note} className="sm:col-span-2" error={errors.at("TextTooLong")}>
        {(field) => <Textarea {...field} rows={2} value={note} onChange={(event) => setNote(event.target.value)} />}
      </Field>
      <FormProblem text={errors.rest()} />
    </form>
  );
}
