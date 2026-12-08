import { useState } from "react";
import { Link, useNavigate } from "react-router";
import { useDashboard, useUnits } from "../api/hooks";
import type { Dashboard } from "../api/client";
import { Building, StatusLegend } from "../components/Building";
import { useCreate } from "../components/CreateDialog";
import { ChartLegend, MonthChart, useTableToggle } from "../components/MonthChart";
import { useCategoryMap, useProjectId } from "../components/project";
import { RankedBars } from "../components/RankedBars";
import { Button, buttonClass, EmptyState, Figure, Loading, LoadError, Meter, Panel, Segmented, Strip } from "../components/ui";
import * as format from "../format";
import { useText } from "../text";

const ShownCategories = 8;

export function OverviewPage() {
  const projectId = useProjectId();
  const dashboard = useDashboard(projectId);
  if (dashboard.isPending) {
    return <Loading rows={8} />;
  }

  return dashboard.data === undefined ? <LoadError onRetry={() => void dashboard.refetch()} /> : <Overview data={dashboard.data} />;
}

function Overview({ data }: { data: Dashboard }) {
  const t = useText();
  const projectId = useProjectId();
  const navigate = useNavigate();
  const create = useCreate();
  const units = useUnits(projectId).data?.units ?? [];
  const apartments = data.units.find((type) => type.type === "Apartment");

  if (data.spent.count === 0 && data.units.length === 0) {
    return (
      <EmptyState
        title={t.overview.emptyTitle}
        text={t.overview.emptyText}
        actions={
          <>
            <Button variant="primary" onClick={() => create({ kind: "expense" })}>
              {t.common.add}
            </Button>
            <Link to={`/p/${projectId}/excel`} className={buttonClass()}>
              {t.excel.importTitle}
            </Link>
          </>
        }
      />
    );
  }

  const path = `/p/${projectId}`;
  return (
    <div className="flex flex-col gap-5">
      <h1 className="sr-only">{t.nav.overview}</h1>
      <Strip>
        <Figure label={t.overview.sales} value={format.roundMoney(data.sales.price, "USD")} note={t.overview.salesNote(data.sales.sales)} to={`${path}/sales`} />
        <Figure
          label={t.overview.received}
          value={format.roundMoney(data.sales.paid, "USD")}
          note={t.overview.receivedNote(data.sales.paidPercent)}
          to={`${path}/sales?tab=payments`}
        >
          <Meter percent={data.sales.paidPercent} label={t.overview.received} className="mt-2" />
        </Figure>
        <Figure
          label={t.overview.remaining}
          value={format.roundMoney(data.sales.remaining, "USD")}
          note={t.overview.remainingNote(data.sales.sales - data.sales.fullyPaid)}
          to={`${path}/sales?state=owing&sort=remaining`}
        />
        <Figure
          label={t.overview.spent}
          value={format.roundMoney(data.spent.gel, "GEL")}
          note={t.overview.spentNote(format.roundMoney(data.spent.usd, "USD"))}
          to={`${path}/expenses`}
        />
        {apartments && (
          <Figure
            label={t.overview.free}
            value={apartments.free}
            note={t.overview.freeNote(t.units.areaValue(format.number(apartments.freeArea)), format.roundMoney(apartments.freeValue, "USD"))}
            to={`${path}/units?status=Free`}
          />
        )}
      </Strip>

      <div className="grid gap-5 xl:grid-cols-[minmax(0,1.55fr)_minmax(0,1fr)]">
        <MoneyByMonth data={data} />
        <Panel title={t.overview.building} note={t.overview.buildingHint} className="flex flex-col">
          <div className="flex flex-1 flex-col justify-between gap-4 p-4">
            <Building small units={units} onSelect={(unit) => void navigate(`${path}/units?unit=${unit.id}`)} />
            <StatusLegend units={units} />
          </div>
        </Panel>
      </div>

      <div className="grid gap-5 xl:grid-cols-[minmax(0,1fr)_minmax(0,1.55fr)]">
        <CategoriesPanel data={data} />
        <LatestExpenses data={data} />
      </div>
    </div>
  );
}

