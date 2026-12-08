import { Navigate } from "react-router";
import { useProjects } from "../api/hooks";
import { Loading, LoadError } from "../components/ui";
import { recall } from "../storage";

/** Opens the project this browser had open last; without any project it starts with the first one. */
export function HomePage() {
  const projects = useProjects();
  if (projects.isPending) {
    return (
      <div className="p-8">
        <Loading />
      </div>
    );
  }

  if (projects.data === undefined) {
    return <LoadError onRetry={() => void projects.refetch()} />;
  }

  const last = projects.data.find((project) => project.id === recall("project")) ?? projects.data[0];
  return <Navigate replace to={last === undefined ? "/new" : `/p/${last.id}`} />;
}
