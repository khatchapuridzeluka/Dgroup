import { useMemo } from "react";
import { useSearchParams } from "react-router";
import type { Currency, ExpenseQuery, ExpenseSort } from "../api/client";

const PageSize = 50;

const names = ["search", "category", "supplier", "from", "to", "currency", "kind", "noAmount"] as const;

type FilterName = (typeof names)[number];

type ExpenseFilters = Record<FilterName, string>;

/** The filters live in the address, so a filtered list can be linked to, reloaded and left with the back button. */
export function useExpenseFilters() {
  const [params, setParams] = useSearchParams();
  const filters = useMemo(() => Object.fromEntries(names.map((name) => [name, params.get(name) ?? ""])) as ExpenseFilters, [params]);
  const sort = (params.get("sort") as ExpenseSort | null) ?? "Date";
  const ascending = params.get("ascending") === "1";
  const view = params.get("view") === "charts" ? "charts" : "list";
  const page = Number(params.get("page") ?? 1);

  const query = useMemo<ExpenseQuery>(
    () => ({
      search: filters.search || undefined,
      categoryId: filters.category || undefined,
      supplier: filters.supplier || undefined,
      from: filters.from || undefined,
      to: filters.to || undefined,
      currency: (filters.currency || undefined) as Currency | undefined,
      isConstruction: filters.kind === "" ? undefined : filters.kind === "construction",
      withoutAmount: filters.noAmount === "1" || undefined,
    }),
    [filters],
  );

  const set = (changes: Partial<Record<FilterName | "view" | "sort" | "ascending" | "page", string>>) =>
    setParams(
      (current) => {
        const next = new URLSearchParams(current);
        if (changes.page === undefined) {
          next.delete("page");
        }

        for (const [name, value] of Object.entries(changes)) {
          if (value === "") {
            next.delete(name);
          } else {
            next.set(name, value);
          }
        }
        return next;
      },
      { replace: changes.search !== undefined },
    );

  return {
    filters,
    view: view as "list" | "charts",
    isFiltered: names.some((name) => filters[name] !== ""),
    query,
    listQuery: { ...query, sort, ascending, page, pageSize: PageSize } satisfies ExpenseQuery,
    set,
    clear: () => set(Object.fromEntries(names.map((name) => [name, ""]))),
    /** A first press sorts the largest or newest first, a second one turns it round. */
    sortBy: (next: ExpenseSort) =>
      set({ sort: next === "Date" ? "" : next, ascending: next === sort ? (ascending ? "" : "1") : next === "Name" ? "1" : "" }),
  };
}

export type ExpenseFilterState = ReturnType<typeof useExpenseFilters>;
