import { useEffect, useState } from "react";
import { Search, SlidersHorizontal, X } from "lucide-react";
import { useCategories, useExpenseSummary } from "../api/hooks";
import * as format from "../format";
import { monthName, useText } from "../text";
import type { ExpenseFilterState } from "./expenseFilters";
import { DateInput } from "./inputs";
import { useProjectId } from "./project";
import { Button, Select } from "./ui";

const TypingMs = 250;

export function ExpenseFilterBar({ state }: { state: ExpenseFilterState }) {
  const t = useText();
  const projectId = useProjectId();
  const categories = useCategories(projectId).data ?? [];
  const { filters, set } = state;
  const [isOpen, setIsOpen] = useState(false);
  return (
    <div className="flex flex-wrap items-center gap-2">
      <SearchField value={filters.search} onChange={(search) => set({ search })} />
      <Button
        icon={<SlidersHorizontal />}
        aria-label={t.expenses.filters}
        title={t.expenses.filters}
        aria-expanded={isOpen}
        className={`sm:hidden ${isOpen || state.isFiltered ? "!border-brand-soft !bg-brand-tint !text-brand-strong" : ""}`}
        onClick={() => setIsOpen(!isOpen)}
      />
      <span className={isOpen ? "contents" : "hidden sm:contents"}>
        <PeriodSelect state={state} />
        <Select aria-label={t.expenses.category} className="w-full sm:w-48" value={filters.category} onChange={(event) => set({ category: event.target.value })}>
          <option value="">{t.expenses.allCategories}</option>
          {categories.map((category) => (
            <option key={category.id} value={category.id}>
              {category.name}
            </option>
          ))}
        </Select>
        <Select aria-label={t.expenses.kind} className="min-w-0 flex-1 sm:w-40 sm:flex-none" value={filters.kind} onChange={(event) => set({ kind: event.target.value })}>
          <option value="">{t.expenses.allKinds}</option>
          <option value="construction">{t.expenses.construction}</option>
          <option value="other">{t.expenses.other}</option>
        </Select>
        <Select aria-label={t.common.currency} className="w-24" value={filters.currency} onChange={(event) => set({ currency: event.target.value })}>
          <option value="">{t.expenses.allCurrencies}</option>
          <option value="GEL">₾</option>
          <option value="USD">$</option>
        </Select>
      </span>
      {filters.supplier !== "" && <FilterTag text={filters.supplier} onRemove={() => set({ supplier: "" })} />}
      {filters.noAmount !== "" && <FilterTag text={t.expenses.withoutAmount} onRemove={() => set({ noAmount: "" })} />}
      {state.isFiltered && (
        <Button variant="subtle" onClick={state.clear}>
          {t.expenses.clearFilters}
        </Button>
      )}
    </div>
  );
}

function SearchField({ value, onChange }: { value: string; onChange: (value: string) => void }) {
  const t = useText();
  const [typed, setTyped] = useState(value);
  useEffect(() => setTyped(value), [value]);
  useEffect(() => {
    if (typed === value) {
      return;
    }

    const timer = setTimeout(() => onChange(typed), TypingMs);
    return () => clearTimeout(timer);
  });
  return (
    <span className="relative block min-w-0 flex-1 sm:w-72 sm:flex-none">
      <Search className="pointer-events-none absolute left-2 top-2 h-4 w-4 text-subtle" aria-hidden />
      <input
        type="search"
        aria-label={t.shell.search}
        placeholder={t.expenses.searchPlaceholder}
        title={t.expenses.searchPlaceholder}
        value={typed}
        onChange={(event) => setTyped(event.target.value)}
        className="field !pl-8"
      />
    </span>
  );
}

function FilterTag({ text, onRemove }: { text: string; onRemove: () => void }) {
  const t = useText();
  return (
    <span className="inline-flex h-8 max-w-60 items-center gap-1 rounded-md bg-brand-tint pl-2.5 pr-1 text-brand-strong">
      <span className="truncate">{text}</span>
      <button type="button" aria-label={t.common.clear} onClick={onRemove} className="rounded p-1 hover:bg-brand-soft">
        <X className="h-3.5 w-3.5" />
      </button>
    </span>
  );
}

function PeriodSelect({ state }: { state: ExpenseFilterState }) {
  const t = useText();
  const { filters, set } = state;
  const [isCustom, setIsCustom] = useState(false);
  const months = useExpenseSummary(useProjectId(), {}).data?.months ?? [];
  const now = format.today();
  const thisMonth = `${now.slice(0, 7)}-01`;
  const lastMonth = format.localIso(new Date(Number(now.slice(0, 4)), Number(now.slice(5, 7)) - 2, 1));
  const years = [...new Set(months.map((month) => month.month.slice(0, 4)))].reverse();
  const options = [
    { value: "", from: "", to: "", label: t.expenses.allTime },
    { value: "this", from: thisMonth, to: format.monthEnd(thisMonth), label: t.expenses.thisMonth },
    { value: "last", from: lastMonth, to: format.monthEnd(lastMonth), label: t.expenses.lastMonth },
    ...years.map((year) => ({ value: year, from: `${year}-01-01`, to: `${year}-12-31`, label: t.expenses.year(Number(year)) })),
  ];
  const known = options.find((option) => option.from === filters.from && option.to === filters.to);
  const isOneMonth = filters.from !== "" && filters.from.endsWith("-01") && filters.to === format.monthEnd(filters.from);
  const value = isCustom ? "custom" : (known?.value ?? (isOneMonth ? "month" : "custom"));
  return (
    <>
      <Select
        aria-label={t.expenses.period}
        className="w-full sm:w-40"
        value={value}
        onChange={(event) => {
          const option = options.find((candidate) => candidate.value === event.target.value);
          setIsCustom(option === undefined);
          if (option !== undefined) {
            set({ from: option.from, to: option.to });
          }
        }}
      >
        {options.map((option) => (
          <option key={option.value} value={option.value}>
            {option.label}
          </option>
        ))}
        {value === "month" && <option value="month">{monthName(t, filters.from)}</option>}
        <option value="custom">{t.expenses.customPeriod}</option>
      </Select>
      {value === "custom" && (
        <span className="flex items-center gap-1.5 text-subtle">
          <DateInput className="w-32" aria-label={t.expenses.from} value={filters.from || null} onChange={(from) => set({ from: from ?? "" })} />–
          <DateInput className="w-32" aria-label={t.expenses.to} value={filters.to || null} onChange={(to) => set({ to: to ?? "" })} />
        </span>
      )}
    </>
  );
}
