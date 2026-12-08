import { useState } from "react";
import { ChartColumn, ClipboardPaste, Download, List, Plus } from "lucide-react";
import { type Expense, expensesExportUrl, type MoneyTotal } from "../api/client";
import { useCategories, useChangeExpenses, useExpenses } from "../api/hooks";
import { useCreate } from "../components/CreateDialog";
import { ExpenseAnalytics } from "../components/ExpenseAnalytics";
import { ExpenseDrawer } from "../components/ExpenseDrawer";
import { ExpenseFilterBar } from "../components/ExpenseFilterBar";
import { useExpenseFilters } from "../components/expenseFilters";
import { ExpenseCards, ExpenseTable } from "../components/ExpenseTable";
import { DateInput } from "../components/inputs";
import { PasteDialog } from "../components/PasteDialog";
import { useProjectId } from "../components/project";
import { useRemoveExpenses } from "../components/remove";
import { showToast } from "../components/toasts";
import { Button, buttonClass, EmptyState, Loading, LoadError, PageHeader, Pager, Popover, Segmented, Select } from "../components/ui";
import * as format from "../format";
import { useText } from "../text";

export function ExpensesPage() {
  const t = useText();
  const projectId = useProjectId();
  const create = useCreate();
  const state = useExpenseFilters();
  const list = useExpenses(projectId, state.listQuery);
  const [selected, setSelected] = useState<ReadonlySet<string>>(new Set());
  const [opened, setOpened] = useState<Expense | null>(null);
  const [isPasting, setIsPasting] = useState(false);

  const hasNothing = !state.isFiltered && list.data?.total.count === 0;
  const showsCharts = state.view === "charts";

  const select = (ids: string[], isSelected: boolean) =>
    setSelected((current) => {
      const next = new Set(current);
      ids.forEach((id) => (isSelected ? next.add(id) : next.delete(id)));
      return next;
    });
  const repeat = (expense: Expense) =>
    create({ kind: "expense", expense: { ...expense, id: undefined, date: format.today(), note: null } });

  return (
    <div className="flex flex-col gap-4">
      <PageHeader
        title={t.expenses.title}
        actions={
          <>
            <Segmented
              label={t.units.view}
              value={state.view}
              onChange={(view) => state.set({ view: view === "charts" ? "charts" : "" })}
              options={[
                { value: "list", label: <><List className="h-4 w-4" aria-hidden />{t.units.list}</> },
                { value: "charts", label: <><ChartColumn className="h-4 w-4" aria-hidden />{t.analytics.title}</> },
              ]}
            />
            {!showsCharts && (
              <Button icon={<ClipboardPaste />} className="max-sm:hidden" onClick={() => setIsPasting(true)}>
                {t.expenses.paste}
              </Button>
            )}
            <a href={expensesExportUrl(projectId, { ...state.query, sort: state.listQuery.sort, ascending: state.listQuery.ascending })} className={buttonClass("default", false, "max-sm:hidden")}>
              <Download className="h-4 w-4" aria-hidden />
              {t.expenses.export}
            </a>
          </>
        }
      />
      {!showsCharts && (
        <Button variant="primary" icon={<Plus />} className="!h-10 sm:hidden" onClick={() => create({ kind: "expense" })}>
          {t.expenses.newRow}
        </Button>
      )}
      <ExpenseFilterBar state={state} />
      {showsCharts ? (
        <ExpenseAnalytics state={state} onOpen={setOpened} />
      ) : (
        <div className="min-w-0">
          {list.isPending ? (
            <Loading rows={12} />
          ) : list.data === undefined ? (
            <LoadError onRetry={() => void list.refetch()} />
          ) : (
            <>
              {selected.size > 0 ? <BulkBar selected={selected} onDone={() => setSelected(new Set())} /> : <Totals total={list.data.total} />}
              <div className="hidden sm:block">
                <ExpenseTable expenses={list.data.items} state={state} selected={selected} onSelect={select} onOpen={setOpened} onRepeat={repeat} />
              </div>
              <ExpenseCards expenses={list.data.items} onOpen={setOpened} />
              {list.data.items.length === 0 && (
                <EmptyState title={hasNothing ? t.expenses.firstTitle : t.expenses.emptyTitle} text={hasNothing ? t.expenses.firstText : t.expenses.emptyText} />
              )}
              <Pager page={list.data.page} pageSize={list.data.pageSize} count={list.data.total.count} onChange={(page) => state.set({ page: String(page) })} />
            </>
          )}
        </div>
      )}
      {opened && <ExpenseDrawer expense={opened} onClose={() => setOpened(null)} />}
      {isPasting && <PasteDialog onClose={() => setIsPasting(false)} />}
    </div>
  );
}

