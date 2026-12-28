import { type KeyboardEvent, useRef, useState } from "react";
import { Phone, Plus, Trash2 } from "lucide-react";
import type { Deal, Payment, PaymentMethod, PaymentRequest } from "../api/client";
import { useAddPayment, useUpdateDeal, useUpdatePayment } from "../api/hooks";
import { useChangedIds } from "../api/live";
import * as format from "../format";
import { errorText, useText } from "../text";
import { AmountCell, DateCell, SelectCell, TextCell } from "./cells";
import { DealForm } from "./DealForm";
import { AmountInput, DateInput } from "./inputs";
import { unitLabel } from "./project";
import { useRemove } from "./remove";
import { Button, ConfirmDelete, IconButton, Lozenge, Meter, Modal } from "./ui";

/** The buyer of a unit: what is agreed, what is paid, and every payment, all of which can be changed in place. */
export function DealDetails({ deal, onDeleted }: { deal: Deal; onDeleted: () => void }) {
  const t = useText();
  const [isEditing, setIsEditing] = useState(false);
  const [isDeleting, setIsDeleting] = useState(false);
  const remove = useRemove();
  const unit = unitLabel(t, { type: deal.unitType, number: deal.unitNumber });
  return (
    <section>
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <h3 className="text-base font-semibold">{deal.buyerName}</h3>
          <div className="mt-1 flex flex-wrap items-center gap-1.5">
            {deal.kind !== "Sale" && <Lozenge tone={deal.kind === "Barter" ? "barter" : "warn"}>{t.dealKind[deal.kind]}</Lozenge>}
            {deal.isPaid && <Lozenge tone="good">{t.units.fullyPaid}</Lozenge>}
            {deal.isMortgage && <Lozenge>{t.deals.mortgage}</Lozenge>}
            {deal.isRegistered && <Lozenge>{t.deals.registered}</Lozenge>}
          </div>
          {deal.phone && (
            <a href={`tel:${deal.phone.replace(/\s/g, "")}`} className="num mt-1.5 inline-flex items-center gap-1.5 text-brand hover:underline">
              <Phone className="h-3.5 w-3.5" aria-hidden />
              {deal.phone}
            </a>
          )}
        </div>
        <span className="flex shrink-0 gap-1">
          <Button small onClick={() => setIsEditing(true)}>
            {t.common.edit}
          </Button>
          <IconButton label={t.deals.deleteTitle} icon={<Trash2 />} className="!h-7 !w-7" onClick={() => setIsDeleting(true)} />
        </span>
      </div>

      {deal.price > 0 && (
        <div className="mt-4">
          <div className="flex items-baseline justify-between">
            <span className="text-lg font-semibold">{format.money(deal.paid, "USD")}</span>
            <span className="text-subtle">{format.money(deal.price, "USD")}</span>
          </div>
          <Meter percent={deal.paidPercent} label={t.units.paidPercent(deal.paidPercent)} className="mt-1.5" />
          <div className="mt-1.5 flex items-baseline justify-between text-[13px] text-subtle">
            <span>{t.units.paidPercent(deal.paidPercent)}</span>
            <span>
              {t.deals.remaining}: <b className="num font-semibold text-ink">{format.money(deal.remaining, "USD")}</b>
            </span>
          </div>
        </div>
      )}
      {deal.note && <p className="mt-3 whitespace-pre-line rounded bg-sunken px-3 py-2 text-[13px] text-subtle">{deal.note}</p>}

      <h3 className="mb-1 mt-6 font-semibold">
        {t.deals.payments} <span className="num font-normal text-faint">{deal.payments.length}</span>
      </h3>
      <Payments deal={deal} />

      {isEditing && <EditDeal deal={deal} onClose={() => setIsEditing(false)} />}
      {isDeleting && (
        <ConfirmDelete
          title={t.deals.deleteTitle}
          text={t.deals.deleteText(deal.buyerName, deal.payments.length)}
          onClose={() => setIsDeleting(false)}
          onConfirm={() => {
            setIsDeleting(false);
            void remove({ type: "Deal", id: deal.id, title: `${unit}, ${deal.buyerName}` }).then(onDeleted);
          }}
        />
      )}
    </section>
  );
}

const FormId = "deal-form";

