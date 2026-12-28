import { useState } from "react";
import { Trash2 } from "lucide-react";
import type { Deal, Unit } from "../api/client";
import { useUpdateUnit } from "../api/hooks";
import * as format from "../format";
import { useText } from "../text";
import { useCreate } from "./CreateDialog";
import { DealDetails } from "./DealDetails";
import { unitLabel, useProjectId } from "./project";
import { useRemove } from "./remove";
import { StatusLozenge } from "./StatusLozenge";
import { Button, Drawer, IconButton, Modal } from "./ui";
import { UnitForm } from "./UnitForm";
import { UnitDocuments } from "./UnitDocuments";
import { UnitPlan } from "./UnitPlan";

export function UnitDrawer({ unit, deal, onClose }: { unit: Unit; deal: Deal | undefined; onClose: () => void }) {
  const projectId = useProjectId();
  const t = useText();
  const create = useCreate();
  const remove = useRemove();
  const [isEditing, setIsEditing] = useState(false);
  const facts = [
    { label: t.units.floor, value: unit.floor },
    { label: t.units.areaShort, value: unit.area && t.units.areaValue(format.number(unit.area)) },
    { label: t.units.price, value: unit.price && format.money(unit.price, "USD") },
    { label: t.units.perM2, value: unit.pricePerM2 && format.roundMoney(unit.pricePerM2, "USD") },
  ];
  return (
    <Drawer
      title={
        <span className="flex items-center gap-2.5">
          {unitLabel(t, unit)}
          <StatusLozenge status={unit.status} />
        </span>
      }
      onClose={onClose}
    >
      <div className="flex items-start justify-between gap-3">
        <dl className="grid flex-1 grid-cols-2 gap-x-4 gap-y-3 sm:grid-cols-4">
          {facts.map((fact) => (
            <div key={fact.label}>
              <dt className="text-xs text-faint">{fact.label}</dt>
              <dd className="num mt-0.5 font-medium">{fact.value ?? "—"}</dd>
            </div>
          ))}
        </dl>
        <span className="flex shrink-0 gap-1">
          <Button small onClick={() => setIsEditing(true)}>
            {t.common.edit}
          </Button>
          {deal === undefined && (
            <IconButton
              label={t.common.delete}
              icon={<Trash2 />}
              className="!h-7 !w-7"
              onClick={() => void remove({ type: "Unit", id: unit.id, title: unitLabel(t, unit) }).then(onClose)}
            />
          )}
        </span>
      </div>
      {unit.note && <p className="mt-3 whitespace-pre-line rounded bg-sunken px-3 py-2 text-[13px] text-subtle">{unit.note}</p>}
      {unit.type !== "Parking" && <UnitPlan unit={unit} />}
      <UnitDocuments projectId={projectId} unit={unit} />
      <div className="my-5 border-t border-line" />
      {deal === undefined ? (
        <Button variant="primary" className="w-full" onClick={() => create({ kind: "deal", unitId: unit.id })}>
          {t.units.sell}
        </Button>
      ) : (
        <DealDetails deal={deal} onDeleted={() => undefined} />
      )}
      {isEditing && <EditUnit unit={unit} onClose={() => setIsEditing(false)} />}
    </Drawer>
  );
}

const FormId = "unit-form";

function EditUnit({ unit, onClose }: { unit: Unit; onClose: () => void }) {
  const t = useText();
  const update = useUpdateUnit();
  const [error, setError] = useState<unknown>(null);
  return (
    <Modal
      title={t.units.editTitle}
      onClose={onClose}
      footer={
        <>
          <Button variant="subtle" onClick={onClose}>
            {t.common.cancel}
          </Button>
          <Button variant="primary" type="submit" form={FormId} disabled={update.isPending}>
            {t.common.save}
          </Button>
        </>
      }
    >
      <UnitForm id={FormId} unit={unit} error={error} onSubmit={(body) => update.mutateAsync({ id: unit.id, body }).then(onClose, setError)} />
    </Modal>
  );
}
