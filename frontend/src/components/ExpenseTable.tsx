import { memo, type ReactNode } from "react";
import { ArrowDown, ArrowUp, Copy, PanelRight, Trash2 } from "lucide-react";
import type { Category, Expense, ExpenseRequest, ExpenseSort, ExpenseSuggestions } from "../api/client";
import { useCategories, useExpenseSuggestions, useUpdateExpense } from "../api/hooks";
import { useChangedIds } from "../api/live";
import * as format from "../format";
import { useText } from "../text";
import { categoryColor } from "../theme";
import { AmountCell, DateCell, SelectCell, TextCell } from "./cells";
import { ExpenseQuickAdd } from "./ExpenseQuickAdd";
import type { ExpenseFilterState } from "./expenseFilters";
import { PhoneList, PhoneRow } from "./PhoneList";
import { useProjectId } from "./project";
import { useRemove } from "./remove";
import { IconButton, Lozenge } from "./ui";

export const toRequest = (expense: Expense): ExpenseRequest => ({
  date: expense.date,
  name: expense.name,
  supplier: expense.supplier,
  categoryId: expense.categoryId,
  amount: expense.amount,
  currency: expense.currency,
  isConstruction: expense.isConstruction,
  method: expense.method,
  paidBy: expense.paidBy,
  note: expense.note,
});

const NoNames: string[] = [];

export function ExpenseTable({
  expenses,
  state,
  selected,
  onSelect,
  onOpen,
  onRepeat,
}: {
  expenses: Expense[];
  state: ExpenseFilterState;
  selected: ReadonlySet<string>;
  onSelect: (ids: string[], isSelected: boolean) => void;
  onOpen: (expense: Expense) => void;
  onRepeat: (expense: Expense) => void;
}) {
  const t = useText();
  const projectId = useProjectId();
  const categories = useCategories(projectId).data ?? [];
  const suggestions = useExpenseSuggestions(projectId).data;
  const update = useUpdateExpense(projectId);
  const changed = useChangedIds();
  const remove = useRemove();
  const isAllSelected = expenses.length > 0 && expenses.every((expense) => selected.has(expense.id));
  return (
    <div className="overflow-x-auto xl:overflow-visible">
      <table className="sheet min-w-[960px] table-fixed">
        <colgroup>
          <col className="w-9" />
          <col className="w-[122px]" />
          <col />
          <col className="w-[17%]" />
          <col className="w-[18%] min-[1400px]:w-[21%]" />
          <col className="w-[104px]" />
          <col className="w-[92px]" />
          <col className="w-[92px]" />
        </colgroup>
        <thead className="z-10 xl:sticky xl:top-0">
          <tr>
            <th className="!pl-2">
              <input
                type="checkbox"
                aria-label={t.expenses.selectAll}
                checked={isAllSelected}
                onChange={(event) =>
                  onSelect(
                    expenses.map((expense) => expense.id),
                    event.target.checked,
                  )
                }
                className="block h-4 w-4 accent-brand"
              />
            </th>
            <SortTitle state={state} sort="Date">
              {t.common.date}
            </SortTitle>
            <SortTitle state={state} sort="Name">
              {t.common.name}
            </SortTitle>
            <th>{t.expenses.supplier}</th>
            <th>{t.expenses.category}</th>
            <SortTitle state={state} sort="Amount" right>
              ₾
            </SortTitle>
            <th className="right">$</th>
            <th />
          </tr>
        </thead>
        <tbody>
          <ExpenseQuickAdd />
          {expenses.map((expense) => (
            <Row
              key={expense.id}
              expense={expense}
              categories={categories}
              suggestions={suggestions}
              isSelected={selected.has(expense.id)}
              isChanged={changed.has(expense.id)}
              onSelect={onSelect}
              onOpen={onOpen}
              onRepeat={onRepeat}
              onDelete={() => void remove({ type: "Expense", id: expense.id, title: `${expense.name}, ${format.money(expense.amount, expense.currency)}` })}
              onChange={(change) => update.mutate({ id: expense.id, ...toRequest(expense), ...change })}
            />
          ))}
        </tbody>
      </table>
    </div>
  );
}

function SortTitle({ state, sort, right, children }: { state: ExpenseFilterState; sort: ExpenseSort; right?: boolean; children: ReactNode }) {
  const isSorted = state.listQuery.sort === sort;
  const Arrow = state.listQuery.ascending ? ArrowUp : ArrowDown;
  return (
    <th className={right ? "right" : ""} aria-sort={isSorted ? (state.listQuery.ascending ? "ascending" : "descending") : undefined}>
      <button type="button" onClick={() => state.sortBy(sort)} className={`-mx-1 inline-flex items-center gap-1 rounded px-1 py-0.5 hover:bg-neutral ${right ? "flex-row-reverse" : ""}`}>
        {children}
        <Arrow className={`h-3.5 w-3.5 ${isSorted ? "" : "opacity-0"}`} aria-hidden />
      </button>
    </th>
  );
}

