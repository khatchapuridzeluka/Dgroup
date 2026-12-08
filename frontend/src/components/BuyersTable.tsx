import { useState } from "react";
import { PanelRight, Search } from "lucide-react";
import type { Deal, DealRequest } from "../api/client";
import { useUpdateDeal } from "../api/hooks";
import { useChangedIds } from "../api/live";
import * as format from "../format";
import { useText } from "../text";
import { AmountCell, TextCell } from "./cells";
import { PhoneList, PhoneRow } from "./PhoneList";
import { unitLabel } from "./project";
import { EmptyState, IconButton, Lozenge, Meter, Segmented, Select } from "./ui";

export type DealState = "all" | "owing" | "paid";
export type DealSort = "unit" | "remaining";

const toRequest = (deal: Deal): DealRequest => ({
  kind: deal.kind,
  buyerName: deal.buyerName,
  phone: deal.phone,
  price: deal.price,
  signedOn: deal.signedOn,
  isMortgage: deal.isMortgage,
  isRegistered: deal.isRegistered,
  note: deal.note,
});

export function BuyersTable({
  deals,
  state,
  sort,
  onState,
  onSort,
  onOpen,
}: {
  deals: Deal[];
  state: DealState;
  sort: DealSort;
  onState: (state: DealState) => void;
  onSort: (sort: DealSort) => void;
  onOpen: (deal: Deal) => void;
}) {
  const t = useText();
  const update = useUpdateDeal();
  const changed = useChangedIds();
  const [search, setSearch] = useState("");
  const typed = search.trim().toLowerCase();
  const label = (deal: Deal) => unitLabel(t, { type: deal.unitType, number: deal.unitNumber });
  const shown = deals
    .filter((deal) => state === "all" || (deal.kind === "Sale" && deal.isPaid === (state === "paid")))
    .filter((deal) => typed === "" || [deal.buyerName, deal.phone, label(deal)].some((text) => text?.toLowerCase().includes(typed)))
    .sort((a, b) => (sort === "remaining" ? b.remaining - a.remaining : 0));
  const sum = (value: (deal: Deal) => number) => shown.filter((deal) => deal.kind === "Sale").reduce((total, deal) => total + value(deal), 0);
  const save = (deal: Deal, change: Partial<DealRequest>) => update.mutate({ id: deal.id, body: { ...toRequest(deal), ...change } });

  return (
    <div>
      <div className="flex flex-wrap items-center gap-2 pb-3">
        <span className="relative block w-full sm:w-72">
          <Search className="pointer-events-none absolute left-2 top-2 h-4 w-4 text-subtle" aria-hidden />
          <input type="search" aria-label={t.shell.search} placeholder={t.deals.searchPlaceholder} value={search} onChange={(event) => setSearch(event.target.value)} className="field !pl-8" />
        </span>
        <Segmented
          label={t.deals.state}
          value={state}
          onChange={onState}
          options={[
            { value: "all", label: t.deals.all },
            { value: "owing", label: t.deals.owing },
            { value: "paid", label: t.deals.paidUp },
          ]}
        />
        <Select aria-label={t.deals.sort} className="w-52" value={sort} onChange={(event) => onSort(event.target.value as DealSort)}>
          <option value="unit">{t.deals.byUnit}</option>
          <option value="remaining">{t.deals.byRemaining}</option>
        </Select>
      </div>
      <PhoneList>
        {shown.map((deal) => (
          <PhoneRow
            key={deal.id}
            title={deal.buyerName}
            note={label(deal)}
            value={
              deal.kind !== "Sale" ? (
                <Lozenge tone={deal.kind === "Barter" ? "barter" : "warn"}>{t.dealKind[deal.kind]}</Lozenge>
              ) : deal.isPaid ? (
                <Lozenge tone="good">{t.units.fullyPaid}</Lozenge>
              ) : (
                format.money(deal.remaining, "USD")
              )
            }
            isChanged={changed.has(deal.id)}
            onClick={() => onOpen(deal)}
          >
            {deal.price > 0 && !deal.isPaid && <Meter percent={deal.paidPercent} label={t.units.paidPercent(deal.paidPercent)} className="mt-1.5" />}
          </PhoneRow>
        ))}
      </PhoneList>
      <div className="hidden overflow-x-auto sm:block xl:overflow-visible">
        <table className="sheet min-w-[920px] table-fixed">
          <colgroup>
            <col className="w-[150px]" />
            <col />
            <col className="w-[130px]" />
            <col className="w-[104px]" />
            <col className="w-[150px]" />
            <col className="w-[104px]" />
            <col className="w-[104px]" />
            <col className="w-10" />
          </colgroup>
          <thead className="z-10 xl:sticky xl:top-0">
            <tr>
              <th>{t.deals.unit}</th>
              <th>{t.deals.buyer}</th>
              <th>{t.deals.phone}</th>
              <th className="right">{t.deals.price}</th>
              <th>{t.deals.progress}</th>
              <th className="right">{t.deals.paid}, $</th>
              <th className="right">{t.deals.remaining}, $</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {shown.map((deal) => (
              <tr key={deal.id} data-changed={changed.has(deal.id) || deal.payments.some((payment) => changed.has(payment.id))} className="group">
                <td>
                  <button type="button" onClick={() => onOpen(deal)} className="max-w-full truncate font-medium text-brand hover:underline">
                    {label(deal)}
                  </button>
                </td>
                <td>
                  <div className="@container">
                    <TextCell required label={t.deals.buyer} value={deal.buyerName} onSave={(buyerName) => save(deal, { buyerName })}>
                      <span className="truncate" title={deal.buyerName}>
                        {deal.buyerName}
                      </span>
                      <span className="ml-1.5 flex shrink-0 gap-1">
                        {deal.kind !== "Sale" && <Lozenge tone={deal.kind === "Barter" ? "barter" : "warn"}>{t.dealKind[deal.kind]}</Lozenge>}
                        {deal.isMortgage && <Lozenge className="@max-[300px]:hidden">{t.deals.mortgage}</Lozenge>}
                        {deal.isRegistered && <Lozenge className="@max-[220px]:hidden">{t.deals.registered}</Lozenge>}
                      </span>
                    </TextCell>
                  </div>
                </td>
                <td>
                  <TextCell label={t.deals.phone} value={deal.phone ?? ""} onSave={(phone) => save(deal, { phone })} className="num whitespace-nowrap text-subtle" />
                </td>
                <td className="right font-medium">
                  <AmountCell label={t.deals.price} value={deal.price === 0 ? null : deal.price} onSave={(price) => save(deal, { price: price! })} />
                </td>
                <td>
                  {deal.price > 0 && (
                    <button type="button" onClick={() => onOpen(deal)} className="flex w-full items-center gap-2" title={t.deals.paymentsCount(deal.payments.length)}>
                      <Meter percent={deal.paidPercent} label={t.units.paidPercent(deal.paidPercent)} className="flex-1" />
                      <span className="num w-9 text-right text-[13px] text-subtle">{deal.paidPercent}%</span>
                    </button>
                  )}
                </td>
                <td className="right num">{deal.paid === 0 ? "" : format.number(deal.paid)}</td>
                <td className="right num font-medium">{deal.isPaid || deal.remaining === 0 ? "" : format.number(deal.remaining)}</td>
                <td className="!px-0">
                  <IconButton
                    label={t.common.open}
                    icon={<PanelRight />}
                    className="opacity-0 focus:opacity-100 group-hover:opacity-100 pointer-coarse:opacity-100"
                    onClick={() => onOpen(deal)}
                  />
                </td>
              </tr>
            ))}
          </tbody>
          {shown.length > 0 && (
            <tfoot>
              <tr>
                <td>{t.common.total}</td>
                <td />
                <td />
                <td className="right num">{format.number(sum((deal) => deal.price))}</td>
                <td />
                <td className="right num">{format.number(sum((deal) => deal.paid))}</td>
                <td className="right num">{format.number(sum((deal) => deal.remaining))}</td>
                <td />
              </tr>
            </tfoot>
          )}
        </table>
      </div>
      {shown.length === 0 && <EmptyState title={t.deals.nothingFits} />}
    </div>
  );
}
