import { useSearchParams } from "react-router";
import { Plus } from "lucide-react";
import { useDeals, useUnits } from "../api/hooks";
import type { Deal } from "../api/client";
import { BankTable, UtilitiesTable } from "../components/AccountingTables";
import { BuyersTable, type DealSort, type DealState } from "../components/BuyersTable";
import { useCreate } from "../components/CreateDialog";
import { DealAnalytics } from "../components/DealAnalytics";
import { PaymentsTable } from "../components/PaymentsTable";
import { useProjectId } from "../components/project";
import { Button, EmptyState, Figure, Loading, LoadError, Meter, PageHeader, Strip, Tabs } from "../components/ui";
import { UnitDrawer } from "../components/UnitDrawer";
import * as format from "../format";
import { useText } from "../text";

type Tab = "buyers" | "charts" | "payments" | "bank" | "utilities";

export function SalesPage() {
  const t = useText();
  const projectId = useProjectId();
  const create = useCreate();
  const list = useDeals(projectId);
  const units = useUnits(projectId).data?.units ?? [];
  const [params, setParams] = useSearchParams();
  const tab = (params.get("tab") as Tab | null) ?? "buyers";

  const set = (changes: Record<string, string | null>) =>
    setParams((current) => {
      const next = new URLSearchParams(current);
      for (const [name, value] of Object.entries(changes)) {
        if (value === null) {
          next.delete(name);
        } else {
          next.set(name, value);
        }
      }
      return next;
    });

  if (list.isPending) {
    return <Loading rows={10} />;
  }

  if (list.data === undefined) {
    return <LoadError onRetry={() => void list.refetch()} />;
  }

  const { deals, totals } = list.data;
  const opened = deals.find((deal) => deal.id === params.get("deal"));
  const openedUnit = units.find((unit) => unit.id === opened?.unitId);
  const open = (deal: Deal) => set({ deal: deal.id });
  return (
    <div className="flex flex-col gap-5">
      <PageHeader
        title={t.deals.title}
        actions={
          <>
            <Button icon={<Plus />} onClick={() => create({ kind: "payment" })}>
              {t.deals.addPayment}
            </Button>
            <Button icon={<Plus />} onClick={() => create({ kind: "deal" })}>
              {t.deals.addDeal}
            </Button>
          </>
        }
      />
      {deals.length === 0 ? (
        <EmptyState title={t.deals.emptyTitle} text={t.deals.emptyText} />
      ) : (
        <>
          <Strip>
            <Figure label={t.deals.priceTotal} value={format.roundMoney(totals.price, "USD")} note={t.overview.salesNote(totals.sales)} />
            <Figure label={t.deals.receivedTotal} value={format.roundMoney(totals.paid, "USD")} note={t.overview.receivedNote(totals.paidPercent)}>
              <Meter percent={totals.paidPercent} label={t.deals.receivedTotal} className="mt-2" />
            </Figure>
            <Figure label={t.deals.remainingTotal} value={format.roundMoney(totals.remaining, "USD")} note={t.overview.remainingNote(totals.sales - totals.fullyPaid)} />
          </Strip>
          <Tabs
            label={t.deals.title}
            value={tab}
            onChange={(next) => setParams(next === "buyers" ? {} : { tab: next })}
            tabs={[
              { value: "buyers", label: t.deals.buyers, count: deals.length },
              { value: "payments", label: t.deals.payments, count: totals.payments },
              { value: "bank", label: t.deals.bank },
              { value: "utilities", label: t.deals.utilities },
              { value: "charts", label: t.analytics.title },
            ]}
          />
          {tab === "buyers" && (
            <BuyersTable
              deals={deals}
              state={(params.get("state") as DealState | null) ?? "all"}
              sort={(params.get("sort") as DealSort | null) ?? "unit"}
              onState={(state) => set({ state: state === "all" ? null : state })}
              onSort={(sort) => set({ sort: sort === "unit" ? null : sort })}
              onOpen={open}
            />
          )}
          {tab === "payments" && (
            <PaymentsTable deals={deals} onlyUndated={params.get("undated") === "1"} onOnlyUndated={(value) => set({ undated: value ? "1" : null })} onOpen={open} />
          )}
          {tab === "charts" && <DealAnalytics deals={deals} totals={totals} onOpen={open} />}
          {tab === "bank" && <BankTable deals={deals} totals={totals} onOpen={open} />}
          {tab === "utilities" && <UtilitiesTable deals={deals} totals={totals} onOpen={open} />}
        </>
      )}
      {opened && openedUnit && <UnitDrawer unit={openedUnit} deal={opened} onClose={() => set({ deal: null })} />}
    </div>
  );
}
