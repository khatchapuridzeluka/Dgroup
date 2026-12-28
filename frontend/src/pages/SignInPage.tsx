import { LogIn } from "lucide-react";
import { useSearchParams } from "react-router";
import { signInUrl } from "../api/client";
import { Logo } from "../components/Layout";
import { buttonClass } from "../components/ui";
import { useText } from "../text";

export function SignInPage() {
  const t = useText();
  const [params] = useSearchParams();
  const returnUrl = params.get("returnUrl") ?? "/";
  const error = params.get("error");
  const message = error === "not-allowed" ? t.auth.notAllowed : error === "failed" ? t.auth.failed : null;

  return (
    <main className="flex h-dvh items-center justify-center bg-sunken px-4">
      <div className="w-full max-w-[380px] rounded-lg border border-line bg-surface px-6 py-6 shadow-sm">
        <div className="flex items-center gap-2.5 text-lg font-semibold text-ink">
          <Logo />
          BuildMore
        </div>
        <p className="mt-2 text-sm text-subtle">{t.auth.prompt}</p>
        {message && (
          <p role="alert" className="mt-4 rounded-md bg-bad-tint px-3 py-2 text-sm text-bad-ink">
            {message}
          </p>
        )}
        <a href={signInUrl(returnUrl)} className={buttonClass("primary", false, "mt-5 w-full")}>
          <LogIn className="h-4 w-4" aria-hidden />
          {t.auth.signIn}
        </a>
      </div>
    </main>
  );
}
