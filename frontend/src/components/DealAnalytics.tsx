import { Link } from "react-router";
import type { Deal, DealGroup, DealTotals } from "../api/client";
import { useDealAnalytics } from "../api/hooks";
import * as format from "../format";
import { useText } from "../text";
import { chart } from "../theme";
import { MonthChart, useTableToggle } from "./MonthChart";
import { unitLabel, useProject, useProjectId } from "./project";
import { SplitBar, Swatch } from "./SplitBar";
import { Figure, Loading, LoadError, Panel, Strip } from "./ui";

const money = (value: number) => format.roundMoney(value, "USD");

/** How the buyers pay: when the money came, how far each sale is, and what still has to come. */
export function DealAnalytics({ deals, totals, onOpen }: { deals: Deal[]; totals: DealTotals; onOpen: (deal: Deal) => void }) {
  const t = useText();
  const projectId = useProjectId();
  const project = useProject();
  const analytics = useDealAnalytics(projectId);
  const { isTable, toggle } = useTableToggle();

  if (analytics.isPending) {
    return <Loading rows={10} />;
  }

  if (analytics.data === undefined) {
    return <LoadError onRetry={() => void analytics.refetch()} />;
  }

  const data = analytics.data;
  const owing = deals.filter((deal) => deal.kind === "Sale" && !deal.isPaid).sort((a, b) => b.remaining - a.remaining);
  const average = (value: number | null | undefined) => (value == null ? "–" : money(value));
  return (
    <div className="flex flex-col gap-5">
      <Strip>
        <Figure label={t.dealCharts.averagePrice} value={average(data.averagePrice)} note={t.overview.salesNote(totals.sales)} />
        <Figure label={t.dealCharts.averagePayment} value={average(data.averagePayment)} note={t.dealCharts.payments(totals.payments)} />
        <Figure label={t.dealCharts.monthAverage} value={average(data.monthAverage)} note={t.dealCharts.datedOnly} />
        <Figure label={t.dealCharts.largestDebts} value={money(data.largestDebts)} note={t.dealCharts.ofDebt(format.percent(data.largestDebts, totals.remaining))} />
      </Strip>

      <Panel title={t.dealCharts.byMonth} note={t.dealCharts.byMonthNote} actions={data.months.length > 0 && toggle}>
        <div className="p-4 pt-2">
          {data.months.length > 0 && (
            <MonthChart
              isReceived
              height={240}
              currency="USD"
              isTable={isTable}
              average={data.monthAverage == null ? undefined : { value: data.monthAverage, label: "" }}
              points={data.months.map((row) => ({ month: row.month, spent: row.amount }))}
            />
          )}
          {totals.paymentsWithoutDate > 0 && (
            <p className="mt-2 text-[13px] text-subtle">
              {t.overview.undated(totals.paymentsWithoutDate, money(totals.paidWithoutDate))}{" "}
              <Link to={`/p/${projectId}/sales?tab=payments&undated=1`} className="text-brand hover:underline">
                {t.overview.undatedLink}
              </Link>
            </p>
          )}
        </div>
      </Panel>

      <div className="grid gap-5 lg:grid-cols-2">
        <Panel title={t.dealCharts.progress} note={t.dealCharts.progressNote}>
          <Groups
            rows={data.progress.map((group) => ({
              label: t.dealCharts.step(group.fromPercent!),
              group,
            }))}
          />
        </Panel>
        <Panel title={t.dealCharts.how} note={t.dealCharts.howNote}>
          <Groups
            rows={[
              { label: t.dealCharts.withMortgage, group: data.withMortgage },
              { label: t.dealCharts.withoutMortgage, group: data.withoutMortgage },
              { label: t.dealCharts.registered, group: data.registered },
              { label: t.dealCharts.notRegistered, group: data.notRegistered },
            ]}
          />
        </Panel>
      </div>

      {project?.bankTarget != null && totals.bankMissing != null && (
        <Panel title={t.dealCharts.bank} note={t.dealCharts.bankNote(money(project.bankTarget))}>
          <div className="p-4">
            <SplitBar
              parts={[
                { label: t.deals.bankAmount, value: totals.bankAmount, color: chart.received },
                { label: t.deals.bankPlanned, value: totals.bankPlanned, color: chart.spent },
                { label: t.deals.bankMissing, value: totals.bankMissing, color: chart.axis },
              ]}
            />
          </div>
        </Panel>
      )}

      {owing.length > 0 && (
        <Panel title={t.dealCharts.debts(owing.length)} note={t.dealCharts.debtsNote} actions={<PaidLegend />}>
          <Debts deals={owing} onOpen={onOpen} />
        </Panel>
      )}
    </div>
  );
}

