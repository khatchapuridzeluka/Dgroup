import type { Deal, DealAccountingRequest, DealTotals } from "../api/client";
import { useUpdateAccounting } from "../api/hooks";
import { useChangedIds } from "../api/live";
import * as format from "../format";
import { useText } from "../text";
import { AmountCell, TextCell } from "./cells";
import { unitLabel, useProject } from "./project";
import { Figure, Strip } from "./ui";

function useSave() {
  const update = useUpdateAccounting();
  return (deal: Deal, change: Partial<DealAccountingRequest>) => update.mutate({ id: deal.id, body: { ...deal.accounting, ...change } });
}

/** What of each deal went through the bank and what still has to. */
export function BankTable({ deals, totals, onOpen }: { deals: Deal[]; totals: DealTotals; onOpen: (deal: Deal) => void }) {
  const t = useText();
  const project = useProject();
  const changed = useChangedIds();
  const save = useSave();
  return (
    <div className="flex flex-col gap-4">
      <Strip>
        <Figure label={t.deals.bankAmount} value={format.roundMoney(totals.bankAmount, "USD")} />
        <Figure label={t.deals.bankPlanned} value={format.roundMoney(totals.bankPlanned, "USD")} />
        {project?.bankTarget != null && <Figure label={t.deals.bankTarget} value={format.roundMoney(project.bankTarget, "USD")} />}
        {totals.bankMissing != null && <Figure label={t.deals.bankMissing} value={format.roundMoney(totals.bankMissing, "USD")} />}
      </Strip>
      <div className="overflow-x-auto xl:overflow-visible">
        <table className="sheet min-w-[760px]">
          <thead className="z-10 xl:sticky xl:top-0">
            <tr>
              <th className="w-40">{t.deals.unit}</th>
              <th>{t.deals.buyer}</th>
              <th className="right w-32">{t.deals.price}</th>
              <th className="right w-32">{t.deals.remaining}, $</th>
              <th className="right w-44">{t.deals.bankAmount}</th>
              <th className="right w-44">{t.deals.bankPlanned}</th>
            </tr>
          </thead>
          <tbody>
            {deals
              .filter((deal) => deal.kind === "Sale")
              .map((deal) => (
                <tr key={deal.id} data-changed={changed.has(deal.id)} className="group">
                  <UnitAndBuyer deal={deal} onOpen={onOpen} />
                  <td className="right num text-subtle">{format.number(deal.price)}</td>
                  <td className="right num text-subtle">{deal.isPaid ? "" : format.number(deal.remaining)}</td>
                  <td className="right">
                    <AmountCell optional label={t.deals.bankAmount} value={deal.accounting.bankAmount ?? null} onSave={(bankAmount) => save(deal, { bankAmount })} />
                  </td>
                  <td className="right">
                    <AmountCell optional label={t.deals.bankPlanned} value={deal.accounting.bankPlanned ?? null} onSave={(bankPlanned) => save(deal, { bankPlanned })} />
                  </td>
                </tr>
              ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

/** What each buyer pays for connecting the utilities, and what the VAT is and is not paid on yet. */
export function UtilitiesTable({ deals, totals, onOpen }: { deals: Deal[]; totals: DealTotals; onOpen: (deal: Deal) => void }) {
  const t = useText();
  const changed = useChangedIds();
  const save = useSave();
  return (
    <div className="flex flex-col gap-4">
      <Strip>
        <Figure label={t.deals.utilityPaidTotal} value={format.roundMoney(totals.utilityPaid, "GEL")} />
        <Figure label={t.deals.utilityDueTotal} value={format.roundMoney(totals.utilityDue, "GEL")} />
        <Figure label={t.deals.vatPaidTotal} value={format.roundMoney(totals.vatPaid, "GEL")} />
        <Figure label={t.deals.vatPendingTotal} value={format.roundMoney(totals.vatPending, "GEL")} />
      </Strip>
      <div className="overflow-x-auto xl:overflow-visible">
        <table className="sheet min-w-[900px]">
          <thead className="z-10 xl:sticky xl:top-0">
            <tr>
              <th className="w-40">{t.deals.unit}</th>
              <th>{t.deals.buyer}</th>
              <th className="right w-32">{t.deals.utilityFee}</th>
              <th className="w-28">{t.deals.utilityPaid}</th>
              <th className="right w-36">{t.deals.vatPaid}</th>
              <th className="w-36">{t.deals.vatPeriod}</th>
              <th className="right w-36">{t.deals.vatPending}</th>
            </tr>
          </thead>
          <tbody>
            {deals
              .filter((deal) => deal.unitType !== "Parking")
              .map((deal) => (
                <tr key={deal.id} data-changed={changed.has(deal.id)} className="group">
                  <UnitAndBuyer deal={deal} onOpen={onOpen} />
                  <td className="right">
                    <AmountCell optional label={t.deals.utilityFee} value={deal.accounting.utilityFee ?? null} onSave={(utilityFee) => save(deal, { utilityFee })} />
                  </td>
                  <td>
                    {deal.accounting.utilityFee != null && (
                      <input
                        type="checkbox"
                        aria-label={`${t.deals.utilityPaid}: ${deal.buyerName}`}
                        checked={deal.accounting.isUtilityFeePaid}
                        onChange={(event) => save(deal, { isUtilityFeePaid: event.target.checked })}
                        className="block h-4 w-4 accent-brand"
                      />
                    )}
                  </td>
                  <td className="right">
                    <AmountCell optional label={t.deals.vatPaid} value={deal.accounting.vatPaid ?? null} onSave={(vatPaid) => save(deal, { vatPaid })} />
                  </td>
                  <td>
                    <TextCell label={t.deals.vatPeriod} value={deal.accounting.vatPeriod ?? ""} onSave={(vatPeriod) => save(deal, { vatPeriod })} className="text-subtle" />
                  </td>
                  <td className="right">
                    <AmountCell optional label={t.deals.vatPending} value={deal.accounting.vatPending ?? null} onSave={(vatPending) => save(deal, { vatPending })} />
                  </td>
                </tr>
              ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

function UnitAndBuyer({ deal, onOpen }: { deal: Deal; onOpen: (deal: Deal) => void }) {
  const t = useText();
  return (
    <>
      <td>
        <button type="button" onClick={() => onOpen(deal)} className="font-medium text-brand hover:underline">
          {unitLabel(t, { type: deal.unitType, number: deal.unitNumber })}
        </button>
      </td>
      <td className="max-w-0 truncate">{deal.buyerName}</td>
    </>
  );
}
