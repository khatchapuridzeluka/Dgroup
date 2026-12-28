import { useState } from "react";
import { Link, useNavigate } from "react-router";
import { useAddProject, useProjects } from "../api/hooks";
import { ImportFlow } from "../components/ImportFlow";
import { Logo } from "../components/Layout";
import { ProjectForm } from "../components/ProjectForm";
import { Button, buttonClass, Loading, Panel } from "../components/ui";
import { useText } from "../text";

const FormId = "new-project-form";

/** Starts a project from the workbook or from nothing; also the first page when there is no project at all. */
export function NewProjectPage() {
  const t = useText();
  const navigate = useNavigate();
  const list = useProjects();
  const add = useAddProject();
  const [error, setError] = useState<unknown>(null);
  if (list.isPending) {
    return (
      <div className="p-8">
        <Loading />
      </div>
    );
  }

  const projects = list.data ?? [];
  return (
    <main className="mx-auto flex max-w-4xl flex-col gap-5 px-4 py-8">
      <div className="flex items-center justify-between gap-4">
        <span className="flex items-center gap-2 text-[17px] font-semibold tracking-[-0.01em]">
          <Logo />SILVERMOON
        </span>
        {projects.length > 0 && (
          <Link to="/" className={buttonClass("subtle")}>
            {t.common.cancel}
          </Link>
        )}
      </div>
      <div>
        <h1 className="text-2xl font-semibold leading-8">{projects.length === 0 ? t.welcome.title : t.shell.newProject}</h1>
        <p className="mt-1 text-subtle">{t.welcome.text}</p>
      </div>
      <Panel title={t.excel.importTitle}>
        <div className="px-4 pb-4 pt-1">
          <ImportFlow />
        </div>
      </Panel>
      <Panel title={t.welcome.empty} note={t.welcome.emptyText}>
        <div className="px-4 pb-4 pt-3">
          <ProjectForm
            id={FormId}
            project={projects.length === 0 ? undefined : { company: projects[0].company, taxId: projects[0].taxId, usdRate: projects[0].usdRate }}
            error={error}
            onSubmit={(body) => add.mutateAsync(body).then((project) => navigate(`/p/${project.id}`), setError)}
          />
          <Button variant="primary" type="submit" form={FormId} disabled={add.isPending} className="mt-4">
            {t.welcome.create}
          </Button>
        </div>
      </Panel>
    </main>
  );
}