function PaidLegend() {
  const t = useText();
  return (
    <span className="flex gap-4 text-[13px] text-subtle">
      <span className="flex items-center gap-1.5">
        <Swatch color={chart.received} />
        {t.deals.paid}
      </span>
      <span className="flex items-center gap-1.5">
        <Swatch color={chart.spent} />
        {t.deals.remaining}
      </span>
    </span>
  );
}

/** Paid and remaining on one scale, so a longer bar is more money. */
function PaidBar({ paid, remaining, largest }: { paid: number; remaining: number; largest: number }) {
  const t = useText();
  return (
    <span className="flex h-2.5 gap-0.5" title={`${t.deals.paid}: ${money(paid)}, ${t.deals.remaining}: ${money(remaining)}`}>
      {paid > 0 && <span className="rounded-[2px]" style={{ width: `${(paid / largest) * 100}%`, background: chart.received }} />}
      {remaining > 0 && <span className="rounded-[2px]" style={{ width: `${(remaining / largest) * 100}%`, background: chart.spent }} />}
    </span>
  );
}

function Groups({ rows }: { rows: { label: string; group: DealGroup }[] }) {
  const t = useText();
  const largest = Math.max(1, ...rows.map(({ group }) => group.paid + group.remaining));
  return (
    <div className="px-4 pb-4 pt-2">
      <PaidLegend />
      <ul className="mt-2 flex flex-col gap-3">
        {rows.map(({ label, group }) => (
          <li key={label}>
            <span className="mb-1 flex flex-wrap items-baseline justify-between gap-x-3">
              <span>
                {label} <span className="text-faint">{t.overview.salesNote(group.count)}</span>
              </span>
              <span className="num text-[13px] text-subtle">{group.fromPercent !== 100 && group.remaining > 0 && t.dealCharts.left(money(group.remaining))}</span>
            </span>
            <PaidBar paid={group.paid} remaining={group.remaining} largest={largest} />
          </li>
        ))}
      </ul>
    </div>
  );
}

function Debts({ deals, onOpen }: { deals: Deal[]; onOpen: (deal: Deal) => void }) {
  const t = useText();
  const largest = Math.max(...deals.map((deal) => deal.paid + deal.remaining));
  const last = (deal: Deal) => deal.payments.reduce<string | null>((newest, payment) => (payment.date != null && (newest === null || payment.date > newest) ? payment.date : newest), null);
  return (
    <div className="px-4 pb-3 pt-1">
      <table className="sheet">
        <thead>
          <tr>
            <th>{t.deals.buyer}</th>
            <th className="w-2/5 max-sm:hidden" />
            <th className="right">{t.deals.remaining}</th>
            <th className="right max-sm:hidden">{t.dealCharts.lastPayment}</th>
          </tr>
        </thead>
        <tbody>
          {deals.map((deal) => {
            const date = last(deal);
            const bar = <PaidBar paid={deal.paid} remaining={deal.remaining} largest={largest} />;
            return (
              <tr key={deal.id}>
                <td className="max-sm:py-1.5">
                  <button type="button" className="text-left text-brand hover:underline" onClick={() => onOpen(deal)}>
                    {deal.buyerName}
                  </button>
                  <span className="ml-2 whitespace-nowrap text-subtle">{unitLabel(t, { type: deal.unitType, number: deal.unitNumber })}</span>
                  <span className="mt-1 block sm:hidden">{bar}</span>
                </td>
                <td className="max-sm:hidden">{bar}</td>
                <td className="right num whitespace-nowrap">
                  <span className="mr-2 text-faint max-sm:hidden">{t.units.paidPercent(deal.paidPercent)}</span>
                  <b className="font-medium">{money(deal.remaining)}</b>
                </td>
                <td className="right num whitespace-nowrap text-subtle max-sm:hidden">{date === null ? "–" : format.date(date)}</td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}
