import type { ReactNode } from "react";
import { Navigate, useLocation } from "react-router";
import { ApiError } from "../api/client";
import { useCurrentUser } from "../api/hooks";
import { useText } from "../text";

export function RequireSignIn({ children }: { children: ReactNode }) {
  const t = useText();
  const user = useCurrentUser();
  const location = useLocation();

  if (user.error instanceof ApiError && user.error.status === 401) {
    const returnUrl = `${location.pathname}${location.search}`;
    return <Navigate to={`/sign-in?returnUrl=${encodeURIComponent(returnUrl)}`} replace />;
  }

  if (user.isPending) {
    return <div className="flex h-dvh items-center justify-center text-sm text-subtle">{t.auth.checking}</div>;
  }

  return <>{children}</>;
}
