import { Link } from "react-router";
import { documentUrl, type Unit } from "../api/client";
import { useDocuments } from "../api/hooks";
import * as format from "../format";
import { useText } from "../text";

/** The documents linked to the unit, when it has any; the full list is on the documents page. */
export function UnitDocuments({ projectId, unit }: { projectId: string; unit: Unit }) {
  const t = useText();
  const documents = useDocuments(projectId, { unitId: unit.id }).data ?? [];
  if (documents.length === 0) {
    return null;
  }

  return (
    <section className="mt-5">
      <div className="mb-2 flex items-center justify-between gap-2">
        <h3 className="text-xs font-semibold text-subtle">{t.documents.ofUnit}</h3>
        <Link to={`/p/${projectId}/documents`} className="text-xs text-brand hover:underline">
          {t.documents.allDocuments}
        </Link>
      </div>
      <ul className="flex flex-col divide-y divide-line rounded border border-line">
        {documents.map((document) => (
          <li key={document.id} className="flex items-center gap-2 px-3 py-2">
            <a
              href={documentUrl(document)}
              target={document.opensInBrowser ? "_blank" : undefined}
              rel="noreferrer"
              download={document.opensInBrowser ? undefined : document.fileName}
              className="min-w-0 flex-1 truncate hover:text-brand-strong hover:underline"
            >
              {document.name}
            </a>
            <span className="num shrink-0 text-xs text-faint">{format.fileSize(document.size)}</span>
          </li>
        ))}
      </ul>
    </section>
  );
}
