import { useState } from "react";
import { useNavigate } from "react-router";
import { Trash2 } from "lucide-react";
import { useUpdateProject } from "../api/hooks";
import type { Project } from "../api/client";
import { CategorySettings } from "../components/CategorySettings";
import { useProject } from "../components/project";
import { ProjectForm } from "../components/ProjectForm";
import { useRemove } from "../components/remove";
import { showToast } from "../components/toasts";
import { Button, ConfirmDelete, Loading, PageHeader, Panel } from "../components/ui";
import { useText } from "../text";

export function SettingsPage() {
  const project = useProject();
  return project === undefined ? <Loading /> : <Settings key={project.id} project={project} />;
}

const FormId = "project-form";

function Settings({ project }: { project: Project }) {
  const t = useText();
  const navigate = useNavigate();
  const update = useUpdateProject();
  const remove = useRemove();
  const [error, setError] = useState<unknown>(null);
  const [isDeleting, setIsDeleting] = useState(false);
  return (
    <div className="flex max-w-4xl flex-col gap-5">
      <PageHeader title={t.settings.title} />
      <Panel title={t.settings.project}>
        <div className="px-4 pb-4 pt-2">
          <ProjectForm
            id={FormId}
            project={project}
            error={error}
            onSubmit={(body) =>
              update.mutateAsync({ id: project.id, body }).then(() => {
                setError(null);
                showToast({ tone: "good", text: t.settings.saved });
              }, setError)
            }
          />
          <div className="mt-4 flex items-center justify-between gap-3">
            <Button variant="primary" type="submit" form={FormId} disabled={update.isPending}>
              {t.common.save}
            </Button>
            <Button variant="subtle" icon={<Trash2 />} onClick={() => setIsDeleting(true)}>
              {t.settings.deleteProject}
            </Button>
          </div>
        </div>
      </Panel>
      <Panel title={t.settings.categories} note={t.settings.categoriesHint}>
        <CategorySettings />
      </Panel>
      {isDeleting && (
        <ConfirmDelete
          title={t.settings.deleteProject}
          text={t.settings.deleteProjectText(project.name)}
          onClose={() => setIsDeleting(false)}
          onConfirm={() => {
            setIsDeleting(false);
            void remove({ type: "Project", id: project.id, title: project.name }).then(() => navigate("/"));
          }}
        />
      )}
    </div>
  );
}
