import { Download } from "lucide-react";
import { exportUrl } from "../api/client";
import { ImportFlow } from "../components/ImportFlow";
import { useProjectId } from "../components/project";
import { buttonClass, PageHeader, Panel } from "../components/ui";
import { useText } from "../text";

export function ExcelPage() {
  const t = useText();
  return (
    <div className="flex max-w-6xl flex-col gap-5">
      <PageHeader title={t.excel.title} />
      <Panel title={t.excel.exportTitle}>
        <div className="flex flex-wrap items-center justify-between gap-4 px-4 pb-4 pt-1">
          <p className="max-w-2xl text-subtle">{t.excel.exportText}</p>
          <a href={exportUrl(useProjectId())} className={buttonClass()}>
            <Download className="h-4 w-4" aria-hidden />
            {t.excel.exportAll}
          </a>
        </div>
      </Panel>
      <Panel title={t.excel.importTitle}>
        <div className="px-4 pb-4 pt-1">
          <ImportFlow />
        </div>
      </Panel>
    </div>
  );
}
