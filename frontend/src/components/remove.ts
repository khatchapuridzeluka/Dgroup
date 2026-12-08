import { type DeletableType, useDelete, useDeleteExpenses, useRestore } from "../api/hooks";
import { useText } from "../text";
import { showToast } from "./toasts";

/** Deletes a record at once and offers to bring it back, so nobody has to confirm every small deletion. */
export function useRemove() {
  const t = useText();
  const remove = useDelete();
  const restore = useRestore();
  return async (record: { type: DeletableType; id: string; title: string }) => {
    await remove.mutateAsync({ type: record.type, id: record.id });
    showToast({
      tone: "info",
      text: t.common.deleted(record.title),
      action: { label: t.common.undo, run: () => void restore.mutateAsync({ recordType: record.type, ids: [record.id] }) },
    });
  };
}

export function useRemoveExpenses(projectId: string) {
  const t = useText();
  const remove = useDeleteExpenses(projectId);
  const restore = useRestore();
  return async (ids: string[]) => {
    const { count } = await remove.mutateAsync(ids);
    showToast({
      tone: "info",
      text: t.common.deletedMany(count),
      action: { label: t.common.undo, run: () => void restore.mutateAsync({ recordType: "Expense", ids }) },
    });
  };
}
