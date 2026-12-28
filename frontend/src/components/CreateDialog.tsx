import { createContext, type ReactNode, use, useCallback, useState } from "react";
import { CircleCheck } from "lucide-react";
import type { Expense } from "../api/client";
import { useAddDeal, useAddExpense, useAddPayment, useAddUnit } from "../api/hooks";
import * as format from "../format";
import { useText } from "../text";
import type { Dictionary } from "../text/ka";
import { DealForm } from "./DealForm";
import { ExpenseForm } from "./ExpenseForm";
import { PaymentForm } from "./PaymentForm";
import { unitLabel, useProjectId } from "./project";
import { showToast } from "./toasts";
import { Button, Checkbox, Field, Modal, Select } from "./ui";
import { UnitForm } from "./UnitForm";

type CreateKind = "expense" | "payment" | "deal" | "unit";

export const createKinds: CreateKind[] = ["expense", "payment", "deal", "unit"];

type Opening = { kind: CreateKind; expense?: Partial<Expense>; unitId?: string; dealId?: string };

const CreateContext = createContext<(opening: Opening) => void>(() => undefined);

/** Opens the one window everything is added in, with what is already known filled in. */
export const useCreate = () => use(CreateContext);

export function CreateProvider({ children }: { children: ReactNode }) {
  const [opening, setOpening] = useState<Opening | null>(null);
  const open = useCallback((next: Opening) => setOpening(next), []);
  return (
    <CreateContext value={open}>
      {children}
      {opening && <CreateDialog opening={opening} onClose={() => setOpening(null)} />}
    </CreateContext>
  );
}

const FormId = "create-form";

type FormProps = { error: unknown; opening: Opening; onAdded: (title: string) => void; onError: (error: unknown) => void };

const forms: Record<CreateKind, (props: FormProps) => ReactNode> = {
  expense: AddExpense,
  payment: AddPayment,
  deal: AddDeal,
  unit: AddUnit,
};

function CreateDialog({ opening, onClose }: { opening: Opening; onClose: () => void }) {
  const t = useText();
  const [kind, setKind] = useState(opening.kind);
  const [another, setAnother] = useState(false);
  const [round, setRound] = useState(0);
  const [added, setAdded] = useState<string | null>(null);
  const [error, setError] = useState<unknown>(null);
  const Form = forms[kind];

  const onAdded = (title: string) => {
    setError(null);
    if (another) {
      setAdded(title);
      setRound(round + 1);
    } else {
      showToast({ tone: "good", text: t.create.added(title) });
      onClose();
    }
  };

  return (
    <Modal
      title={t.create.title}
      onClose={onClose}
      footer={
        <>
          <Checkbox label={t.create.another} checked={another} onChange={(event) => setAnother(event.target.checked)} className="mr-auto" />
          <Button variant="subtle" className="max-sm:hidden" onClick={onClose}>
            {t.common.cancel}
          </Button>
          <Button variant="primary" type="submit" form={FormId}>
            {t.common.add}
          </Button>
        </>
      }
    >
      <Field label={t.create.what} className="mb-4 border-b border-line pb-4">
        {(field) => (
          <Select
            {...field}
            value={kind}
            onChange={(event) => {
              setKind(event.target.value as CreateKind);
              setError(null);
              setAdded(null);
            }}
          >
            {createKinds.map((option) => (
              <option key={option} value={option}>
                {t.create[option]}
              </option>
            ))}
          </Select>
        )}
      </Field>
      {added && (
        <p role="status" className="mb-4 flex items-center gap-2 rounded bg-good-tint px-3 py-2 text-good-ink">
          <CircleCheck className="h-4 w-4 shrink-0" aria-hidden />
          {t.create.added(added)}
        </p>
      )}
      <Form key={`${kind}-${round}`} error={error} opening={opening} onAdded={onAdded} onError={setError} />
    </Modal>
  );
}

function AddExpense({ error, opening, onAdded, onError }: FormProps) {
  const add = useAddExpense(useProjectId());
  return (
    <ExpenseForm
      id={FormId}
      expense={opening.expense}
      error={error}
      onSubmit={(request) =>
        add.mutateAsync(request).then((expense) => onAdded(`${expense.name}, ${format.money(expense.amount, expense.currency)}`), onError)
      }
    />
  );
}

function AddPayment({ error, opening, onAdded, onError }: FormProps) {
  const add = useAddPayment();
  return (
    <PaymentForm
      id={FormId}
      dealId={opening.dealId}
      error={error}
      onSubmit={(dealId, body) =>
        add.mutateAsync({ dealId, body }).then((deal) => onAdded(`${deal.buyerName}, ${format.money(body.amount, "USD")}`), onError)
      }
    />
  );
}

const unitAndBuyer = (t: Dictionary, deal: { unitType: "Apartment" | "Commercial" | "Parking"; unitNumber: number; buyerName: string }) =>
  `${unitLabel(t, { type: deal.unitType, number: deal.unitNumber })}, ${deal.buyerName}`;

function AddDeal({ error, opening, onAdded, onError }: FormProps) {
  const t = useText();
  const add = useAddDeal();
  return (
    <DealForm
      id={FormId}
      unitId={opening.unitId}
      error={error}
      onSubmit={(unitId, body) => add.mutateAsync({ unitId, body }).then((deal) => onAdded(unitAndBuyer(t, deal)), onError)}
    />
  );
}

function AddUnit({ error, onAdded, onError }: FormProps) {
  const t = useText();
  const add = useAddUnit(useProjectId());
  return <UnitForm id={FormId} error={error} onSubmit={(body) => add.mutateAsync(body).then((unit) => onAdded(unitLabel(t, unit)), onError)} />;
}
