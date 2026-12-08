import { useParams } from "react-router";
import { useCategories, useProjects } from "../api/hooks";
import type { Category, Unit, UnitType } from "../api/client";
import { type Dictionary, ka } from "../text/ka";

export const useProjectId = () => useParams().projectId!;

export function useProject() {
  const id = useProjectId();
  return useProjects().data?.find((project) => project.id === id);
}

export function useCategoryMap(): ReadonlyMap<string, Category> {
  const { data } = useCategories(useProjectId());
  return new Map(data?.map((category) => [category.id, category]));
}

/** "ბინა N4"; the number is what people call a unit by. */
export const unitLabel = (t: Dictionary, unit: Pick<Unit, "type" | "number">) => `${t.unitType[unit.type]} N${unit.number}`;

/** The server names a unit in Georgian in the titles of changes; here it gets the name of the chosen language. */
export function recordTitle(t: Dictionary, title: string): string {
  const type = (Object.keys(ka.unitType) as UnitType[]).find((key) => title.startsWith(`${ka.unitType[key]} N`));
  return type === undefined ? title : title.replace(ka.unitType[type], t.unitType[type]);
}
