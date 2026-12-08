import { type ReactNode, useState } from "react";
import type { Currency, Expense, MoneyTotal } from "../api/client";
import { useExpenseSummary } from "../api/hooks";
import * as format from "../format";
import { recall, remember } from "../storage";
import { monthName, useText } from "../text";
import { categoryColor, chart } from "../theme";
import { CategoryMonths } from "./CategoryMonths";
import type { ExpenseFilterState } from "./expenseFilters";
import { MonthChart, useTableToggle } from "./MonthChart";
import { useCategoryMap, useProjectId } from "./project";
import { RankedBars } from "./RankedBars";
import { RunningChart } from "./RunningChart";
import { EmptyState, Figure, Loading, LoadError, Panel, Segmented, Strip } from "./ui";
import { YearChart } from "./YearChart";

const ShownRows = 10;

/**
 * The expenses that match the filters, as charts. A press on a month, category or company filters all the others, and the
 * same press takes it back; that is why each chart leaves out the filter it sets itself.
 */
export function ExpenseAnalytics({ state, onOpen }: { state: ExpenseFilterState; onOpen: (expense: Expense) => void }) {
  const t = useText();
  const projectId = useProjectId();
  const categories = useCategoryMap();
  const { filters, query, set } = state;
  const [currency, setCurrency] = useState<Currency>(recall("chartCurrency") === "USD" ? "USD" : "GEL");
  const month = filters.from !== "" && filters.from.endsWith("-01") && filters.to === format.monthEnd(filters.from) ? filters.from : undefined;
  const all = useExpenseSummary(projectId, query);
  const byTime = useExpenseSummary(projectId, month === undefined ? query : { ...query, from: undefined, to: undefined }).data;
  const byCategory = useExpenseSummary(projectId, { ...query, categoryId: undefined }).data;
  const bySupplier = useExpenseSummary(projectId, { ...query, supplier: undefined }).data;
  const monthTable = useTableToggle();

  if (all.isPending) {
    return <Loading rows={12} />;
  }

  if (all.data === undefined) {
    return <LoadError onRetry={() => void all.refetch()} />;
  }

  if (all.data.total.count === 0) {
    return <EmptyState title={t.expenses.emptyTitle} text={t.analytics.emptyText} />;
  }

  const data = all.data;
  const amount = (total: MoneyTotal) => (currency === "GEL" ? total.allInGel : total.allInUsd);
  const money = (total: MoneyTotal) => format.roundMoney(amount(total), currency);
  const share = (total: MoneyTotal, whole: MoneyTotal) => format.percent(amount(total), amount(whole));
  const top = data.months.reduce((best, row) => (amount(row.total) > amount(best.total) ? row : best));
  const sorted = <T extends { total: MoneyTotal }>(rows: readonly T[]) => [...rows].sort((a, b) => amount(b.total) - amount(a.total));
  const points = (byTime?.months ?? []).map((row) => ({ month: row.month, spent: amount(row.total) }));
  const selectMonth = (next: string) => set(next === month ? { from: "", to: "" } : { from: next, to: format.monthEnd(next) });

  return (
    <div className="flex flex-col gap-5">
      <div className="flex flex-wrap items-center justify-between gap-x-6 gap-y-2">
        <p className="text-subtle">{t.analytics.hint}</p>
        <Segmented
          label={t.common.currency}
          value={currency}
          onChange={(next) => {
            remember("chartCurrency", next);
            setCurrency(next);
          }}
          options={[
            { value: "GEL", label: "₾" },
            { value: "USD", label: "$" },
          ]}
        />
      </div>
      <Strip>
        <Figure label={t.analytics.total} value={money(data.total)} note={t.expenses.found(data.total.count)} />
        <Figure label={t.analytics.average} value={money(data.monthAverage)} note={t.analytics.monthCount(data.months.length)} />
        <Figure label={t.analytics.topMonth} value={money(top.total)} note={monthName(t, top.month)} />
        <Figure label={t.analytics.inGel} value={format.roundMoney(data.total.gel, "GEL")} note={t.analytics.original} />
        <Figure label={t.analytics.inUsd} value={format.roundMoney(data.total.usd, "USD")} note={t.analytics.original} />
      </Strip>

      <Panel title={t.expenses.byMonth} note={t.analytics.monthNote} actions={monthTable.toggle}>
        <div className="p-4 pt-2">
          <MonthChart
            height={260}
            currency={currency}
            points={points}
            selected={month}
            isTable={monthTable.isTable}
            average={byTime && { value: amount(byTime.monthAverage), label: "" }}
            onSelect={selectMonth}
          />
        </div>
      </Panel>

      <div className="grid gap-5 xl:grid-cols-2">
        <Panel title={t.analytics.running} note={t.analytics.runningNote}>
          <div className="p-4 pt-2">
            <RunningChart height={220} currency={currency} points={(byTime?.runningTotals ?? []).map((row) => ({ month: row.month, value: amount(row.total) }))} />
          </div>
        </Panel>
        <Panel title={t.analytics.years} note={t.analytics.yearsNote}>
          <div className="p-4 pt-2">
            <YearChart height={220} currency={currency} points={points} onSelect={selectMonth} />
          </div>
        </Panel>
      </div>

      <Panel title={t.analytics.categoryMonths} note={t.analytics.categoryMonthsNote}>
        <CategoryMonths
          currency={currency}
          months={(byTime?.months ?? []).map((row) => row.month)}
          categories={sorted(byTime?.categories ?? []).map((row) => ({ id: row.categoryId, name: categories.get(row.categoryId)?.name ?? "", value: amount(row.total) }))}
          cells={(byTime?.categoryMonths ?? []).map((row) => ({ categoryId: row.categoryId, month: row.month, value: amount(row.total) }))}
          onSelect={(category, cellMonth) => set({ view: "", category, from: cellMonth, to: format.monthEnd(cellMonth) })}
        />
      </Panel>

      <div className="grid gap-5 lg:grid-cols-2">
        <Ranking title={t.expenses.byCategory}>
          <RankedBars
            label={t.expenses.byCategory}
            rows={withSelected(sorted(byCategory?.categories ?? []), (row) => row.categoryId === filters.category).map((row) => ({
              key: row.categoryId,
              label: (
                <>
                  <span className="mr-1.5 inline-block h-2 w-2 rounded-[2px]" style={{ background: categoryColor(categories.get(row.categoryId)?.color) }} aria-hidden />
                  {categories.get(row.categoryId)?.name}
                </>
              ),
              value: amount(row.total),
              text: money(row.total),
              note: byCategory && share(row.total, byCategory.total),
              isSelected: row.categoryId === filters.category,
            }))}
            onSelect={(id) => set({ category: id === filters.category ? "" : id })}
          />
        </Ranking>
        <Ranking title={t.expenses.bySupplier}>
          <RankedBars
            label={t.expenses.bySupplier}
            rows={withSelected(sorted(bySupplier?.suppliers ?? []), (row) => row.supplier === filters.supplier).map((row) => ({
              key: row.supplier,
              label: row.supplier,
              value: amount(row.total),
              text: money(row.total),
              note: bySupplier && share(row.total, bySupplier.total),
              isSelected: row.supplier === filters.supplier,
            }))}
            onSelect={(supplier) => set({ supplier: supplier === filters.supplier ? "" : supplier })}
          />
        </Ranking>
        <Ranking title={t.analytics.byName} note={t.analytics.byNameNote}>
          <RankedBars
            label={t.analytics.byName}
            rows={sorted(data.names).slice(0, ShownRows).map((row) => ({
              key: row.name,
              label: row.name,
              value: amount(row.total),
              text: money(row.total),
              note: t.expenses.used(row.total.count),
            }))}
            onSelect={(name) => set({ view: "", search: name })}
          />
        </Ranking>
        <div className="flex min-w-0 flex-col gap-5">
          <Panel title={t.analytics.kinds}>
            <div className="flex flex-col gap-3 p-4">
              <div className="flex h-3 gap-0.5 overflow-hidden rounded" aria-hidden>
                <span style={{ flexGrow: Math.max(0, amount(data.construction)), background: chart.spent }} />
                <span style={{ flexGrow: Math.max(0, amount(data.other)), background: chart.axis }} />
              </div>
              <Kind color={chart.spent} label={t.expenses.construction} value={money(data.construction)} note={share(data.construction, data.total)} />
              <Kind color={chart.axis} label={t.expenses.other} value={money(data.other)} note={share(data.other, data.total)} />
            </div>
          </Panel>
          <Panel title={t.analytics.largest}>
            <div className="overflow-x-auto p-2">
              <table className="sheet">
                <tbody>
                  {data.largest.map((expense) => (
                    <tr key={expense.id}>
                      <td className="num w-24 whitespace-nowrap text-subtle">{format.date(expense.date)}</td>
                      <td>
                        <button type="button" className="text-left text-brand hover:underline" onClick={() => onOpen(expense)}>
                          {expense.name}
                        </button>
                        {expense.supplier && <span className="ml-2 text-subtle">{expense.supplier}</span>}
                      </td>
                      <td className="right num whitespace-nowrap font-medium">{format.money(expense.amount, expense.currency)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </Panel>
        </div>
      </div>
    </div>
  );
}

function Ranking({ title, note, children }: { title: string; note?: string; children: ReactNode }) {
  return (
    <Panel title={title} note={note}>
      <div className="p-2">{children}</div>
    </Panel>
  );
}

function Kind({ color, label, value, note }: { color: string; label: string; value: string; note: string }) {
  return (
    <div className="flex items-center gap-2">
      <span className="h-2.5 w-2.5 rounded-[2px]" style={{ background: color }} aria-hidden />
      <span className="flex-1">{label}</span>
      <span className="num text-faint">{note}</span>
      <b className="num font-semibold">{value}</b>
    </div>
  );
}

/** The largest rows, and the chosen one even when it is not among them. */
function withSelected<T>(rows: readonly T[], isSelected: (row: T) => boolean): T[] {
  const shown = rows.slice(0, ShownRows);
  const selected = rows.find(isSelected);
  return selected === undefined || shown.includes(selected) ? shown : [...shown.slice(0, -1), selected];
}
