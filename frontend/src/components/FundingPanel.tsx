import { type KeyboardEvent, useState } from "react";
import { Pencil, Plus, Trash2 } from "lucide-react";
import type { Currency, FundingEntry, FundingEntryRequest, FundingEntryType, FundingSource } from "../api/client";
import { useAddFundingEntry, useUpdateFundingEntry, useUpdateFundingSource } from "../api/hooks";
import { useChangedIds } from "../api/live";
import * as format from "../format";
import { errorText, useText } from "../text";
import { AmountCell, DateCell, SelectCell, TextCell } from "./cells";
import { useCreate } from "./CreateDialog";
import { FundingSourceForm } from "./FundingForms";
import { AmountInput, DateInput } from "./inputs";
import { useRemove } from "./remove";
import { Button, ConfirmDelete, IconButton, Lozenge, Modal, Panel, Select, type Tone } from "./ui";

const entryTones: Record<FundingEntryType, Tone> = { Contribution: "good", Return: "neutral", Interest: "barter" };

/** One partner, bank or lender: what came in, what went back and the interest, each amount in its own row. */
export function FundingPanel({ source }: { source: FundingSource }) {
  const t = useText();
  const remove = useRemove();
  const create = useCreate();
  const [isEditing, setIsEditing] = useState(false);
  const [isDeleting, setIsDeleting] = useState(false);
  const figures = [
    { label: t.partners.contributed, value: source.contributed },
    { label: t.partners.returned, value: source.returned },
    { label: t.partners.interest, value: source.interest },
  ];
  return (
    <Panel
      title={
        <span className="flex items-center gap-2">
          {source.name} <Lozenge>{t.fundingKind[source.kind]}</Lozenge>
          {source.sharePercent != null && <Lozenge tone="brand">{source.sharePercent}%</Lozenge>}
        </span>
      }
      actions={
        <span className="flex">
          <IconButton label={t.common.edit} icon={<Pencil />} onClick={() => setIsEditing(true)} />
          <IconButton label={t.common.delete} icon={<Trash2 />} onClick={() => setIsDeleting(true)} />
        </span>
      }
    >
      <div className="px-4 pb-4 pt-2">
        <div className="text-[13px] text-subtle">{t.partners.balance}</div>
        <div className="text-[22px] font-semibold leading-7">{format.roundMoney(source.balance, "USD")}</div>
        <dl className="mt-2 flex flex-wrap gap-x-6 gap-y-1 text-[13px]">
          {figures.map((figure) => (
            <div key={figure.label} className="flex gap-1.5">
              <dt className="text-subtle">{figure.label}</dt>
              <dd className="num font-medium">{format.roundMoney(figure.value, "USD")}</dd>
            </div>
          ))}
        </dl>
        {source.note && <p className="mt-2 text-[13px] text-subtle">{source.note}</p>}
        <Button icon={<Plus />} className="mt-3 w-full sm:hidden" onClick={() => create({ kind: "funding", sourceId: source.id })}>
          {t.partners.newEntry}
        </Button>
        <div className="mt-3">
          <Entries source={source} />
        </div>
      </div>
      {isEditing && <EditSource source={source} onClose={() => setIsEditing(false)} />}
      {isDeleting && (
        <ConfirmDelete
          title={`${t.common.delete}: ${source.name}`}
          text={t.partners.deleteText(source.name, source.entries.length)}
          onClose={() => setIsDeleting(false)}
          onConfirm={() => void remove({ type: "FundingSource", id: source.id, title: source.name })}
        />
      )}
    </Panel>
  );
}

const FormId = "source-form";

function EditSource({ source, onClose }: { source: FundingSource; onClose: () => void }) {
  const t = useText();
  const update = useUpdateFundingSource();
  const [error, setError] = useState<unknown>(null);
  return (
    <Modal
      title={t.partners.editTitle}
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
      <FundingSourceForm id={FormId} source={source} error={error} onSubmit={(body) => update.mutateAsync({ id: source.id, body }).then(onClose, setError)} />
    </Modal>
  );
}

