import { type KeyboardEvent, type ReactNode, useDeferredValue, useEffect, useRef, useState } from "react";
import { createPortal } from "react-dom";
import { useNavigate } from "react-router";
import { ArrowRight, Building2, Plus, ReceiptText, Search } from "lucide-react";
import { useDeals, useExpenses, useUnits } from "../api/hooks";
import * as format from "../format";
import { mainSections, toolSections } from "../navigation";
import { useText } from "../text";
import { createKinds, useCreate } from "./CreateDialog";
import { unitLabel, useProjectId } from "./project";
import { StatusLozenge } from "./StatusLozenge";

type Result = { key: string; icon: ReactNode; title: ReactNode; note?: ReactNode; run: () => void };

const MaxUnits = 6;

/** Finds a page, something to add, a unit, a buyer or an expense, and opens it with Enter. */
export function SearchDialog({ onClose }: { onClose: () => void }) {
  const t = useText();
  const projectId = useProjectId();
  const navigate = useNavigate();
  const create = useCreate();
  const [text, setText] = useState("");
  const [active, setActive] = useState(0);
  const typed = useDeferredValue(text.trim());
  const units = useUnits(projectId).data?.units ?? [];
  const deals = useDeals(projectId).data?.deals ?? [];
  const expenses = useExpenses(projectId, { search: typed, pageSize: 5 }, typed.length >= 2);
  const list = useRef<HTMLDivElement>(null);

  const go = (path: string) => {
    onClose();
    void navigate(`/p/${projectId}/${path}`);
  };
  const contains = (value: string | null | undefined) => value?.toLowerCase().includes(typed.toLowerCase()) ?? false;

  const pages: Result[] = [...mainSections, ...toolSections]
    .filter((section) => contains(section.label(t)))
    .map((section) => ({ key: section.path, icon: <section.icon />, title: section.label(t), run: () => go(section.path) }));
  const additions: Result[] = createKinds
    .filter((kind) => contains(t.create[kind]) || contains(t.common.add))
    .map((kind) => ({
      key: `add-${kind}`,
      icon: <Plus />,
      title: t.create[kind],
      run: () => {
        onClose();
        create({ kind });
      },
    }));
  const phones = new Map(deals.map((deal) => [deal.id, deal.phone?.replace(/\D/g, "") ?? ""]));
  const digits = typed.replace(/\D/g, "");
  const found: Result[] =
    typed === ""
      ? []
      : units
          .filter(
            (unit) =>
              contains(unitLabel(t, unit)) ||
              contains(unit.buyerName) ||
              typed === String(unit.number) ||
              (digits.length >= 4 && (phones.get(unit.dealId ?? "") ?? "").includes(digits)),
          )
          .slice(0, MaxUnits)
          .map((unit) => ({
            key: unit.id,
            icon: <Building2 />,
            title: unit.buyerName ? `${unitLabel(t, unit)}, ${unit.buyerName}` : unitLabel(t, unit),
            note: <StatusLozenge status={unit.status} />,
            run: () => go(`units?unit=${unit.id}`),
          }));
  const spent: Result[] =
    typed.length < 2 || expenses.data === undefined
      ? []
      : [
          ...expenses.data.items.map((expense) => ({
            key: expense.id,
            icon: <ReceiptText />,
            title: expense.supplier ? `${expense.name}, ${expense.supplier}` : expense.name,
            note: (
              <span className="num text-faint">
                {format.date(expense.date)} <b className="ml-2 font-medium text-ink">{format.money(expense.amount, expense.currency)}</b>
              </span>
            ),
            run: () => go(`expenses?search=${encodeURIComponent(expense.name)}&from=${expense.date}&to=${expense.date}`),
          })),
          ...(expenses.data.total.count > expenses.data.items.length
            ? [
                {
                  key: "all-expenses",
                  icon: <ArrowRight />,
                  title: t.searchBox.allExpenses(typed),
                  note: <span className="num text-faint">{t.expenses.found(expenses.data.total.count)}</span>,
                  run: () => go(`expenses?search=${encodeURIComponent(typed)}`),
                },
              ]
            : []),
        ];
  const groups = [
    { title: t.searchBox.units, results: found },
    { title: t.searchBox.expenses, results: spent },
    { title: t.searchBox.pages, results: pages },
    { title: t.searchBox.create, results: additions },
  ].filter((group) => group.results.length > 0);
  const results = groups.flatMap((group) => group.results);
  const chosen = Math.min(active, results.length - 1);

  useEffect(() => {
    list.current?.querySelector('[aria-selected="true"]')?.scrollIntoView({ block: "nearest" });
  }, [chosen]);
  useEffect(() => {
    const before = document.activeElement as HTMLElement | null;
    return () => before?.focus?.({ preventScroll: true });
  }, []);

  const onKeyDown = (event: KeyboardEvent) => {
    if (event.key === "ArrowDown" || event.key === "ArrowUp") {
      event.preventDefault();
      const step = event.key === "ArrowDown" ? 1 : -1;
      setActive((chosen + step + results.length) % Math.max(1, results.length));
    } else if (event.key === "Enter") {
      event.preventDefault();
      results[chosen]?.run();
    } else if (event.key === "Escape") {
      event.preventDefault();
      onClose();
    }
  };

  let position = -1;
  return createPortal(
    <div
      className="fixed inset-0 z-50 flex animate-appear items-start justify-center bg-[rgb(9_30_66/0.49)] p-2 sm:pt-[10vh]"
      onMouseDown={(event) => event.target === event.currentTarget && onClose()}
    >
      <div role="dialog" aria-modal="true" aria-label={t.shell.search} data-dialog className="flex max-h-[80dvh] w-full max-w-2xl animate-dialog flex-col rounded-lg bg-surface shadow-overlay">
        <div className="flex items-center gap-3 border-b border-line px-4">
          <Search className="h-5 w-5 shrink-0 text-subtle" aria-hidden />
          <input
            autoFocus
            autoComplete="off"
            role="combobox"
            aria-expanded
            aria-controls="search-results"
            aria-activedescendant={chosen >= 0 ? `search-${chosen}` : undefined}
            aria-label={t.shell.search}
            placeholder={t.searchBox.placeholder}
            value={text}
            onChange={(event) => {
              setText(event.target.value);
              setActive(0);
            }}
            onKeyDown={onKeyDown}
            className="h-14 w-full bg-transparent text-base outline-none"
          />
        </div>
        <div ref={list} id="search-results" role="listbox" className="min-h-0 flex-1 overflow-y-auto py-2">
          {results.length === 0 && <div className="px-4 py-6 text-center text-subtle">{t.searchBox.nothing}</div>}
          {groups.map((group) => (
            <div key={group.title} role="group" aria-label={group.title}>
              <div className="px-4 pb-1 pt-2 text-xs font-semibold text-faint">{group.title}</div>
              {group.results.map((result) => {
                position += 1;
                const index = position;
                return (
                  <div
                    key={result.key}
                    id={`search-${index}`}
                    role="option"
                    aria-selected={index === chosen}
                    onClick={result.run}
                    onMouseMove={() => setActive(index)}
                    className={`flex cursor-pointer items-center gap-3 px-4 py-2 ${index === chosen ? "bg-neutral" : ""}`}
                  >
                    <span className="flex shrink-0 text-subtle [&>svg]:h-4 [&>svg]:w-4">{result.icon}</span>
                    <span className="min-w-0 flex-1 truncate">{result.title}</span>
                    {result.note && <span className="shrink-0 text-[13px]">{result.note}</span>}
                  </div>
                );
              })}
            </div>
          ))}
        </div>
        <div className="hidden border-t border-line px-4 py-2 text-xs text-faint sm:block">{t.searchBox.hint}</div>
      </div>
    </div>,
    document.body,
  );
}
