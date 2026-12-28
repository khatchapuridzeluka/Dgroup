import { type KeyboardEvent, useState } from "react";
import { Plus, Trash2 } from "lucide-react";
import type { Deal, Payment, PaymentMethod, PaymentRequest } from "../api/client";
import { useAddPayment, useUpdatePayment } from "../api/hooks";
import { useChangedIds } from "../api/live";
import * as format from "../format";
import { errorText, useText } from "../text";
import { AmountCell, DateCell, TextCell } from "./cells";
import { MethodCell } from "./DealDetails";
import { AmountInput, DateInput } from "./inputs";
import { PhoneList, PhoneRow } from "./PhoneList";
import { Picker } from "./Picker";
import { unitLabel } from "./project";
import { useRemove } from "./remove";
import { Checkbox, EmptyState, IconButton, Select } from "./ui";

/** Every payment of every buyer, newest first, with a row to enter the next one. */
export function PaymentsTable({
  deals,
  onlyUndated,
  onOnlyUndated,
  onOpen,
}: {
  deals: Deal[];
  onlyUndated: boolean;
  onOnlyUndated: (value: boolean) => void;
  onOpen: (deal: Deal) => void;
}) {
  const t = useText();
  const update = useUpdatePayment();
  const remove = useRemove();
  const changed = useChangedIds();
  const payments = deals
    .flatMap((deal) => deal.payments.map((payment) => ({ payment, deal })))
    .filter(({ payment }) => !onlyUndated || payment.date == null)
    .sort((a, b) => (b.payment.date ?? "").localeCompare(a.payment.date ?? ""));
  const undated = deals.flatMap((deal) => deal.payments).filter((payment) => payment.date == null).length;
  const total = payments.reduce((sum, { payment }) => sum + payment.amount, 0);
  const save = (payment: Payment, change: Partial<PaymentRequest>) =>
    update.mutate({ id: payment.id, body: { amount: payment.amount, date: payment.date, method: payment.method, note: payment.note, ...change } });

  return (
    <div>
      <div className="flex flex-wrap items-center gap-x-5 gap-y-2 pb-2">
        <span className="text-subtle">{t.deals.paymentsCount(payments.length)}</span>
        <span className="text-lg font-semibold">{format.money(total, "USD")}</span>
        {undated > 0 && <Checkbox label={`${t.deals.onlyUndated} (${undated})`} checked={onlyUndated} onChange={(event) => onOnlyUndated(event.target.checked)} />}
        <span className="text-[13px] text-faint">{t.deals.newestFirst}</span>
      </div>
      <PhoneList>
        {payments.map(({ payment, deal }) => (
          <PhoneRow
            key={payment.id}
            title={deal.buyerName}
            note={`${payment.date == null ? t.common.noDate : format.date(payment.date)}, ${unitLabel(t, { type: deal.unitType, number: deal.unitNumber })}`}
            value={format.money(payment.amount, "USD")}
            isChanged={changed.has(payment.id)}
            onClick={() => onOpen(deal)}
          />
        ))}
      </PhoneList>
      <div className="hidden overflow-x-auto sm:block xl:overflow-visible">
        <table className="sheet min-w-[860px] table-fixed">
          <colgroup>
            <col className="w-[128px]" />
            <col />
            <col className="w-[150px]" />
            <col className="w-[120px]" />
            <col className="w-[140px]" />
            <col className="w-[24%]" />
            <col className="w-11" />
          </colgroup>
          <thead className="z-10 xl:sticky xl:top-0">
            <tr>
              <th>{t.common.date}</th>
              <th>{t.deals.buyer}</th>
              <th>{t.deals.unit}</th>
              <th className="right">{t.common.amount}, $</th>
              <th>{t.common.method}</th>
              <th>{t.common.note}</th>
              <th />
            </tr>
          </thead>
          <tbody>
            <AddRow deals={deals} />
            {payments.map(({ payment, deal }) => (
              <tr key={payment.id} data-changed={changed.has(payment.id)} className="group" title={payment.source ? t.common.fromExcel(payment.source) : undefined}>
                <td>
                  <DateCell optional label={t.common.date} placeholder={t.common.noDate} value={payment.date ?? null} onSave={(date) => save(payment, { date })} />
                </td>
                <td>
                  <button type="button" onClick={() => onOpen(deal)} className="max-w-full truncate hover:text-brand hover:underline">
                    {deal.buyerName}
                  </button>
                </td>
                <td className="truncate text-subtle">{unitLabel(t, { type: deal.unitType, number: deal.unitNumber })}</td>
                <td className="right font-medium">
                  <AmountCell label={t.common.amount} value={payment.amount} onSave={(amount) => save(payment, { amount: amount! })} />
                </td>
                <td>
                  <MethodCell payment={payment} onSave={(method) => save(payment, { method })} />
                </td>
                <td>
                  <TextCell label={t.common.note} value={payment.note ?? ""} onSave={(note) => save(payment, { note })} className="text-[13px] text-subtle" />
                </td>
                <td className="!px-0">
                  <IconButton
                    label={t.common.delete}
                    icon={<Trash2 />}
                    className="opacity-0 hover:!bg-bad-tint hover:!text-bad-ink focus:opacity-100 group-hover:opacity-100 pointer-coarse:opacity-100"
                    onClick={() => void remove({ type: "Payment", id: payment.id, title: `${deal.buyerName}, ${format.money(payment.amount, "USD")}` })}
                  />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {payments.length === 0 && <EmptyState title={t.deals.noPayments} />}
    </div>
  );
}

function AddRow({ deals }: { deals: Deal[] }) {
  const t = useText();
  const add = useAddPayment();
  const [date, setDate] = useState<string | null>(format.today());
  const [dealId, setDealId] = useState<string | null>(null);
  const [amount, setAmount] = useState<number | null>(null);
  const [method, setMethod] = useState<PaymentMethod | "">("");
  const [note, setNote] = useState("");
  const [round, setRound] = useState(0);
  const [problem, setProblem] = useState<string | null>(null);

  const save = async () => {
    if (dealId === null || (amount ?? 0) === 0) {
      setProblem(dealId === null ? t.deals.chooseBuyer : t.errors.AmountRequired);
      return;
    }

    try {
      await add.mutateAsync({ dealId, body: { amount: amount!, date, method: method === "" ? null : method, note } });
      setDealId(null);
      setAmount(null);
      setNote("");
      setProblem(null);
      setRound((count) => count + 1);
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
        <td>
          <DateInput aria-label={t.common.date} value={date} onChange={setDate} onKeyDown={onKeyDown} />
        </td>
        <td colSpan={2}>
          <Picker
            key={round}
            aria-label={t.deals.buyer}
            placeholder={t.deals.paymentFor}
            value={dealId}
            onChange={(id) => {
              setDealId(id);
              setProblem(null);
            }}
            options={[...deals]
              .sort((a, b) => Number(b.remaining > 0) - Number(a.remaining > 0))
              .map((deal) => ({
                id: deal.id,
                label: `${deal.buyerName}, ${unitLabel(t, { type: deal.unitType, number: deal.unitNumber })}`,
                hint: deal.isPaid ? t.deals.paidUp : format.money(deal.remaining, "USD"),
              }))}
          />
        </td>
        <td>
          <AmountInput
            key={round}
            aria-label={`${t.common.amount}, $`}
            placeholder="$"
            value={amount}
            onChange={(next) => {
              setAmount(next);
              setProblem(null);
            }}
            onKeyDown={onKeyDown}
          />
        </td>
        <td>
          <Select aria-label={t.common.method} value={method} onChange={(event) => setMethod(event.target.value as PaymentMethod | "")}>
            <option value="">{t.common.method}</option>
            {(Object.keys(t.method) as PaymentMethod[]).map((key) => (
              <option key={key} value={key}>
                {t.method[key]}
              </option>
            ))}
          </Select>
        </td>
        <td>
          <input autoComplete="off" aria-label={t.common.note} placeholder={t.common.note} value={note} onChange={(event) => setNote(event.target.value)} onKeyDown={onKeyDown} className="field" />
        </td>
        <td>
          <button
            type="button"
            aria-label={t.deals.addPayment}
            title={t.deals.addPayment}
            onClick={() => void save()}
            className="flex h-8 w-8 items-center justify-center rounded-md bg-brand text-on-brand hover:bg-brand-strong"
          >
            <Plus className="h-4 w-4" />
          </button>
        </td>
      </tr>
      {problem && (
        <tr>
          <td colSpan={7} role="alert" className="text-[13px] text-bad-ink">
            {problem}
          </td>
        </tr>
      )}
    </>
  );
}
