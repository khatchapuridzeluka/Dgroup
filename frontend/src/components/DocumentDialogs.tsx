import { useState } from "react";
import type { DocumentGroup, ProjectDocument } from "../api/client";
import { useAddDocumentGroup, useRenameDocumentGroup, useUnits, useUpdateDocument } from "../api/hooks";
import { errorText, useText } from "../text";
import { unitLabel } from "./project";
import { Button, Field, FormProblem, Input, Modal, Select } from "./ui";

/** Makes a new group, or renames one when it is given. */
export function GroupDialog({
  projectId,
  group,
  onSaved,
  onClose,
}: {
  projectId: string;
  group?: DocumentGroup;
  onSaved: (group: DocumentGroup) => void;
  onClose: () => void;
}) {
  const t = useText();
  const add = useAddDocumentGroup(projectId);
  const rename = useRenameDocumentGroup();
  const [name, setName] = useState(group?.name ?? "");
  const [problem, setProblem] = useState<string>();
  const isPending = add.isPending || rename.isPending;

  const save = async () => {
    setProblem(undefined);
    try {
      const saved = group === undefined ? await add.mutateAsync(name) : await rename.mutateAsync({ id: group.id, name });
      onSaved(saved);
    } catch (error) {
      setProblem(errorText(t, error));
    }
  };

  return (
    <Modal
      title={group === undefined ? t.documents.newGroup : t.documents.renameGroup}
      onClose={onClose}
      footer={
        <>
          <Button variant="subtle" onClick={onClose}>
            {t.common.cancel}
          </Button>
          <Button variant="primary" type="submit" form="document-group" disabled={isPending}>
            {t.common.save}
          </Button>
        </>
      }
    >
      <form
        id="document-group"
        className="flex flex-col gap-3"
        onSubmit={(event) => {
          event.preventDefault();
          void save();
        }}
      >
        <Field label={t.documents.groupName} hint={t.documents.groupNameHint} required>
          {(props) => <Input {...props} data-autofocus value={name} maxLength={80} onChange={(event) => setName(event.target.value)} />}
        </Field>
        <FormProblem text={problem} />
      </form>
    </Modal>
  );
}

/** Changes a document's name, moves it to another group, or links it to a unit. */
export function DocumentDialog({
  projectId,
  document,
  groups,
  onClose,
}: {
  projectId: string;
  document: ProjectDocument;
  groups: DocumentGroup[];
  onClose: () => void;
}) {
  const t = useText();
  const update = useUpdateDocument();
  const units = useUnits(projectId).data?.units ?? [];
  const [name, setName] = useState(document.name);
  const [groupId, setGroupId] = useState(document.groupId);
  const [unitId, setUnitId] = useState(document.unitId ?? "");
  const [problem, setProblem] = useState<string>();

  const save = async () => {
    setProblem(undefined);
    try {
      await update.mutateAsync({ id: document.id, body: { name, groupId, unitId: unitId || undefined } });
      onClose();
    } catch (error) {
      setProblem(errorText(t, error));
    }
  };

  return (
    <Modal
      title={t.documents.edit}
      onClose={onClose}
      footer={
        <>
          <Button variant="subtle" onClick={onClose}>
            {t.common.cancel}
          </Button>
          <Button variant="primary" type="submit" form="document" disabled={update.isPending}>
            {t.common.save}
          </Button>
        </>
      }
    >
      <form
        id="document"
        className="flex flex-col gap-3"
        onSubmit={(event) => {
          event.preventDefault();
          void save();
        }}
      >
        <Field label={t.documents.name} hint={document.fileName} required>
          {(props) => <Input {...props} data-autofocus value={name} maxLength={200} onChange={(event) => setName(event.target.value)} />}
        </Field>
        <Field label={t.documents.group}>
          {(props) => (
            <Select {...props} value={groupId} onChange={(event) => setGroupId(event.target.value)}>
              {groups.map((group) => (
                <option key={group.id} value={group.id}>
                  {group.name}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label={t.documents.unit} hint={t.documents.unitHint}>
          {(props) => (
            <Select {...props} value={unitId} onChange={(event) => setUnitId(event.target.value)}>
              <option value="">{t.documents.noUnit}</option>
              {units.map((unit) => (
                <option key={unit.id} value={unit.id}>
                  {unitLabel(t, unit)}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <FormProblem text={problem} />
      </form>
    </Modal>
  );
}
