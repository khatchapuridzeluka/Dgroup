import { type KeyboardEvent, useRef, useState } from "react";
import { Link } from "react-router";
import { Plus, Trash2 } from "lucide-react";
import type { BudgetItem, BudgetItemRequest, BudgetStatus, Currency } from "../api/client";
import { useAddBudgetItem, useBudget, useUpdateBudgetItem } from "../api/hooks";
import { useChangedIds } from "../api/live";
import { AmountCell, SelectCell, TextCell } from "../components/cells";
import { AmountInput } from "../components/inputs";
import { useProjectId } from "../components/project";
import { useRemove } from "../components/remove";
import { EmptyState, Figure, IconButton, Loading, LoadError, Lozenge, Meter, PageHeader, Strip, type Tone } from "../components/ui";
import * as format from "../format";
import { errorText, useText } from "../text";

const statusTones: Record<BudgetStatus, Tone> = { Planned: "neutral", InProgress: "brand", Done: "good" };

export function BudgetPage() {
  const t = useText();
  const projectId = useProjectId();
  const budget = useBudget(projectId);
  const update = useUpdateBudgetItem();
  const remove = useRemove();
  const changed = useChangedIds();
  if (budget.isPending) {
    return <Loading rows={10} />;
  }

  if (budget.data === undefined) {
    return <LoadError onRetry={() => void budget.refetch()} />;
  }

  const { items, planned, spent, remaining } = budget.data;
  const statuses = (Object.keys(t.budgetStatus) as BudgetStatus[]).map((key) => ({ value: key, label: t.budgetStatus[key] }));
  const save = (item: BudgetItem, change: Partial<BudgetItemRequest>) =>
    update.mutate({
      id: item.id,
      body: { name: item.name, amount: item.amount, currency: item.currency, status: item.status, match: item.match, note: item.note, ...change },
    });
  return (
    <div className="flex flex-col gap-5">
      <PageHeader title={t.budget.title} note={t.budget.inDollars} />
      <Strip>
        <Figure label={t.budget.planned} value={format.roundMoney(planned, "USD")} />
        <Figure label={t.budget.spent} value={format.roundMoney(spent, "USD")} />
        <Figure label={t.budget.remaining} value={format.roundMoney(remaining, "USD")} />
      </Strip>
      <div className="overflow-x-auto xl:overflow-visible">
        <table className="sheet min-w-[960px] table-fixed">
          <colgroup>
            <col />
            <col className="w-[116px]" />
            <col className="w-11" />
            <col className="w-[170px]" />
            <col className="w-[110px]" />
            <col className="w-[124px]" />
            <col className="w-[18%]" />
            <col className="w-11" />
          </colgroup>
          <thead className="z-10 xl:sticky xl:top-0">
            <tr>
              <th>{t.common.name}</th>
              <th className="right">{t.budget.planned}</th>
              <th />
              <th>{t.budget.spent}</th>
              <th className="right">{t.budget.remaining}</th>
              <th>{t.budget.status}</th>
              <th title={t.budget.matchHint}>{t.budget.match}</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {items.map((item) => (
              <tr key={item.id} data-changed={changed.has(item.id)} className="group">
                <td>
                  <TextCell required label={t.common.name} value={item.name} onSave={(name) => save(item, { name })} />
                </td>
                <td className="right font-medium">
                  <AmountCell label={t.budget.planned} value={item.amount} onSave={(amount) => save(item, { amount: amount! })} />
                </td>
                <td className="!px-1">
                  <SelectCell<Currency>
                    label={t.common.currency}
                    value={item.currency}
                    options={[
                      { value: "USD", label: "$" },
                      { value: "GEL", label: "₾" },
                    ]}
                    onSave={(currency) => save(item, { currency })}
                  />
                </td>
                <td>{item.spent != null && <Spent item={item} projectId={projectId} />}</td>
                <td className="right num">{item.remaining === 0 ? "" : format.roundMoney(item.remaining, item.currency)}</td>
                <td>
                  <SelectCell label={t.budget.status} value={item.status} options={statuses} onSave={(status) => save(item, { status })}>
                    <Lozenge tone={statusTones[item.status]}>{t.budgetStatus[item.status]}</Lozenge>
                  </SelectCell>
                </td>
                <td>
                  <TextCell label={t.budget.match} value={item.match ?? ""} onSave={(match) => save(item, { match })} className="text-[13px] text-subtle" />
                </td>
                <td className="!px-0">
                  <IconButton
                    label={t.common.delete}
                    icon={<Trash2 />}
                    className="opacity-0 hover:!bg-bad-tint hover:!text-bad-ink focus:opacity-100 group-hover:opacity-100 pointer-coarse:opacity-100"
                    onClick={() => void remove({ type: "BudgetItem", id: item.id, title: item.name })}
                  />
                </td>
              </tr>
            ))}
            <AddRow projectId={projectId} />
          </tbody>
        </table>
      </div>
      {items.length === 0 && <EmptyState title={t.budget.emptyTitle} text={t.budget.emptyText} />}
      <p className="max-w-3xl text-[13px] text-faint">{t.budget.matchHint}</p>
    </div>
  );
}

