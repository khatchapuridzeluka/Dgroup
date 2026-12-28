import { type KeyboardEvent, useRef, useState } from "react";
import { Plus } from "lucide-react";
import { useAddExpense, useCategories, useExpenseSuggestions } from "../api/hooks";
import * as format from "../format";
import { errorText, useText } from "../text";
import { NameOption } from "./ExpenseForm";
import { AmountInput, CategoryInput, DateInput, Suggest } from "./inputs";
import { useProjectId } from "./project";

/**
 * The first row of the sheet is always empty and ready: type, press Enter, type the next. The date stays, because people
 * enter a whole day at once; the category field shows the one the name points to until another is chosen.
 */
export function ExpenseQuickAdd() {
  const t = useText();
  const projectId = useProjectId();
  const suggestions = useExpenseSuggestions(projectId).data;
  const categories = useCategories(projectId).data ?? [];
  const add = useAddExpense(projectId);
  const [date, setDate] = useState<string | null>(format.today());
  const [name, setName] = useState("");
  const [supplier, setSupplier] = useState("");
  const [category, setCategory] = useState("");
  const [gel, setGel] = useState<number | null>(null);
  const [usd, setUsd] = useState<number | null>(null);
  const [isConstruction, setIsConstruction] = useState(true);
  const [round, setRound] = useState(0);
  const [problem, setProblem] = useState<string | null>(null);
  const nameField = useRef<HTMLInputElement>(null);
  const gelField = useRef<HTMLInputElement>(null);

  const save = async () => {
    if (add.isPending) {
      return;
    }

    if (name.trim() === "") {
      setProblem(t.errors.NameRequired);
      nameField.current?.focus();
      return;
    }

    if ((gel ?? usd ?? 0) === 0) {
      setProblem(t.errors.AmountRequired);
      gelField.current?.focus();
      return;
    }

    try {
      await add.mutateAsync({
        date: date ?? format.today(),
        name,
        supplier,
        categoryName: category.trim() === "" ? null : category.trim(),
        amount: (gel ?? usd)!,
        currency: gel === null ? "USD" : "GEL",
        isConstruction,
      });
      setName("");
      setSupplier("");
      setCategory("");
      setGel(null);
      setUsd(null);
      setIsConstruction(true);
      setProblem(null);
      setRound((count) => count + 1);
      nameField.current?.focus();
    } catch (error) {
      setProblem(errorText(t, error));
    }
  };

  const onKeyDown = (event: KeyboardEvent) => {
    if (event.key === "Enter") {
      event.preventDefault();
      void save();
    }
  };

  return (
    <>
      <tr className="[&>td]:border-b-0 [&>td]:bg-brand-tint! [&>td]:px-1 [&>td]:py-2">
        <td />
        <td>
          <DateInput aria-label={t.common.date} value={date} onChange={setDate} onKeyDown={onKeyDown} />
        </td>
        <td>
          <Suggest
            ref={nameField}
            aria-label={t.common.name}
            placeholder={t.expenses.newName}
            value={name}
            onChange={(next) => {
              setName(next);
              setProblem(null);
            }}
            options={suggestions?.names ?? []}
            text={(option) => option.name}
            render={(option) => <NameOption option={option} />}
            onPick={(option) => {
              const used = categories.find((candidate) => candidate.id === option.categoryId);
              if (used !== undefined) {
                setCategory(used.name);
              }
              setIsConstruction(option.isConstruction);
            }}
            onKeyDown={onKeyDown}
          />
        </td>
        <td>
          <Suggest
            aria-label={t.expenses.supplier}
            placeholder={t.expenses.supplier}
            value={supplier}
            onChange={setSupplier}
            options={suggestions?.suppliers ?? []}
            text={(option) => option}
            onKeyDown={onKeyDown}
          />
        </td>
        <td>
          <CategoryInput
            aria-label={t.expenses.category}
            placeholder={t.expenses.categoryPlaceholder}
            maxLength={60}
            value={category}
            onChange={setCategory}
            categories={categories}
            onKeyDown={onKeyDown}
          />
        </td>
        <td>
          <AmountInput
            key={`gel-${round}`}
            ref={gelField}
            aria-label={`${t.common.amount}, ₾`}
            title={t.common.amountHint}
            placeholder="₾"
            value={gel}
            onChange={(next) => {
              setGel(next);
              setUsd(null);
              setProblem(null);
            }}
            onKeyDown={onKeyDown}
          />
        </td>
        <td>
          <AmountInput
            key={`usd-${round}`}
            aria-label={`${t.common.amount}, $`}
            title={t.common.amountHint}
            placeholder="$"
            value={usd}
            onChange={(next) => {
              setUsd(next);
              setGel(null);
              setProblem(null);
            }}
            onKeyDown={onKeyDown}
          />
        </td>
        <td>
          <span className="flex items-center justify-end gap-1">
            <button
              type="button"
              aria-pressed={!isConstruction}
              title={isConstruction ? t.expenses.constructionFull : t.expenses.otherFull}
              onClick={() => setIsConstruction(!isConstruction)}
              className={`h-8 rounded px-1.5 text-xs font-medium ${isConstruction ? "text-faint hover:bg-brand-soft" : "bg-surface text-brand-strong shadow-raised"}`}
            >
              {t.expenses.other}
            </button>
            <button
              type="button"
              title={t.expenses.addHint}
              aria-label={t.common.add}
              onClick={() => void save()}
              className="flex h-8 w-8 items-center justify-center rounded-md bg-brand text-on-brand transition-colors duration-100 hover:bg-brand-strong"
            >
              <Plus className="h-4 w-4" />
            </button>
          </span>
        </td>
      </tr>
      <tr aria-live="polite" className="[&>td]:h-auto [&>td]:border-b-0 [&>td]:p-0">
        <td colSpan={8}>{problem && <div className="px-9 pb-1.5 pt-1 text-[13px] text-bad-ink">{problem}</div>}</td>
      </tr>
    </>
  );
}
