import { useRef, useState } from "react";
import { ExternalLink, ImageUp, Trash2 } from "lucide-react";
import { planUrl, type Unit } from "../api/client";
import { useDeletePlan, useUploadPlan } from "../api/hooks";
import { errorText, useText } from "../text";
import { unitLabel } from "./project";
import { Button, ConfirmDelete, FormProblem, IconButton, Modal } from "./ui";

/** The unit's plan picture: the light copy here, the full one on a click, and uploading or deleting it. */
export function UnitPlan({ unit }: { unit: Unit }) {
  const t = useText();
  const upload = useUploadPlan();
  const remove = useDeletePlan();
  const picker = useRef<HTMLInputElement>(null);
  const [isOpen, setIsOpen] = useState(false);
  const [isDeleting, setIsDeleting] = useState(false);
  const [problem, setProblem] = useState<string | null>(null);
  const title = unitLabel(t, unit);

  const choose = (file: File | undefined) => {
    if (file === undefined) {
      return;
    }

    setProblem(null);
    upload.mutateAsync({ unitId: unit.id, file }).catch((error: unknown) => setProblem(errorText(t, error)));
  };

  return (
    <section className="mt-5">
      <div className="mb-2 flex items-center justify-between gap-2">
        <h3 className="text-xs font-semibold text-subtle">{t.units.plan}</h3>
        <span className="flex items-center gap-1">
          <Button small disabled={upload.isPending} onClick={() => picker.current?.click()}>
            <ImageUp className="h-3.5 w-3.5" aria-hidden />
            {upload.isPending ? t.units.planUploading : unit.planAt ? t.units.planReplace : t.units.planUpload}
          </Button>
          {unit.planAt && (
            <IconButton label={t.units.planDelete} icon={<Trash2 />} className="!h-7 !w-7" onClick={() => setIsDeleting(true)} />
          )}
        </span>
        <input
          ref={picker}
          type="file"
          accept="image/png,image/jpeg,image/webp"
          className="hidden"
          onChange={(event) => {
            choose(event.target.files?.[0]);
            event.target.value = "";
          }}
        />
      </div>
      {unit.planAt ? (
        <button
          type="button"
          className="block w-full cursor-zoom-in overflow-hidden rounded border border-line bg-surface hover:border-brand"
          title={t.units.planOpen}
          onClick={() => setIsOpen(true)}
        >
          <img src={planUrl(unit)} alt={`${t.units.plan}: ${title}`} className="mx-auto max-h-80 w-auto object-contain" />
        </button>
      ) : (
        <button
          type="button"
          className="flex h-28 w-full items-center justify-center rounded border border-dashed border-line text-sm text-faint hover:border-brand hover:text-brand"
          onClick={() => picker.current?.click()}
        >
          {t.units.planEmpty}
        </button>
      )}
      <FormProblem text={problem ?? undefined} />
      {isOpen && (
        <Modal
          wide
          title={`${t.units.plan}: ${title}`}
          onClose={() => setIsOpen(false)}
          footer={
            <a href={planUrl(unit, true)} target="_blank" rel="noreferrer" className="inline-flex items-center gap-1.5 text-sm text-brand hover:underline">
              <ExternalLink className="h-4 w-4" aria-hidden />
              {t.units.planOriginal}
            </a>
          }
        >
          <img src={planUrl(unit, true)} alt={`${t.units.plan}: ${title}`} className="mx-auto max-h-[70vh] w-auto object-contain" />
        </Modal>
      )}
      {isDeleting && (
        <ConfirmDelete
          title={t.units.planDelete}
          text={t.units.planDeleteText(title)}
          onClose={() => setIsDeleting(false)}
          onConfirm={() => {
            setIsDeleting(false);
            remove.mutateAsync(unit.id).catch((error: unknown) => setProblem(errorText(t, error)));
          }}
        />
      )}
    </section>
  );
}
