import { type KeyboardEvent, useState } from "react";
import { Plus, Trash2, X } from "lucide-react";
import type { Calculation, CalculationLine, CalculationRequest, Currency } from "../api/client";
import { useAddCalculation, useCalculations, useUpdateCalculation } from "../api/hooks";
import { useChangedIds } from "../api/live";
import { AmountCell, TextCell } from "../components/cells";
import { AmountInput, CurrencyToggle } from "../components/inputs";
import { useProjectId } from "../components/project";
import { useRemove } from "../components/remove";
import { Button, EmptyState, IconButton, Loading, LoadError, PageHeader } from "../components/ui";
import * as format from "../format";
import { useText } from "../text";

export function CalculationsPage() {
  const t = useText();
  const projectId = useProjectId();
  const calculations = useCalculations(projectId);
  const add = useAddCalculation(projectId);
  const [newId, setNewId] = useState<string | null>(null);
  if (calculations.isPending) {
    return <Loading rows={8} />;
  }

  if (calculations.data === undefined) {
    return <LoadError onRetry={() => void calculations.refetch()} />;
  }

  return (
    <div className="flex flex-col gap-5">
      <PageHeader
        title={t.calculations.title}
        note={t.calculations.hint}
        actions={
          <Button
            icon={<Plus />}
            disabled={add.isPending}
            onClick={() => add.mutate({ name: t.calculations.newName, currency: "GEL", lines: [] }, { onSuccess: (calculation) => setNewId(calculation.id) })}
          >
            {t.calculations.add}
          </Button>
        }
      />
      {calculations.data.length === 0 && <EmptyState title={t.calculations.emptyTitle} text={t.calculations.emptyText} />}
      <div className="grid items-start gap-5 md:grid-cols-2 2xl:grid-cols-3">
        {[...calculations.data].reverse().map((calculation) => (
          <CalculationSheet key={`${calculation.id}${calculation.id === newId}`} calculation={calculation} isNew={calculation.id === newId} />
        ))}
      </div>
    </div>
  );
}

function CalculationSheet({ calculation, isNew }: { calculation: Calculation; isNew: boolean }) {
  const t = useText();
  const update = useUpdateCalculation();
  const remove = useRemove();
  const isChanged = useChangedIds().has(calculation.id);
  const save = (change: Partial<CalculationRequest>) =>
    update.mutate({
      id: calculation.id,
      body: { name: calculation.name, currency: calculation.currency, note: calculation.note, lines: calculation.lines, ...change },
    });
  const changeLine = (index: number, change: Partial<CalculationLine>) =>
    save({ lines: calculation.lines.map((line, position) => (position === index ? { ...line, ...change } : line)) });
  return (
    <section className={`rounded-lg border bg-white transition-colors duration-500 ${isChanged ? "border-warn" : "border-line"}`}>
      <div className="group flex items-center gap-2 px-4 pt-3">
        <div className="min-w-0 flex-1">
          <TextCell required startOpen={isNew} label={t.common.name} value={calculation.name} onSave={(name) => save({ name })} className="text-base font-semibold" />
        </div>
        <CurrencyToggle value={calculation.currency} onChange={(currency: Currency) => save({ currency })} />
        <IconButton label={t.common.delete} icon={<Trash2 />} onClick={() => void remove({ type: "Calculation", id: calculation.id, title: calculation.name })} />
      </div>
      <div className="px-4 pb-4 pt-1">
        <table className="sheet table-fixed">
          <colgroup>
            <col />
            <col className="w-28" />
            <col className="w-8" />
          </colgroup>
          <tbody>
            {calculation.lines.map((line, index) => (
              <tr key={index} className="group">
                <td>
                  <TextCell required label={t.calculations.line} value={line.name} onSave={(name) => changeLine(index, { name })} />
                </td>
                <td className="right">
                  <AmountCell label={t.common.amount} value={line.amount} onSave={(amount) => changeLine(index, { amount: amount! })} />
                </td>
                <td className="!px-0">
                  <IconButton
                    label={t.calculations.deleteLine}
                    icon={<X />}
                    className="!w-7 opacity-0 focus:opacity-100 group-hover:opacity-100 pointer-coarse:opacity-100"
                    onClick={() => save({ lines: calculation.lines.filter((_, position) => position !== index) })}
                  />
                </td>
              </tr>
            ))}
            <AddLine onAdd={(line) => save({ lines: [...calculation.lines, line] })} />
          </tbody>
          <tfoot>
            <tr>
              <td>{t.common.total}</td>
              <td className="right num text-base">{format.money(calculation.total, calculation.currency)}</td>
              <td />
            </tr>
          </tfoot>
        </table>
      </div>
    </section>
  );
}

function AddLine({ onAdd }: { onAdd: (line: CalculationLine) => void }) {
  const t = useText();
  const [name, setName] = useState("");
  const [amount, setAmount] = useState<number | null>(null);
  const [round, setRound] = useState(0);
  const add = () => {
    if (name.trim() !== "" && amount !== null) {
      onAdd({ name: name.trim(), amount });
      setName("");
      setAmount(null);
      setRound((count) => count + 1);
    }
  };
  const onKeyDown = (event: KeyboardEvent) => {
    if (event.key === "Enter") {
      event.preventDefault();
      add();
    }
  };
  return (
    <tr className="[&>td]:bg-brand-tint! [&>td]:px-1 [&>td]:py-1.5">
      <td>
        <input
          key={round}
          autoFocus={round > 0}
          autoComplete="off"
          aria-label={t.calculations.line}
          placeholder={t.calculations.addLine}
          value={name}
          onChange={(event) => setName(event.target.value)}
          onKeyDown={onKeyDown}
          className="field"
        />
      </td>
      <td>
        <AmountInput key={round} aria-label={t.common.amount} title={t.calculations.minusHint} placeholder={t.common.amount} value={amount} onChange={setAmount} onKeyDown={onKeyDown} />
      </td>
      <td>
        <button type="button" aria-label={t.calculations.addLine} title={t.calculations.addLine} onClick={add} className="flex h-8 w-6 items-center justify-center rounded bg-brand text-white hover:bg-brand-strong">
          <Plus className="h-4 w-4" />
        </button>
      </td>
    </tr>
  );
}
