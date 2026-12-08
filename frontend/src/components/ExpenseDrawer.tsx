import { useState } from "react";
import { Trash2 } from "lucide-react";
import type { Expense } from "../api/client";
import { useUpdateExpense } from "../api/hooks";
import * as format from "../format";
import { useText } from "../text";
import { ExpenseForm } from "./ExpenseForm";
import { useProjectId } from "./project";
import { useRemove } from "./remove";
import { Button, Drawer } from "./ui";

const FormId = "expense-form";

export function ExpenseDrawer({ expense, onClose }: { expense: Expense; onClose: () => void }) {
  const t = useText();
  const update = useUpdateExpense(useProjectId());
  const remove = useRemove();
  const [error, setError] = useState<unknown>(null);
  return (
    <Drawer
      title={t.expenses.editTitle}
      onClose={onClose}
      footer={
        <>
          <Button variant="primary" type="submit" form={FormId} disabled={update.isPending}>
            {t.common.save}
          </Button>
          <Button variant="subtle" onClick={onClose}>
            {t.common.cancel}
          </Button>
          <Button
            variant="subtle"
            icon={<Trash2 />}
            className="ml-auto"
            onClick={() => {
              void remove({ type: "Expense", id: expense.id, title: `${expense.name}, ${format.money(expense.amount, expense.currency)}` });
              onClose();
            }}
          >
            {t.common.delete}
          </Button>
        </>
      }
    >
      <ExpenseForm id={FormId} expense={expense} error={error} onSubmit={(request) => update.mutateAsync({ id: expense.id, ...request }).then(onClose, setError)} />
      <div className="mt-6 flex flex-col gap-1 text-xs text-faint">
        {expense.source && <span>{t.common.fromExcel(expense.source)}</span>}
        <span>{t.common.changedBy(expense.updatedBy, format.dateTime(expense.updatedAt))}</span>
      </div>
    </Drawer>
  );
}