const Row = memo(
  function Row({
    expense,
    categories,
    suggestions,
    isSelected,
    isChanged,
    onSelect,
    onOpen,
    onRepeat,
    onDelete,
    onChange,
  }: {
    expense: Expense;
    categories: Category[];
    suggestions: ExpenseSuggestions | undefined;
    isSelected: boolean;
    isChanged: boolean;
    onSelect: (ids: string[], isSelected: boolean) => void;
    onOpen: (expense: Expense) => void;
    onRepeat: (expense: Expense) => void;
    onDelete: () => void;
    onChange: (change: Partial<ExpenseRequest>) => void;
  }) {
    const t = useText();
    const category = categories.find((option) => option.id === expense.categoryId);
    return (
      <tr data-selected={isSelected} data-changed={isChanged} className="group">
        <td>
          <input
            type="checkbox"
            aria-label={`${t.expenses.select}: ${expense.name}`}
            checked={isSelected}
            onChange={(event) => onSelect([expense.id], event.target.checked)}
            className={`block h-4 w-4 accent-brand ${isSelected ? "" : "opacity-0 focus:opacity-100 group-hover:opacity-100 pointer-coarse:opacity-100"}`}
          />
        </td>
        <td>
          <DateCell label={t.common.date} value={expense.date} onSave={(date) => onChange({ date: date! })} />
        </td>
        <td>
          <TextCell
            label={t.common.name}
            required
            value={expense.name}
            options={suggestions?.names.map((option) => option.name) ?? NoNames}
            onSave={(name) => onChange({ name })}
          >
            <span className="truncate" title={expense.name}>
              {expense.name}
            </span>
            {!expense.isConstruction && (
              <span className="ml-1.5 shrink-0" title={t.expenses.otherFull}>
                <Lozenge>{t.expenses.other}</Lozenge>
              </span>
            )}
            {expense.note && (
              <span className="ml-1.5 min-w-0 shrink-[4] truncate text-xs text-faint" title={expense.note}>
                {expense.note}
              </span>
            )}
          </TextCell>
        </td>
        <td>
          <TextCell
            label={t.expenses.supplier}
            value={expense.supplier ?? ""}
            options={suggestions?.suppliers ?? NoNames}
            onSave={(supplier) => onChange({ supplier })}
            className="text-subtle"
          />
        </td>
        <td>
          <SelectCell
            label={t.expenses.category}
            value={expense.categoryId}
            options={categories.map((option) => ({ value: option.id, label: option.name }))}
            onSave={(categoryId) => onChange({ categoryId })}
          >
            <span className="flex items-center gap-1.5" title={category?.name}>
              <span className="h-2 w-2 shrink-0 rounded-[2px]" style={{ background: categoryColor(category?.color) }} aria-hidden />
              <span className="truncate text-subtle">{category?.name}</span>
            </span>
          </SelectCell>
        </td>
        <td className="right font-medium">
          <AmountCell
            label={`${t.common.amount}, ₾`}
            value={expense.currency === "GEL" ? expense.amount : null}
            warn={expense.amount === 0}
            onSave={(amount) => onChange({ amount: amount!, currency: "GEL" })}
          />
        </td>
        <td className="right font-medium">
          <AmountCell
            label={`${t.common.amount}, $`}
            value={expense.currency === "USD" ? expense.amount : null}
            onSave={(amount) => onChange({ amount: amount!, currency: "USD" })}
          />
        </td>
        <td className="!px-0">
          <span className="flex justify-end opacity-0 transition-opacity duration-100 focus-within:opacity-100 group-hover:opacity-100 pointer-coarse:opacity-100">
            <IconButton label={t.expenses.duplicate} icon={<Copy />} className="!w-7" onClick={() => onRepeat(expense)} />
            <IconButton label={t.expenses.details} icon={<PanelRight />} className="!w-7" onClick={() => onOpen(expense)} />
            <IconButton label={t.common.delete} icon={<Trash2 />} className="!w-7 hover:!bg-bad-tint hover:!text-bad-ink" onClick={onDelete} />
          </span>
        </td>
      </tr>
    );
  },
  (before, after) =>
    before.expense === after.expense &&
    before.categories === after.categories &&
    before.suggestions === after.suggestions &&
    before.isSelected === after.isSelected &&
    before.isChanged === after.isChanged,
);

/** The same list for a phone: a tap opens the expense. */
export function ExpenseCards({ expenses, onOpen }: { expenses: Expense[]; onOpen: (expense: Expense) => void }) {
  const t = useText();
  const categories = useCategories(useProjectId()).data ?? [];
  const changed = useChangedIds();
  return (
    <PhoneList>
      {expenses.map((expense) => {
        const category = categories.find((option) => option.id === expense.categoryId);
        return (
          <PhoneRow
            key={expense.id}
            mark={<span className="mt-1.5 h-2 w-2 shrink-0 rounded-[2px]" style={{ background: categoryColor(category?.color) }} aria-hidden />}
            title={expense.name}
            note={[format.date(expense.date), expense.supplier ?? category?.name].filter(Boolean).join(", ")}
            value={expense.amount === 0 ? <span className="text-faint">{t.expenses.noAmount}</span> : format.money(expense.amount, expense.currency)}
            isChanged={changed.has(expense.id)}
            onClick={() => onOpen(expense)}
          />
        );
      })}
    </PhoneList>
  );
}
