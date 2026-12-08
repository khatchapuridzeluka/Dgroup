import { type DragEvent, type FormEvent, useRef, useState } from "react";
import { useNavigate } from "react-router";
import { Check, ChevronRight, CircleAlert, CircleCheck, FileSpreadsheet } from "lucide-react";
import type { ImportCheck, ImportNote, ImportNoteKind, ImportPreview } from "../api/client";
import { useImport, usePreviewImport } from "../api/hooks";
import * as format from "../format";
import { errorText, useText } from "../text";
import { formError } from "./formError";
import { showToast } from "./toasts";
import { Button, Count, Field, Figure, FormProblem, Input, Strip } from "./ui";

/** Choose a workbook, see what it holds and whether the totals agree, then import it as a new project. */
export function ImportFlow() {
  const t = useText();
  const preview = usePreviewImport();
  const [file, setFile] = useState<File | null>(null);

  const read = (chosen: File | undefined) => {
    if (chosen !== undefined) {
      setFile(chosen);
      preview.mutate(chosen);
    }
  };

  if (preview.data !== undefined && file !== null) {
    return <Preview preview={preview.data} file={file} onOtherFile={() => preview.reset()} />;
  }

  return (
    <div>
      <p className="mb-3 max-w-3xl text-subtle">{t.excel.importText}</p>
      <DropZone isReading={preview.isPending} onFile={read} />
      {preview.error !== null && (
        <p role="alert" className="mt-3 rounded bg-bad-tint px-3 py-2 text-bad-ink">
          {errorText(t, preview.error)}
        </p>
      )}
    </div>
  );
}

function DropZone({ isReading, onFile }: { isReading: boolean; onFile: (file: File | undefined) => void }) {
  const t = useText();
  const input = useRef<HTMLInputElement>(null);
  const [isOver, setIsOver] = useState(false);
  const onDrop = (event: DragEvent) => {
    event.preventDefault();
    setIsOver(false);
    onFile(event.dataTransfer.files[0]);
  };
  return (
    <div
      onDragOver={(event) => {
        event.preventDefault();
        setIsOver(true);
      }}
      onDragLeave={() => setIsOver(false)}
      onDrop={onDrop}
      className={`flex flex-col items-center gap-3 rounded-lg border-2 border-dashed px-4 py-10 text-center transition-colors duration-100 ${isOver ? "border-brand bg-brand-tint" : "border-line bg-sunken"}`}
    >
      <FileSpreadsheet className="h-8 w-8 text-good" aria-hidden />
      <span className="text-subtle">{isReading ? t.excel.reading : t.excel.drop}</span>
      <Button variant="primary" disabled={isReading} onClick={() => input.current?.click()}>
        {t.excel.choose}
      </Button>
      <input
        ref={input}
        type="file"
        accept=".xlsx"
        aria-label={t.excel.choose}
        className="sr-only"
        tabIndex={-1}
        onChange={(event) => {
          onFile(event.target.files?.[0]);
          event.target.value = "";
        }}
      />
    </div>
  );
}

function Preview({ preview, file, onOtherFile }: { preview: ImportPreview; file: File; onOtherFile: () => void }) {
  const t = useText();
  const navigate = useNavigate();
  const save = useImport();
  const [name, setName] = useState(preview.name === "" ? file.name.replace(/\.xlsx$/i, "") : preview.name);
  const errors = formError(t, save.error);
  const { counts } = preview;
  const found = [
    { label: t.excel.expenses, count: counts.expenses, note: `${format.money(preview.expenses.gel, "GEL")}, ${format.money(preview.expenses.usd, "USD")}` },
    { label: t.excel.apartments, count: counts.apartments },
    { label: t.excel.commercial, count: counts.commercial },
    { label: t.excel.parking, count: counts.parking },
    { label: t.excel.deals, count: counts.deals, note: format.money(preview.sales, "USD") },
    { label: t.excel.payments, count: counts.payments, note: t.excel.paymentsNote(counts.paymentsWithDate) },
    { label: t.excel.funding, count: counts.fundingEntries },
    { label: t.excel.budget, count: counts.budgetItems },
    { label: t.excel.calculations, count: counts.calculations },
  ].filter((row) => row.count > 0);

  const submit = (event: FormEvent) => {
    event.preventDefault();
    void save.mutateAsync({ file, name, usdRate: preview.usdRate }).then(
      (project) => {
        showToast({ tone: "good", text: t.excel.imported(project.name) });
        void navigate(`/p/${project.id}`);
      },
      () => undefined,
    );
  };

  return (
    <div className="flex flex-col gap-6">
      <form onSubmit={submit} className="rounded-lg bg-sunken p-4">
        <div className="mb-3 flex items-center gap-2">
          <FileSpreadsheet className="h-5 w-5 shrink-0 text-good" aria-hidden />
          <b className="min-w-0 truncate font-semibold">{file.name}</b>
          <Button small variant="subtle" onClick={onOtherFile}>
            {t.excel.otherFile}
          </Button>
        </div>
        <div className="flex flex-wrap items-start gap-3">
          <Field label={t.excel.projectName} required error={errors.at("NameRequired", "TextTooLong")} className="w-full sm:w-72">
            {(field) => <Input {...field} value={name} onChange={(event) => setName(event.target.value)} />}
          </Field>
          <Button type="submit" variant="primary" disabled={save.isPending} className="mt-5">
            {save.isPending ? t.excel.importing : t.excel.import}
          </Button>
        </div>
        <p className="mt-2 text-[13px] text-faint">{t.excel.newProjectNote}</p>
        <FormProblem text={errors.rest()} />
      </form>

      <section>
        <h3 className="mb-2 text-base font-semibold">{t.excel.found}</h3>
        <Strip>
          {found.map((row) => (
            <Figure key={row.label} label={row.label} value={format.number(row.count)} note={row.note} />
          ))}
        </Strip>
      </section>

      <Checks checks={preview.checks} />
      <Notes notes={preview.notes} />
    </div>
  );
}

