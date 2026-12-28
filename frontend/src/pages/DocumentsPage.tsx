import { type DragEvent, useRef, useState } from "react";
import { useSearchParams } from "react-router";
import { Download, File, FileArchive, FileImage, FileSpreadsheet, FileText, FolderPlus, MoreHorizontal, Pencil, Search, Trash2, Upload } from "lucide-react";
import { documentUrl, type DocumentGroup, type ProjectDocument } from "../api/client";
import { useDocumentGroups, useDocuments, useUnits, useUploadDocument } from "../api/hooks";
import { DocumentDialog, GroupDialog } from "../components/DocumentDialogs";
import { unitLabel, useProjectId } from "../components/project";
import { useRemove } from "../components/remove";
import { showToast } from "../components/toasts";
import { Button, ConfirmDelete, Count, EmptyState, IconButton, Input, Loading, LoadError, MenuItem, PageHeader, Panel, Popover } from "../components/ui";
import * as format from "../format";
import { errorText, useText } from "../text";

export function DocumentsPage() {
  const t = useText();
  const projectId = useProjectId();
  const [params, setParams] = useSearchParams();
  const groups = useDocumentGroups(projectId);
  const search = params.get("q") ?? "";
  const list = groups.data ?? [];
  const selected = list.find((group) => group.id === params.get("group")) ?? list[0];
  const [isAdding, setIsAdding] = useState(false);
  const [renaming, setRenaming] = useState<DocumentGroup>();
  const [deleting, setDeleting] = useState<DocumentGroup>();
  const remove = useRemove();

  const choose = (group: DocumentGroup) =>
    setParams((current) => {
      current.set("group", group.id);
      current.delete("q");
      return current;
    });
  const setSearch = (value: string) =>
    setParams(
      (current) => {
        if (value) {
          current.set("q", value);
        } else {
          current.delete("q");
        }
        return current;
      },
      { replace: true },
    );
  const removeGroup = (group: DocumentGroup) => void remove({ type: "DocumentGroup", id: group.id, title: group.name });

  if (groups.isError) {
    return <LoadError onRetry={() => void groups.refetch()} />;
  }

  return (
    <div className="flex flex-col gap-4">
      <PageHeader
        title={t.documents.title}
        actions={
          list.length > 0 && (
            <label className="relative block w-64 max-sm:w-full">
              <span className="sr-only">{t.documents.search}</span>
              <Search className="pointer-events-none absolute left-2 top-2 h-4 w-4 text-subtle" aria-hidden />
              <Input type="search" className="!pl-8" placeholder={t.documents.search} value={search} onChange={(event) => setSearch(event.target.value)} />
            </label>
          )
        }
      />
      {groups.isPending ? (
        <Loading />
      ) : list.length === 0 ? (
        <Panel>
          <EmptyState
            title={t.documents.noGroups}
            text={t.documents.noGroupsText}
            actions={
              <Button variant="primary" icon={<FolderPlus />} onClick={() => setIsAdding(true)}>
                {t.documents.newGroup}
              </Button>
            }
          />
        </Panel>
      ) : (
        <div className="grid items-start gap-4 lg:grid-cols-[220px_minmax(0,1fr)]">
          <Panel title={t.documents.groups}>
            <ul className="flex flex-col gap-0.5 p-2 max-lg:flex-row max-lg:flex-wrap">
              {list.map((group) => {
                const isSelected = !search && group.id === selected?.id;
                return (
                  <li key={group.id} className="group/item flex min-w-0 items-center rounded-md hover:bg-neutral max-lg:flex-[0_1_auto]">
                    <button
                      type="button"
                      aria-current={isSelected ? "true" : undefined}
                      title={group.name}
                      onClick={() => choose(group)}
                      className={`flex min-w-0 flex-1 items-center gap-2 rounded-md px-2.5 py-1.5 text-left ${isSelected ? "bg-brand-tint font-medium text-brand-strong" : ""}`}
                    >
                      <span className="min-w-0 flex-1 truncate">{group.name}</span>
                      <Count selected={isSelected}>{group.documentCount}</Count>
                    </button>
                    <Popover
                      align="end"
                      className="w-56 py-1"
                      trigger={(props) => <IconButton {...props} label={group.name} icon={<MoreHorizontal />} className="!h-7 !w-7" />}
                    >
                      {(close) => (
                        <>
                          <MenuItem
                            icon={<Pencil />}
                            onClick={() => {
                              close();
                              setRenaming(group);
                            }}
                          >
                            {t.documents.renameGroup}
                          </MenuItem>
                          <MenuItem
                            danger
                            icon={<Trash2 />}
                            onClick={() => {
                              close();
                              if (group.documentCount > 0) {
                                setDeleting(group);
                              } else {
                                removeGroup(group);
                              }
                            }}
                          >
                            {t.documents.deleteGroup}
                          </MenuItem>
                        </>
                      )}
                    </Popover>
                  </li>
                );
              })}
            </ul>
            <div className="border-t border-line p-2">
              <Button variant="subtle" className="w-full !justify-start" icon={<FolderPlus />} onClick={() => setIsAdding(true)}>
                {t.documents.newGroup}
              </Button>
            </div>
          </Panel>
          {selected && <GroupDocuments key={search ? "search" : selected.id} group={selected} groups={list} search={search} />}
        </div>
      )}
      {isAdding && (
        <GroupDialog
          projectId={projectId}
          onClose={() => setIsAdding(false)}
          onSaved={(group) => {
            setIsAdding(false);
            choose(group);
          }}
        />
      )}
      {renaming && <GroupDialog projectId={projectId} group={renaming} onClose={() => setRenaming(undefined)} onSaved={() => setRenaming(undefined)} />}
      {deleting && (
        <ConfirmDelete
          title={t.documents.deleteGroup}
          text={t.documents.deleteGroupText(deleting.name, deleting.documentCount)}
          onClose={() => setDeleting(undefined)}
          onConfirm={() => {
            removeGroup(deleting);
            setDeleting(undefined);
          }}
        />
      )}
    </div>
  );
}

