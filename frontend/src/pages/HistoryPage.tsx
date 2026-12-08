import { useState } from "react";
import { ArrowRight, Undo2 } from "lucide-react";
import type { ActivityAction, ActivityEntry, FieldChange, RecordType } from "../api/client";
import { useActivity, useRestore } from "../api/hooks";
import { recordTitle, useProjectId } from "../components/project";
import { showToast } from "../components/toasts";
import { Button, EmptyState, Loading, LoadError, Lozenge, PageHeader, Pager, Select, type Tone } from "../components/ui";
import * as format from "../format";
import { useText } from "../text";
import type { Dictionary } from "../text/ka";

const actionTones: Record<ActivityAction, Tone> = { Created: "good", Updated: "brand", Deleted: "bad", Restored: "warn", Imported: "barter" };

export function HistoryPage() {
  const t = useText();
  const projectId = useProjectId();
  const restore = useRestore();
  const [recordType, setRecordType] = useState<RecordType | "">("");
  const [action, setAction] = useState<ActivityAction | "">("");
  const [page, setPage] = useState(1);
  const history = useActivity(projectId, { recordType: recordType || undefined, action: action || undefined, page });
  const bringBack = (entry: ActivityEntry) =>
    void restore.mutateAsync({ recordType: entry.recordType, ids: [entry.recordId] }).then(() => showToast({ tone: "good", text: `${t.common.restored}: ${recordTitle(t, entry.title)}` }));

  return (
    <div className="flex flex-col gap-4">
      <PageHeader title={t.history.title} />
      <div className="flex flex-wrap items-center gap-2">
        <Select
          aria-label={t.history.what}
          className="w-60"
          value={recordType}
          onChange={(event) => {
            setRecordType(event.target.value as RecordType | "");
            setPage(1);
          }}
        >
          <option value="">{t.history.allTypes}</option>
          {(Object.keys(t.recordType) as RecordType[]).map((key) => (
            <option key={key} value={key}>
              {t.recordType[key]}
            </option>
          ))}
        </Select>
        <Select
          aria-label={t.history.action}
          className="w-44"
          value={action}
          onChange={(event) => {
            setAction(event.target.value as ActivityAction | "");
            setPage(1);
          }}
        >
          <option value="">{t.history.allActions}</option>
          {(Object.keys(t.action) as ActivityAction[]).map((key) => (
            <option key={key} value={key}>
              {t.action[key]}
            </option>
          ))}
        </Select>
        {history.data && <span className="ml-2 text-subtle">{t.history.count(history.data.count)}</span>}
      </div>
      {history.isPending ? (
        <Loading rows={10} />
      ) : history.data === undefined ? (
        <LoadError onRetry={() => void history.refetch()} />
      ) : history.data.entries.length === 0 ? (
        <EmptyState title={t.history.empty} text={t.history.emptyText} />
      ) : (
        <>
          <ul className="border-t border-line sm:hidden">
            {history.data.entries.map((entry) => (
              <li key={entry.id} className="border-b border-line py-2.5">
                <div className="flex items-center gap-2 text-[13px] text-faint">
                  <Lozenge tone={actionTones[entry.action]}>{t.action[entry.action]}</Lozenge>
                  <span className="truncate">
                    {entry.by}, {format.dateTime(entry.at)}
                  </span>
                </div>
                <div className="mb-1 mt-1.5 break-words font-medium">{recordTitle(t, entry.title)}</div>
                <Changes entry={entry} />
                {entry.canRestore && (
                  <Button small icon={<Undo2 />} disabled={restore.isPending} className="mt-1" onClick={() => bringBack(entry)}>
                    {t.history.restore}
                  </Button>
                )}
              </li>
            ))}
          </ul>
          <div className="hidden overflow-x-auto sm:block xl:overflow-visible">
            <table className="sheet min-w-[860px]">
              <thead className="z-10 xl:sticky xl:top-0">
                <tr>
                  <th className="w-36">{t.history.when}</th>
                  <th className="w-32">{t.history.who}</th>
                  <th className="w-28">{t.history.action}</th>
                  <th className="w-[30%]">{t.history.what}</th>
                  <th>{t.history.changes}</th>
                  <th className="w-32" />
                </tr>
              </thead>
              <tbody>
                {history.data.entries.map((entry) => (
                  <tr key={entry.id} className="[&>td]:py-2 [&>td]:align-top">
                    <td className="num whitespace-nowrap text-subtle">{format.dateTime(entry.at)}</td>
                    <td className="max-w-0 truncate">{entry.by}</td>
                    <td>
                      <Lozenge tone={actionTones[entry.action]}>{t.action[entry.action]}</Lozenge>
                    </td>
                    <td>
                      <div className="break-words">{recordTitle(t, entry.title)}</div>
                      <div className="text-xs text-faint">{t.recordType[entry.recordType]}</div>
                    </td>
                    <td>
                      <Changes entry={entry} />
                    </td>
                    <td className="right">
                      {entry.canRestore && (
                        <Button small icon={<Undo2 />} disabled={restore.isPending} onClick={() => bringBack(entry)}>
                          {t.history.restore}
                        </Button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager page={page} pageSize={history.data.pageSize} count={history.data.count} onChange={setPage} />
        </>
      )}
    </div>
  );
}

function Changes({ entry }: { entry: ActivityEntry }) {
  const t = useText();
  if (entry.action === "Imported") {
    return <span className="text-[13px] text-subtle">{entry.changes.map((change) => `${change.new} ${t.field[change.field]}`).join(", ")}</span>;
  }

  return (
    <ul className="flex flex-col gap-0.5 text-[13px]">
      {entry.changes.map((change) => (
        <li key={change.field} className="flex flex-wrap items-center gap-x-1.5">
          <span className="text-faint">{t.field[change.field] ?? change.field}:</span>
          <span className="text-subtle line-through decoration-field">{valueText(t, change, change.old)}</span>
          <ArrowRight className="h-3 w-3 shrink-0 text-faint" aria-hidden />
          <span className="font-medium">{valueText(t, change, change.new)}</span>
        </li>
      ))}
    </ul>
  );
}

const named: Record<string, (t: Dictionary) => Record<string, string>> = {
  Method: (t) => t.method,
  Status: (t) => ({ ...t.budgetStatus, ...t.unitStatus }),
  Kind: (t) => ({ ...t.dealKind, ...t.fundingKind, ...t.categoryKind }),
  Type: (t) => ({ ...t.unitType, ...t.entryType }),
  Currency: () => ({ GEL: "₾", USD: "$" }),
};

/** The history keeps plain values; here they get the form people read them in. */
function valueText(t: Dictionary, change: FieldChange, value: string | null | undefined): string {
  if (value == null || value === "") {
    return t.history.nothing;
  }

  if (value === "true" || value === "false") {
    return value === "true" ? t.common.yes : t.common.no;
  }

  if (/^\d{4}-\d{2}-\d{2}$/.test(value)) {
    return format.date(value);
  }

  if (change.field in named) {
    return named[change.field](t)[value] ?? value;
  }

  return /^-?\d+(\.\d+)?$/.test(value) && change.field !== "Phone" && change.field !== "TaxId" ? format.number(Number(value)) : value;
}