function Entries({ source }: { source: FundingSource }) {
  const t = useText();
  const update = useUpdateFundingEntry();
  const remove = useRemove();
  const changed = useChangedIds();
  const types = (Object.keys(t.entryType) as FundingEntryType[]).map((key) => ({ value: key, label: t.entryType[key] }));
  const save = (entry: FundingEntry, change: Partial<FundingEntryRequest>) =>
    update.mutate({ id: entry.id, body: { type: entry.type, amount: entry.amount, currency: entry.currency, date: entry.date, note: entry.note, ...change } });
  return (
    <table className="sheet table-fixed">
      <colgroup>
        <col className="w-[90px] sm:w-[120px]" />
        <col className="w-[112px] sm:w-[148px]" />
        <col className="sm:w-[100px]" />
        <col className="w-6 sm:w-10" />
        <col className="max-sm:hidden" />
        <col className="w-8 sm:w-9" />
      </colgroup>
      <thead>
        <tr>
          <th>{t.common.date}</th>
          <th>{t.deals.kind}</th>
          <th className="right">{t.common.amount}</th>
          <th />
          <th className="max-sm:hidden">{t.common.note}</th>
          <th />
        </tr>
      </thead>
      <tbody>
        <AddEntryRow sourceId={source.id} />
        {[...source.entries].reverse().map((entry) => (
          <tr key={entry.id} data-changed={changed.has(entry.id)} className="group" title={entry.importedFrom ? t.common.fromExcel(entry.importedFrom) : undefined}>
            <td>
              <DateCell optional label={t.common.date} placeholder={t.common.noDate} value={entry.date ?? null} onSave={(date) => save(entry, { date })} />
            </td>
            <td>
              <SelectCell label={t.deals.kind} value={entry.type} options={types} onSave={(type) => save(entry, { type })}>
                <Lozenge tone={entryTones[entry.type]}>{t.entryType[entry.type]}</Lozenge>
              </SelectCell>
            </td>
            <td className="right font-medium">
              <AmountCell label={t.common.amount} value={entry.amount} onSave={(amount) => save(entry, { amount: amount! })} />
            </td>
            <td className="!px-1">
              <SelectCell<Currency>
                label={t.common.currency}
                value={entry.currency}
                options={[
                  { value: "USD", label: "$" },
                  { value: "GEL", label: "₾" },
                ]}
                onSave={(currency) => save(entry, { currency })}
              />
            </td>
            <td className="max-sm:hidden">
              <TextCell label={t.common.note} value={entry.note ?? ""} onSave={(note) => save(entry, { note })} className="text-[13px] text-subtle" />
            </td>
            <td className="!px-0">
              <IconButton
                label={t.common.delete}
                icon={<Trash2 />}
                className="opacity-0 hover:!bg-bad-tint hover:!text-bad-ink focus:opacity-100 group-hover:opacity-100 pointer-coarse:opacity-100"
                onClick={() => void remove({ type: "FundingEntry", id: entry.id, title: `${source.name}, ${format.money(entry.amount, entry.currency)}` })}
              />
            </td>
          </tr>
        ))}
        {source.entries.length === 0 && (
          <tr>
            <td colSpan={6} className="text-faint">
              {t.partners.noEntries}
            </td>
          </tr>
        )}
      </tbody>
    </table>
  );
}

function AddEntryRow({ sourceId }: { sourceId: string }) {
  const t = useText();
  const add = useAddFundingEntry();
  const [date, setDate] = useState<string | null>(format.today());
  const [type, setType] = useState<FundingEntryType>("Contribution");
  const [amount, setAmount] = useState<number | null>(null);
  const [currency, setCurrency] = useState<Currency>("USD");
  const [note, setNote] = useState("");
  const [round, setRound] = useState(0);
  const [problem, setProblem] = useState<string | null>(null);

  const save = async () => {
    try {
      await add.mutateAsync({ sourceId, body: { type, amount: amount ?? 0, currency, date, note } });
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
      <tr className="max-sm:hidden [&>td]:border-b-0 [&>td]:bg-brand-tint! [&>td]:px-1 [&>td]:py-2">
        <td>
          <DateInput aria-label={t.common.date} value={date} onChange={setDate} onKeyDown={onKeyDown} />
        </td>
        <td>
          <Select aria-label={t.deals.kind} value={type} onChange={(event) => setType(event.target.value as FundingEntryType)}>
            {(Object.keys(t.entryType) as FundingEntryType[]).map((key) => (
              <option key={key} value={key}>
                {t.entryType[key]}
              </option>
            ))}
          </Select>
        </td>
        <td>
          <AmountInput
            key={round}
            aria-label={t.common.amount}
            placeholder={format.symbol(currency)}
            value={amount}
            onChange={(next) => {
              setAmount(next);
              setProblem(null);
            }}
            onKeyDown={onKeyDown}
          />
        </td>
        <td>
          <button
            type="button"
            aria-label={t.common.currency}
            title={t.common.currency}
            onClick={() => setCurrency(currency === "USD" ? "GEL" : "USD")}
            className="h-8 w-8 rounded bg-white font-medium text-subtle shadow-raised hover:text-ink"
          >
            {format.symbol(currency)}
          </button>
        </td>
        <td>
          <input autoComplete="off" aria-label={t.common.note} title={t.common.note} value={note} onChange={(event) => setNote(event.target.value)} onKeyDown={onKeyDown} className="field" />
        </td>
        <td>
          <button
            type="button"
            aria-label={t.partners.newEntry}
            title={t.partners.newEntry}
            onClick={() => void save()}
            className="flex h-8 w-7 items-center justify-center rounded-md bg-brand text-white hover:bg-brand-strong"
          >
            <Plus className="h-4 w-4" />
          </button>
        </td>
      </tr>
      {problem && (
        <tr>
          <td colSpan={6} role="alert" className="text-[13px] text-bad-ink">
            {problem}
          </td>
        </tr>
      )}
    </>
  );
}