function Spent({ item, projectId }: { item: BudgetItem; projectId: string }) {
  const t = useText();
  const spent = item.spent ?? 0;
  const word = item.match?.split(",")[0].trim() ?? "";
  return (
    <Link
      to={`/p/${projectId}/expenses?search=${encodeURIComponent(word)}`}
      title={t.budget.spentCount(item.spentCount ?? 0)}
      className="block rounded px-1 py-0.5 hover:bg-neutral"
    >
      <span className="flex items-baseline justify-between gap-2 text-[13px]">
        <span className="num font-medium">{format.roundMoney(spent, item.currency)}</span>
        {spent > item.amount ? (
          <span className="num text-bad-ink">{t.budget.overspent(format.roundMoney(spent - item.amount, item.currency))}</span>
        ) : (
          <span className="num text-faint">{Math.round((spent / item.amount) * 100)}%</span>
        )}
      </span>
      <Meter percent={(spent / item.amount) * 100} label={t.budget.spent} className="mt-1 !h-1" />
    </Link>
  );
}

function AddRow({ projectId }: { projectId: string }) {
  const t = useText();
  const add = useAddBudgetItem(projectId);
  const [name, setName] = useState("");
  const [amount, setAmount] = useState<number | null>(null);
  const [currency, setCurrency] = useState<Currency>("USD");
  const [match, setMatch] = useState("");
  const [round, setRound] = useState(0);
  const [problem, setProblem] = useState<string | null>(null);
  const nameField = useRef<HTMLInputElement>(null);

  const save = async () => {
    try {
      await add.mutateAsync({ name, amount: amount ?? 0, currency, status: "Planned", match });
      setName("");
      setAmount(null);
      setMatch("");
      setProblem(null);
      setRound((count) => count + 1);
      nameField.current?.focus();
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
          <input
            ref={nameField}
            autoComplete="off"
            aria-label={t.common.name}
            placeholder={t.budget.newItem}
            value={name}
            onChange={(event) => {
              setName(event.target.value);
              setProblem(null);
            }}
            onKeyDown={onKeyDown}
            className="field"
          />
        </td>
        <td>
          <AmountInput key={round} aria-label={t.budget.planned} placeholder={format.symbol(currency)} value={amount} onChange={setAmount} onKeyDown={onKeyDown} />
        </td>
        <td>
          <button
            type="button"
            aria-label={t.common.currency}
            title={t.common.currency}
            onClick={() => setCurrency(currency === "USD" ? "GEL" : "USD")}
            className="h-8 w-9 rounded bg-white font-medium text-subtle shadow-raised hover:text-ink"
          >
            {format.symbol(currency)}
          </button>
        </td>
        <td colSpan={3} />
        <td>
          <input
            autoComplete="off"
            aria-label={t.budget.match}
            placeholder={t.budget.matchPlaceholder}
            title={t.budget.matchHint}
            value={match}
            onChange={(event) => setMatch(event.target.value)}
            onKeyDown={onKeyDown}
            className="field"
          />
        </td>
        <td>
          <button
            type="button"
            aria-label={t.common.add}
            title={t.common.add}
            onClick={() => void save()}
            className="flex h-8 w-8 items-center justify-center rounded-md bg-brand text-white hover:bg-brand-strong"
          >
            <Plus className="h-4 w-4" />
          </button>
        </td>
      </tr>
      {problem && (
        <tr>
          <td colSpan={8} role="alert" className="text-[13px] text-bad-ink">
            {problem}
          </td>
        </tr>
      )}
    </>
  );
}
