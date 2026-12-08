import { useState } from "react";
import type { PastedExpense } from "../api/client";
import { useAddExpenses, useReadPaste } from "../api/hooks";
import * as format from "../format";
import { useText } from "../text";
import { useCategoryMap, useProjectId } from "./project";
import { showToast } from "./toasts";
import { Button, Lozenge, Modal, Textarea } from "./ui";

/** Rows copied from the workbook become expenses: first they are shown as they were understood, then they are added. */
export function PasteDialog({ onClose }: { onClose: () => void }) {
  const t = useText();
  const projectId = useProjectId();
  const read = useReadPaste(projectId);
  const add = useAddExpenses(projectId);
  const [text, setText] = useState("");
  const [chosen, setChosen] = useState<ReadonlySet<PastedExpense>>(new Set());
  const rows = read.data?.rows;
  const withoutName = read.data?.rowsWithoutName ?? [];

  const readText = async (pasted: string) => {
    if (pasted.trim() !== "") {
      const result = await read.mutateAsync(pasted);
      setChosen(new Set(result.rows.filter((row) => !row.looksLikePayment && row.expense.amount !== 0)));
    }
  };

  const save = async () => {
    const { count } = await add.mutateAsync(rows!.filter((row) => chosen.has(row)).map((row) => row.expense));
    showToast({ tone: "good", text: t.paste.added(count) });
    onClose();
  };

  return (
    <Modal
      wide
      title={t.paste.title}
      onClose={onClose}
      footer={
        rows === undefined ? (
          <Button variant="primary" disabled={text.trim() === "" || read.isPending} onClick={() => void readText(text)}>
            {t.paste.read}
          </Button>
        ) : (
          <>
            <Button variant="subtle" className="mr-auto" onClick={() => read.reset()}>
              {t.paste.again}
            </Button>
            <Button variant="primary" disabled={chosen.size === 0 || add.isPending} onClick={() => void save()}>
              {t.paste.add(chosen.size)}
            </Button>
          </>
        )
      }
    >
      {rows === undefined ? (
        <>
          <p className="mb-3 text-subtle">{t.paste.how}</p>
          <Textarea
            data-autofocus
            rows={10}
            aria-label={t.paste.placeholder}
            placeholder={t.paste.placeholder}
            value={text}
            onChange={(event) => setText(event.target.value)}
            onPaste={(event) => {
              event.preventDefault();
              const pasted = event.clipboardData.getData("text/plain");
              setText(pasted);
              void readText(pasted);
            }}
            className="num whitespace-pre text-[13px]"
          />
        </>
      ) : rows.length === 0 ? (
        <p className="py-6 text-center text-subtle">{t.paste.nothing}</p>
      ) : (
        <>
          {withoutName.length > 0 && <p className="mb-3 rounded bg-warn-tint px-3 py-2 text-warn-ink">{t.paste.withoutName(withoutName.join(", "))}</p>}
          <PastedRows rows={rows} chosen={chosen} onChange={setChosen} />
        </>
      )}
    </Modal>
  );
}

function PastedRows({ rows, chosen, onChange }: { rows: PastedExpense[]; chosen: ReadonlySet<PastedExpense>; onChange: (chosen: ReadonlySet<PastedExpense>) => void }) {
  const t = useText();
  const categories = useCategoryMap();
  return (
    <>
      {rows.some((row) => row.looksLikePayment) && <p className="mb-3 rounded bg-warn-tint px-3 py-2 text-warn-ink">{t.paste.paymentsHint}</p>}
      <div className="overflow-x-auto">
        <table className="sheet min-w-[640px]">
          <thead>
            <tr>
              <th className="w-8" />
              <th>{t.common.date}</th>
              <th>{t.common.name}</th>
              <th>{t.expenses.supplier}</th>
              <th>{t.expenses.category}</th>
              <th className="right">{t.common.amount}</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((row, index) => (
              <tr key={index} className={chosen.has(row) ? "" : "text-faint"}>
                <td>
                  <input
                    type="checkbox"
                    aria-label={`${t.expenses.select}: ${row.expense.name}`}
                    checked={chosen.has(row)}
                    disabled={row.expense.amount === 0}
                    onChange={(event) => {
                      const next = new Set(chosen);
                      if (event.target.checked) {
                        next.add(row);
                      } else {
                        next.delete(row);
                      }
                      onChange(next);
                    }}
                    className="block h-4 w-4 accent-brand"
                  />
                </td>
                <td className="num whitespace-nowrap">{format.date(row.expense.date)}</td>
                <td>
                  {row.expense.name}{" "}
                  {row.looksLikePayment && <Lozenge tone="warn">{t.paste.isPayment}</Lozenge>}
                  {row.expense.amount === 0 && <Lozenge>{t.paste.noAmount}</Lozenge>}
                </td>
                <td>{row.expense.supplier}</td>
                <td>{categories.get(row.expense.categoryId ?? "")?.name}</td>
                <td className="right num whitespace-nowrap font-medium">{row.expense.amount === 0 ? "—" : format.money(row.expense.amount, row.expense.currency)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  );
}