function Checks({ checks }: { checks: ImportCheck[] }) {
  const t = useText();
  const isFine = checks.every((check) => check.isExplained);
  if (checks.length === 0) {
    return null;
  }

  return (
    <section>
      <h3 className="text-base font-semibold">{t.excel.checks}</h3>
      <p className={`mb-1 mt-1 flex items-center gap-1.5 ${isFine ? "text-good-ink" : "text-bad-ink"}`}>
        {isFine ? <CircleCheck className="h-4 w-4" aria-hidden /> : <CircleAlert className="h-4 w-4" aria-hidden />}
        {isFine ? t.excel.checksOk : t.excel.checksBad}
      </p>
      <div className="overflow-x-auto">
        <table className="sheet min-w-[760px]">
          <thead>
            <tr>
              <th>{t.common.total}</th>
              <th className="w-36">{t.excel.cell}</th>
              <th className="right w-36">{t.excel.inExcel}</th>
              <th className="right w-36">{t.excel.here}</th>
              <th className="w-[36%]">{t.excel.why}</th>
            </tr>
          </thead>
          <tbody>
            {checks.map((check) => (
              <tr key={check.kind}>
                <td>{t.excel.checkKind[check.kind]}</td>
                <td className="text-[13px] text-faint">{check.cell}</td>
                <td className="right num">{format.money(check.workbook, check.currency)}</td>
                <td className="right num font-medium">{format.money(check.imported, check.currency)}</td>
                <td className="py-1.5 text-[13px]">
                  {check.differences.length === 0 && check.isExplained && (
                    <span className="flex items-center gap-1.5 text-good-ink">
                      <Check className="h-3.5 w-3.5" aria-hidden />
                      {t.excel.equal}
                    </span>
                  )}
                  {check.differences.map((difference) => (
                    <div key={difference.reason} className="text-subtle">
                      <span className="num font-medium text-ink">
                        {difference.amount > 0 ? "+" : ""}
                        {format.money(difference.amount, check.currency)}
                      </span>{" "}
                      {t.excel.checkReason[difference.reason]}
                    </div>
                  ))}
                  {!check.isExplained && <span className="text-bad-ink">{t.excel.unexplained}</span>}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  );
}

const ShownNotes = 8;

function Notes({ notes }: { notes: ImportNote[] }) {
  const t = useText();
  const kinds = (Object.keys(t.excel.noteKind) as ImportNoteKind[]).map((kind) => ({ kind, notes: notes.filter((note) => note.kind === kind) })).filter((group) => group.notes.length > 0);
  if (kinds.length === 0) {
    return null;
  }

  return (
    <section>
      <h3 className="mb-2 text-base font-semibold">{t.excel.notes}</h3>
      <div className="divide-y divide-line rounded-lg border border-line">
        {kinds.map((group) => (
          <NoteGroup key={group.kind} kind={group.kind} notes={group.notes} />
        ))}
      </div>
    </section>
  );
}

function NoteGroup({ kind, notes }: { kind: ImportNoteKind; notes: ImportNote[] }) {
  const t = useText();
  const [isFull, setIsFull] = useState(false);
  const text = t.excel.noteKind[kind];
  const rows = notes.reduce((sum, note) => sum + note.count, 0);
  return (
    <details className="group/note">
      <summary className="flex list-none items-start gap-2 px-3 py-2.5 hover:bg-sunken [&::-webkit-details-marker]:hidden">
        <ChevronRight className="mt-0.5 h-4 w-4 shrink-0 text-subtle transition-transform duration-100 group-open/note:rotate-90" aria-hidden />
        <span className="min-w-0 flex-1">
          <span className="flex items-center gap-2 font-medium">
            {text.title} <Count>{rows}</Count>
          </span>
          <span className="block text-[13px] text-subtle">{text.text}</span>
        </span>
      </summary>
      <ul className="px-9 pb-3 text-[13px]">
        {notes.slice(0, isFull ? notes.length : ShownNotes).map((note, index) => (
          <li key={index} className="flex flex-wrap items-baseline gap-x-2 border-t border-line py-1.5">
            {note.cell && <span className="w-36 shrink-0 text-faint">{note.cell}</span>}
            <span className="min-w-0 break-words">
              {note.before}
              {note.after && (
                <>
                  {note.before && <span className="text-faint"> → </span>}
                  <b className="font-medium">{note.after}</b>
                </>
              )}
            </span>
            <span className="num ml-auto shrink-0">
              {note.amount != null && note.currency != null && format.money(note.amount, note.currency)}
              {note.amount == null && note.count > 1 && t.common.rows(note.count)}
            </span>
          </li>
        ))}
        {!isFull && notes.length > ShownNotes && (
          <li className="border-t border-line pt-2">
            <button type="button" onClick={() => setIsFull(true)} className="text-brand hover:underline">
              {t.excel.showAll(notes.length)}
            </button>
          </li>
        )}
      </ul>
    </details>
  );
}