function Totals({ total }: { total: MoneyTotal }) {
  const t = useText();
  return (
    <div className="flex min-h-10 flex-wrap items-baseline gap-x-5 gap-y-0.5 pb-1" aria-live="polite">
      <span className="text-subtle">{t.expenses.found(total.count)}</span>
      <span className="text-lg font-semibold">{format.money(total.gel, "GEL")}</span>
      <span className="text-lg font-semibold">{format.money(total.usd, "USD")}</span>
      {total.usd !== 0 && total.gel !== 0 && <span className="text-subtle">{t.expenses.together(format.roundMoney(total.allInGel, "GEL"))}</span>}
    </div>
  );
}

/** What can be done to all the selected expenses at once. */
function BulkBar({ selected, onDone }: { selected: ReadonlySet<string>; onDone: () => void }) {
  const t = useText();
  const projectId = useProjectId();
  const categories = useCategories(projectId).data ?? [];
  const change = useChangeExpenses(projectId);
  const remove = useRemoveExpenses(projectId);
  const ids = [...selected];
  const apply = async (fields: { categoryId?: string; date?: string; isConstruction?: boolean }) => {
    const { count } = await change.mutateAsync({ ids, ...fields });
    showToast({ tone: "good", text: t.expenses.changed(count) });
    onDone();
  };
  return (
    <div className="mb-1 flex min-h-10 flex-wrap items-center gap-2 rounded-md bg-brand-tint px-3 py-1">
      <b className="mr-2 font-semibold text-brand-strong">{t.expenses.selected(selected.size)}</b>
      <Select aria-label={t.expenses.setCategory} className="w-48" value="" onChange={(event) => void apply({ categoryId: event.target.value })}>
        <option value="">{t.expenses.setCategory}</option>
        {categories.map((category) => (
          <option key={category.id} value={category.id}>
            {category.name}
          </option>
        ))}
      </Select>
      <Select aria-label={t.expenses.setKind} className="w-40" value="" onChange={(event) => void apply({ isConstruction: event.target.value === "construction" })}>
        <option value="">{t.expenses.setKind}</option>
        <option value="construction">{t.expenses.construction}</option>
        <option value="other">{t.expenses.other}</option>
      </Select>
      <Popover className="p-3" trigger={(props) => <Button {...props}>{t.expenses.setDate}</Button>}>
        {() => <BulkDate onApply={(date) => void apply({ date })} />}
      </Popover>
      <Button variant="danger" onClick={() => void remove(ids).then(onDone)}>
        {t.common.delete}
      </Button>
      <Button variant="subtle" className="ml-auto" onClick={onDone}>
        {t.common.cancel}
      </Button>
    </div>
  );
}

function BulkDate({ onApply }: { onApply: (date: string) => void }) {
  const t = useText();
  const [date, setDate] = useState<string | null>(format.today());
  return (
    <form
      className="flex items-center gap-2"
      onSubmit={(event) => {
        event.preventDefault();
        if (date !== null) {
          onApply(date);
        }
      }}
    >
      <DateInput autoFocus className="w-36" aria-label={t.common.date} value={date} onChange={setDate} />
      <Button type="submit" variant="primary">
        {t.common.save}
      </Button>
    </form>
  );
}