function MoneyByMonth({ data }: { data: Dashboard }) {
  const t = useText();
  const projectId = useProjectId();
  const navigate = useNavigate();
  const { isTable, toggle } = useTableToggle();
  const years = [...new Set(data.months.map((month) => month.month.slice(0, 4)))];
  const [year, setYear] = useState("all");
  const points = data.months
    .filter((month) => year === "all" || month.month.startsWith(year))
    .map((month) => ({ month: month.month, spent: month.spent.allInUsd, received: month.received }));
  return (
    <Panel
      title={t.overview.months}
      note={`${t.overview.inDollars} ${t.overview.monthsHint}`}
      actions={
        <>
          {years.length > 1 && (
            <Segmented
              label={t.expenses.period}
              value={year}
              onChange={setYear}
              options={[{ value: "all", label: t.common.all }, ...years.map((option) => ({ value: option, label: option }))]}
            />
          )}
          {toggle}
        </>
      }
    >
      <div className="p-4 pt-3">
        <ChartLegend />
        <div className="mt-2">
          <MonthChart
            points={points}
            currency="USD"
            height={280}
            withReceived
            isTable={isTable}
            onSelect={(month) => void navigate(`/p/${projectId}/expenses?from=${month}&to=${format.monthEnd(month)}`)}
          />
        </div>
        {data.sales.paymentsWithoutDate > 0 && (
          <p className="mt-2 text-xs text-faint">
            {t.overview.undated(data.sales.paymentsWithoutDate, format.roundMoney(data.sales.paidWithoutDate, "USD"))}{" "}
            <Link to={`/p/${projectId}/sales?tab=payments&undated=1`} className="text-brand hover:underline">
              {t.overview.undatedLink}
            </Link>
          </p>
        )}
      </div>
    </Panel>
  );
}

function CategoriesPanel({ data }: { data: Dashboard }) {
  const t = useText();
  const projectId = useProjectId();
  const navigate = useNavigate();
  const categories = useCategoryMap();
  return (
    <Panel
      title={t.overview.categories}
      actions={
        <Link to={`/p/${projectId}/expenses`} className="text-[13px] text-brand hover:underline">
          {t.overview.allCategories}
        </Link>
      }
    >
      <div className="p-2 pt-2">
        <RankedBars
          label={t.overview.categories}
          rows={data.categories.slice(0, ShownCategories).map((row) => ({
            key: row.categoryId,
            label: categories.get(row.categoryId)?.name,
            value: row.total.allInUsd,
            text: format.roundMoney(row.total.allInUsd, "USD"),
          }))}
          onSelect={(id) => void navigate(`/p/${projectId}/expenses?category=${id}`)}
        />
      </div>
    </Panel>
  );
}

function LatestExpenses({ data }: { data: Dashboard }) {
  const t = useText();
  const projectId = useProjectId();
  const categories = useCategoryMap();
  return (
    <Panel
      title={t.overview.latest}
      actions={
        <Link to={`/p/${projectId}/expenses`} className="text-[13px] text-brand hover:underline">
          {t.overview.allExpenses}
        </Link>
      }
    >
      <div className="overflow-x-auto px-4 pb-3 pt-1">
        <table className="sheet">
          <thead>
            <tr>
              <th>{t.common.date}</th>
              <th>{t.common.name}</th>
              <th className="hidden sm:table-cell">{t.expenses.category}</th>
              <th className="right">{t.common.amount}</th>
            </tr>
          </thead>
          <tbody>
            {data.latestExpenses.map((expense) => (
              <tr key={expense.id}>
                <td className="num w-24 whitespace-nowrap text-subtle">{format.date(expense.date)}</td>
                <td className="max-w-0">
                  <div className="truncate">
                    {expense.name} <span className="text-faint">{expense.supplier}</span>
                  </div>
                </td>
                <td className="hidden max-w-0 truncate text-subtle sm:table-cell">{categories.get(expense.categoryId)?.name}</td>
                <td className="right num whitespace-nowrap font-medium">{format.money(expense.amount, expense.currency)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Panel>
  );
}
