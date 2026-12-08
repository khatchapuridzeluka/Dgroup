import { type FormEvent, useState } from "react";
import { Plus, Trash2 } from "lucide-react";
import type { Category, CategoryKind, CategoryRequest } from "../api/client";
import { useAddCategory, useCategories, useDeleteCategory, useUpdateCategory } from "../api/hooks";
import { useText } from "../text";
import { categoryColor, categoryColors } from "../theme";
import { SelectCell, TextCell } from "./cells";
import { useProjectId } from "./project";
import { Button, ConfirmDelete, Field, IconButton, Popover, Select } from "./ui";

export function CategorySettings() {
  const t = useText();
  const projectId = useProjectId();
  const categories = useCategories(projectId).data ?? [];
  const add = useAddCategory(projectId);
  const update = useUpdateCategory();
  const remove = useDeleteCategory();
  const [deleting, setDeleting] = useState<Category | null>(null);
  const [name, setName] = useState("");
  const kinds = (Object.keys(t.categoryKind) as CategoryKind[]).map((key) => ({ value: key, label: t.categoryKind[key] }));
  const save = (category: Category, change: Partial<CategoryRequest>) =>
    update.mutate({ id: category.id, body: { name: category.name, color: category.color, kind: category.kind, ...change } });
  const submit = (event: FormEvent) => {
    event.preventDefault();
    if (name.trim() !== "") {
      void add.mutateAsync({ name, color: "gray", kind: "Cost" }).then(
        () => setName(""),
        () => undefined,
      );
    }
  };
  return (
    <div className="px-4 pb-4">
      <div className="overflow-x-auto">
        <table className="sheet min-w-[520px] table-fixed">
          <colgroup>
            <col className="w-14" />
            <col />
            <col className="w-[180px]" />
            <col className="w-24" />
            <col className="w-11" />
          </colgroup>
          <thead>
            <tr>
              <th>{t.settings.color}</th>
              <th>{t.common.name}</th>
              <th>{t.expenses.kind}</th>
              <th className="right">{t.settings.expenseCount}</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {categories.map((category) => (
              <tr key={category.id} className="group">
                <td>
                  <ColorButton label={`${t.settings.color}: ${category.name}`} color={category.color} onChange={(color) => save(category, { color })} />
                </td>
                <td>
                  <TextCell required label={t.common.name} value={category.name} onSave={(next) => save(category, { name: next })} />
                </td>
                <td>
                  <SelectCell label={t.expenses.kind} value={category.kind} options={kinds} onSave={(kind) => save(category, { kind })}>
                    <span className="text-subtle">{t.categoryKind[category.kind]}</span>
                  </SelectCell>
                </td>
                <td className="right num text-subtle">{category.expenseCount}</td>
                <td className="!px-0">
                  <IconButton
                    label={t.settings.deleteCategory}
                    icon={<Trash2 />}
                    className="opacity-0 hover:!bg-bad-tint hover:!text-bad-ink focus:opacity-100 group-hover:opacity-100 pointer-coarse:opacity-100"
                    onClick={() => setDeleting(category)}
                  />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <form onSubmit={submit} className="mt-3 flex max-w-md gap-2">
        <input
          autoComplete="off"
          aria-label={t.settings.newCategory}
          placeholder={t.settings.newCategory}
          value={name}
          onChange={(event) => setName(event.target.value)}
          className="field"
        />
        <Button type="submit" icon={<Plus />} disabled={name.trim() === "" || add.isPending}>
          {t.common.add}
        </Button>
      </form>
      {deleting && (
        <DeleteCategory
          category={deleting}
          others={categories.filter((category) => category.id !== deleting.id)}
          onClose={() => setDeleting(null)}
          onConfirm={(moveTo) => {
            setDeleting(null);
            remove.mutate({ id: deleting.id, moveTo });
          }}
        />
      )}
    </div>
  );
}

function ColorButton({ label, color, onChange }: { label: string; color: string; onChange: (color: string) => void }) {
  return (
    <Popover
      className="p-2"
      trigger={(props) => (
        <button type="button" {...props} aria-label={label} title={label} className="flex h-7 w-7 items-center justify-center rounded hover:bg-neutral">
          <span className="h-4 w-4 rounded-[3px]" style={{ background: categoryColor(color) }} />
        </button>
      )}
    >
      {(close) => (
        <div className="grid grid-cols-5 gap-1">
          {Object.keys(categoryColors).map((option) => (
            <button
              key={option}
              type="button"
              aria-label={option}
              aria-pressed={option === color}
              onClick={() => {
                onChange(option);
                close();
              }}
              className={`flex h-8 w-8 items-center justify-center rounded hover:bg-neutral ${option === color ? "outline-2 outline-brand" : ""}`}
            >
              <span className="h-5 w-5 rounded-[3px]" style={{ background: categoryColor(option) }} />
            </button>
          ))}
        </div>
      )}
    </Popover>
  );
}

function DeleteCategory({ category, others, onClose, onConfirm }: { category: Category; others: Category[]; onClose: () => void; onConfirm: (moveTo?: string) => void }) {
  const t = useText();
  const [moveTo, setMoveTo] = useState(others[0]?.id ?? "");
  const hasExpenses = category.expenseCount > 0;
  return (
    <ConfirmDelete title={t.settings.deleteCategory} text={category.name} onClose={onClose} onConfirm={() => onConfirm(hasExpenses ? moveTo : undefined)}>
      {hasExpenses && (
        <Field label={t.settings.moveTo(category.expenseCount)} className="mt-4">
          {(field) => (
            <Select {...field} value={moveTo} onChange={(event) => setMoveTo(event.target.value)}>
              {others.map((option) => (
                <option key={option.id} value={option.id}>
                  {option.name}
                </option>
              ))}
            </Select>
          )}
        </Field>
      )}
    </ConfirmDelete>
  );
}
