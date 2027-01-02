import type { ExpenseDraft } from "../api/client";
import { type DraftAction, useDraftAction } from "../api/chat";
import * as format from "../format";
import { errorText, useText } from "../text";
import { useProjectId } from "./project";
import { Button, Lozenge, type Tone } from "./ui";

const tones: Record<ExpenseDraft["state"], Tone> = { Open: "warn", Saved: "good", Discarded: "neutral", Undone: "neutral", Expired: "neutral" };

/** An expense the assistant wrote down. It counts nowhere until somebody presses the button that agrees to it. */
export function DraftCard({ draft, isLocked }: { draft: ExpenseDraft; isLocked: boolean }) {
  const t = useText();
  const action = useDraftAction(useProjectId());
  const isBusy = isLocked || action.isPending;
  const act = (name: DraftAction) => action.mutate({ draft, action: name });
  const states: Record<ExpenseDraft["state"], string> = {
    Open: t.chat.draft.open,
    Saved: t.chat.draft.saved,
    Discarded: t.chat.draft.discarded,
    Undone: t.chat.draft.undone,
    Expired: t.chat.draft.expired,
  };
  const required: [string, string][] = [
    [t.common.name, draft.name],
    [t.common.amount, format.money(draft.amount, draft.currency)],
    [t.common.date, format.date(draft.date)],
    [t.expenses.kind, draft.isConstruction ? t.expenses.construction : t.expenses.other],
  ];
  const category = draft.category && (draft.isNewCategory ? t.chat.draft.newCategory(draft.category) : draft.category);
  const optional: [string, string | null | undefined][] = [
    [t.expenses.category, category],
    [t.expenses.supplier, draft.supplier],
    [t.expenses.paidBy, draft.paidBy],
    [t.common.method, draft.method && t.method[draft.method]],
    [t.common.note, draft.note],
  ];
  const empty = optional.filter(([, value]) => !value).map(([label]) => label);

  return (
    <section aria-label={t.chat.draft.title} className="mt-3 rounded-md border border-line">
      <header className="flex items-center justify-between gap-2 border-b border-line px-3 py-2">
        <h3 className="font-semibold">{t.chat.draft.title}</h3>
        <Lozenge tone={tones[draft.state]}>{states[draft.state]}</Lozenge>
      </header>
      <dl className="grid grid-cols-[auto_minmax(0,1fr)] gap-x-4 gap-y-1 px-3 py-2.5">
        {[...required, ...optional.filter(([, value]) => value)].map(([label, value]) => (
          <div key={label} className="contents">
            <dt className="text-subtle">{label}</dt>
            <dd className={`break-words ${label === t.common.amount ? "num font-semibold" : ""}`}>{value}</dd>
          </div>
        ))}
      </dl>
      {draft.state === "Open" && empty.length > 0 && <p className="px-3 pb-2.5 text-xs text-subtle">{t.chat.draft.empty(empty.join(", "))}</p>}
      {draft.state === "Expired" && <p className="px-3 pb-2.5 text-xs text-subtle">{t.chat.draft.expiredHint}</p>}
      {action.isError && <p className="px-3 pb-2.5 text-xs text-bad-ink">{errorText(t, action.error)}</p>}
      {draft.state === "Open" && (
        <footer className="flex gap-2 border-t border-line px-3 py-2.5">
          <Button variant="primary" disabled={isBusy} onClick={() => act("confirm")}>
            {t.chat.draft.confirm}
          </Button>
          <Button disabled={isBusy} onClick={() => act("discard")}>
            {t.chat.draft.discard}
          </Button>
        </footer>
      )}
      {draft.state === "Saved" && (
        <footer className="flex border-t border-line px-3 py-2.5">
          <Button disabled={isBusy} onClick={() => act("undo")}>
            {t.chat.draft.undo}
          </Button>
        </footer>
      )}
    </section>
  );
}