function EditDeal({ deal, onClose }: { deal: Deal; onClose: () => void }) {
  const t = useText();
  const update = useUpdateDeal();
  const [error, setError] = useState<unknown>(null);
  return (
    <Modal
      title={t.deals.editTitle}
      onClose={onClose}
      footer={
        <>
          <Button variant="subtle" onClick={onClose}>
            {t.common.cancel}
          </Button>
          <Button variant="primary" type="submit" form={FormId} disabled={update.isPending}>
            {t.common.save}
          </Button>
        </>
      }
    >
      <DealForm id={FormId} deal={deal} error={error} onSubmit={(_unitId, body) => update.mutateAsync({ id: deal.id, body }).then(onClose, setError)} />
    </Modal>
  );
}

const toRequest = (payment: Payment): PaymentRequest => ({ amount: payment.amount, date: payment.date, method: payment.method, note: payment.note });

function Payments({ deal }: { deal: Deal }) {
  const t = useText();
  const update = useUpdatePayment();
  const remove = useRemove();
  const changed = useChangedIds();
  return (
    <table className="sheet table-fixed">
      <colgroup>
        <col className="w-[128px]" />
        <col className="w-[112px]" />
        <col />
        <col className="w-9" />
      </colgroup>
      <thead>
        <tr>
          <th>{t.common.date}</th>
          <th className="right">{t.common.amount}, $</th>
          <th>{t.common.note}</th>
          <th />
        </tr>
      </thead>
      <tbody>
        <AddPaymentRow dealId={deal.id} />
        {[...deal.payments].reverse().map((payment) => {
          const save = (change: Partial<PaymentRequest>) => update.mutate({ id: payment.id, body: { ...toRequest(payment), ...change } });
          return (
            <tr key={payment.id} data-changed={changed.has(payment.id)} className="group" title={payment.source ? t.common.fromExcel(payment.source) : undefined}>
              <td>
                <DateCell optional label={t.common.date} value={payment.date ?? null} onSave={(date) => save({ date })} placeholder={t.common.noDate} />
              </td>
              <td className="right font-medium">
                <AmountCell label={t.common.amount} value={payment.amount} onSave={(amount) => save({ amount: amount! })} />
              </td>
              <td>
                <TextCell label={t.common.note} value={payment.note ?? ""} onSave={(note) => save({ note })} className="text-[13px] text-subtle" />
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
          );
        })}
        {deal.payments.length === 0 && (
          <tr>
            <td colSpan={4} className="text-faint">
              {t.deals.noPayments}
            </td>
          </tr>
        )}
      </tbody>
    </table>
  );
}

function AddPaymentRow({ dealId }: { dealId: string }) {
  const t = useText();
  const add = useAddPayment();
  const [date, setDate] = useState<string | null>(format.today());
  const [amount, setAmount] = useState<number | null>(null);
  const [note, setNote] = useState("");
  const [round, setRound] = useState(0);
  const [problem, setProblem] = useState<string | null>(null);
  const amountField = useRef<HTMLInputElement>(null);

  const save = async () => {
    if ((amount ?? 0) === 0) {
      setProblem(t.errors.AmountRequired);
      amountField.current?.focus();
      return;
    }

    try {
      await add.mutateAsync({ dealId, body: { amount: amount!, date, note } });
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
        <td>
          <AmountInput
            key={round}
            ref={amountField}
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
          <input autoComplete="off" aria-label={t.common.note} placeholder={t.common.note} value={note} onChange={(event) => setNote(event.target.value)} onKeyDown={onKeyDown} className="field" />
        </td>
        <td>
          <button
            type="button"
            aria-label={t.deals.addPayment}
            title={t.deals.addPayment}
            onClick={() => void save()}
            className="flex h-8 w-7 items-center justify-center rounded-md bg-brand text-on-brand hover:bg-brand-strong"
          >
            <Plus className="h-4 w-4" />
          </button>
        </td>
      </tr>
      {problem && (
        <tr>
          <td colSpan={4} role="alert" className="text-[13px] text-bad-ink">
            {problem}
          </td>
        </tr>
      )}
    </>
  );
}

const methodOptions = (t: ReturnType<typeof useText>) => [
  { value: "" as const, label: "—" },
  ...(Object.keys(t.method) as PaymentMethod[]).map((key) => ({ value: key, label: t.method[key] })),
];

export function MethodCell({ payment, onSave }: { payment: Payment; onSave: (method: PaymentMethod | null) => void }) {
  const t = useText();
  return (
    <SelectCell<PaymentMethod | ""> label={t.common.method} value={payment.method ?? ""} options={methodOptions(t)} onSave={(method) => onSave(method === "" ? null : method)}>
      {payment.method ? t.method[payment.method] : <span className="text-field opacity-0 group-hover:opacity-100">—</span>}
    </SelectCell>
  );
}