/** The documents of one group, or of all groups while searching, with uploading by button or by dropping files. */
function GroupDocuments({ group, groups, search }: { group: DocumentGroup; groups: DocumentGroup[]; search: string }) {
  const t = useText();
  const projectId = useProjectId();
  const documents = useDocuments(projectId, search ? { search } : { groupId: group.id });
  const units = new Map((useUnits(projectId).data?.units ?? []).map((unit) => [unit.id, unit]));
  const upload = useUploadDocument(projectId);
  const remove = useRemove();
  const picker = useRef<HTMLInputElement>(null);
  const [progress, setProgress] = useState<{ done: number; total: number }>();
  const [isOver, setIsOver] = useState(false);
  const [editing, setEditing] = useState<ProjectDocument>();
  const groupNames = new Map(groups.map((g) => [g.id, g.name]));

  const send = async (files: File[]) => {
    if (files.length === 0) {
      return;
    }

    let saved = 0;
    setProgress({ done: 0, total: files.length });
    for (const [index, file] of files.entries()) {
      try {
        await upload.mutateAsync({ file, groupId: group.id });
        saved++;
      } catch (error) {
        showToast({ tone: "bad", text: t.documents.uploadFailed(file.name, errorText(t, error)) });
      }
      setProgress({ done: index + 1, total: files.length });
    }

    setProgress(undefined);
    if (saved > 0) {
      showToast({ tone: "good", text: t.documents.uploaded(saved) });
    }
  };

  const onDrop = (event: DragEvent) => {
    event.preventDefault();
    setIsOver(false);
    void send([...event.dataTransfer.files]);
  };

  const items = documents.data ?? [];
  return (
    <div
      onDragOver={(event) => {
        if (!search && event.dataTransfer.types.includes("Files")) {
          event.preventDefault();
          setIsOver(true);
        }
      }}
      onDragLeave={(event) => {
        if (!event.currentTarget.contains(event.relatedTarget as Node | null)) {
          setIsOver(false);
        }
      }}
      onDrop={search ? undefined : onDrop}
      className={`relative min-w-0 rounded-lg ${isOver ? "outline-2 outline-offset-2 outline-dashed outline-brand" : ""}`}
    >
      <Panel
        title={search ? t.documents.search : group.name}
        note={search ? undefined : t.documents.count(group.documentCount)}
        actions={
          !search && (
            <>
              <input
                ref={picker}
                type="file"
                multiple
                className="sr-only"
                tabIndex={-1}
                aria-hidden
                onChange={(event) => {
                  const files = [...(event.target.files ?? [])];
                  event.target.value = "";
                  void send(files);
                }}
              />
              <Button variant="primary" icon={<Upload />} title={t.documents.kinds} disabled={progress !== undefined} onClick={() => picker.current?.click()}>
                {progress ? t.documents.uploading(progress.done, progress.total) : t.documents.upload}
              </Button>
            </>
          )
        }
      >
        <div className="px-4 pb-3 pt-2">
          {documents.isError ? (
            <LoadError onRetry={() => void documents.refetch()} />
          ) : documents.isPending ? (
            <Loading rows={4} />
          ) : items.length === 0 ? (
            <EmptyState title={search ? t.documents.notFound : t.documents.empty} text={search ? undefined : `${t.documents.emptyText} ${t.documents.kinds}.`} />
          ) : (
            <div className="overflow-x-auto">
              <table className="sheet">
                <thead>
                  <tr>
                    <th>{t.documents.name}</th>
                    {search && <th className="max-sm:hidden">{t.documents.group}</th>}
                    <th className="max-md:hidden">{t.documents.unit}</th>
                    <th className="right max-sm:hidden">{t.documents.size}</th>
                    <th>
                      <span className="sr-only">{t.common.edit}</span>
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {items.map((document) => {
                    const unit = document.unitId ? units.get(document.unitId) : undefined;
                    return (
                      <tr key={document.id}>
                        <td className="w-full max-w-0 py-1.5">
                          <a
                            href={documentUrl(document)}
                            target={document.opensInBrowser ? "_blank" : undefined}
                            rel="noreferrer"
                            download={document.opensInBrowser ? undefined : document.fileName}
                            title={document.fileName}
                            className="flex min-w-0 items-center gap-2 rounded hover:text-brand-strong hover:underline"
                          >
                            <KindIcon document={document} />
                            <span className="truncate">{document.name}</span>
                          </a>
                          <span className="block truncate pl-6 text-xs text-faint">
                            {format.date(document.uploadedAt)}, {document.uploadedBy}
                          </span>
                        </td>
                        {search && <td className="whitespace-nowrap text-subtle max-sm:hidden">{groupNames.get(document.groupId)}</td>}
                        <td className="whitespace-nowrap text-subtle max-md:hidden">{unit ? unitLabel(t, unit) : ""}</td>
                        <td className="num right whitespace-nowrap text-subtle max-sm:hidden">{format.fileSize(document.size)}</td>
                        <td className="whitespace-nowrap">
                          <span className="flex justify-end gap-0.5">
                            <a
                              href={documentUrl(document, true)}
                              download={document.fileName}
                              title={t.documents.download}
                              aria-label={`${t.documents.download}: ${document.name}`}
                              className="inline-flex h-8 w-8 items-center justify-center rounded-md text-subtle hover:bg-neutral"
                            >
                              <Download className="h-4 w-4" aria-hidden />
                            </a>
                            <IconButton label={`${t.common.edit}: ${document.name}`} icon={<Pencil />} onClick={() => setEditing(document)} />
                            <IconButton
                              label={`${t.common.delete}: ${document.name}`}
                              icon={<Trash2 />}
                              onClick={() => void remove({ type: "Document", id: document.id, title: document.name })}
                            />
                          </span>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </Panel>
      {isOver && (
        <div className="pointer-events-none absolute inset-0 flex items-center justify-center rounded-lg bg-brand-tint/80 text-base font-semibold text-brand-strong">
          {t.documents.dropHere}
        </div>
      )}
      {editing && <DocumentDialog projectId={projectId} document={editing} groups={groups} onClose={() => setEditing(undefined)} />}
    </div>
  );
}

function KindIcon({ document }: { document: ProjectDocument }) {
  const type = document.contentType;
  const Icon =
    type.includes("sheet") || type.includes("excel") || type === "text/csv"
      ? FileSpreadsheet
      : type.startsWith("image/")
        ? FileImage
        : type === "application/pdf" || type.startsWith("text/") || type.includes("word")
          ? FileText
          : type.includes("zip") || type.includes("rar") || type.includes("7z")
            ? FileArchive
            : File;
  return <Icon className="h-4 w-4 shrink-0 text-subtle" aria-hidden />;
}
