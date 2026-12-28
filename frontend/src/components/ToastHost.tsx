import { CircleAlert, CircleCheck, Info, X } from "lucide-react";
import { useText } from "../text";
import { dismissToast, type Toast, useToasts } from "./toasts";

const icons: Record<Toast["tone"], React.ReactNode> = {
  good: <CircleCheck className="text-good" />,
  bad: <CircleAlert className="text-bad" />,
  info: <Info className="text-brand" />,
};

export function ToastHost() {
  const t = useText();
  const toasts = useToasts();
  return (
    <div aria-live="polite" className="no-print pointer-events-none fixed bottom-4 left-4 right-4 z-70 flex flex-col-reverse gap-2 sm:right-auto sm:w-[400px] lg:left-64">
      {toasts.map((toast) => (
        <div key={toast.id} className="pointer-events-auto flex animate-flag items-start gap-3 rounded-md bg-surface p-3 pl-4 shadow-overlay">
          <span className="mt-0.5 flex shrink-0 [&>svg]:h-5 [&>svg]:w-5">{icons[toast.tone]}</span>
          <div className="min-w-0 flex-1 py-0.5">
            <div className="break-words font-medium">{toast.text}</div>
            {toast.action && (
              <button
                type="button"
                className="mt-1 font-medium text-brand hover:underline"
                onClick={() => {
                  toast.action!.run();
                  dismissToast(toast.id);
                }}
              >
                {toast.action.label}
              </button>
            )}
          </div>
          <button type="button" aria-label={t.common.close} className="rounded p-1 text-subtle hover:bg-neutral" onClick={() => dismissToast(toast.id)}>
            <X className="h-4 w-4" />
          </button>
        </div>
      ))}
    </div>
  );
}
