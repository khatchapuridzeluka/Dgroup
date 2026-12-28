import {
  type ButtonHTMLAttributes,
  Children,
  type ComponentProps,
  type CSSProperties,
  type InputHTMLAttributes,
  type ReactNode,
  type RefObject,
  type SelectHTMLAttributes,
  type TextareaHTMLAttributes,
  useEffect,
  useId,
  useLayoutEffect,
  useRef,
  useState,
} from "react";
import { createPortal } from "react-dom";
import { Link } from "react-router";
import { ChevronDown, ChevronLeft, ChevronRight, CircleAlert, X } from "lucide-react";
import { useText } from "../text";

type ButtonVariant = "primary" | "default" | "subtle" | "danger";

const buttonStyles: Record<ButtonVariant, string> = {
  primary: "bg-brand text-on-brand hover:bg-brand-strong active:opacity-90",
  default: "border border-line bg-surface text-ink hover:bg-neutral active:bg-neutral-strong",
  subtle: "bg-transparent text-subtle hover:bg-neutral active:bg-neutral-strong",
  danger: "bg-bad text-on-bad hover:bg-bad-ink",
};

export const buttonClass = (variant: ButtonVariant = "default", small = false, className = "") =>
  `inline-flex shrink-0 items-center justify-center gap-1.5 whitespace-nowrap rounded-md font-medium transition-colors duration-100
    disabled:cursor-not-allowed disabled:bg-neutral disabled:text-field ${small ? "h-7 px-2 text-[13px]" : "h-8 px-3"}
    ${buttonStyles[variant]} ${className}`;

export function Button({
  variant = "default",
  small,
  icon,
  className = "",
  children,
  type = "button",
  ...props
}: ComponentProps<"button"> & { variant?: ButtonVariant; small?: boolean; icon?: ReactNode }) {
  return (
    <button {...props} type={type} className={buttonClass(variant, small, className)}>
      {icon && <span className="flex shrink-0 items-center [&>svg]:h-4 [&>svg]:w-4">{icon}</span>}
      {children}
    </button>
  );
}

export function IconButton({
  label,
  icon,
  className = "",
  ...props
}: Omit<ButtonHTMLAttributes<HTMLButtonElement>, "children"> & { label: string; icon: ReactNode }) {
  return (
    <button
      type="button"
      title={label}
      aria-label={label}
      {...props}
      className={`inline-flex h-8 w-8 shrink-0 items-center justify-center rounded-md text-subtle transition-colors duration-100 hover:bg-neutral
        active:bg-neutral-strong disabled:cursor-not-allowed disabled:text-field disabled:hover:bg-transparent [&>svg]:h-4 [&>svg]:w-4 ${className}`}
    >
      {icon}
    </button>
  );
}

export type Tone = "neutral" | "brand" | "good" | "warn" | "bad" | "barter";

const lozengeStyles: Record<Tone, string> = {
  neutral: "bg-neutral text-subtle",
  brand: "bg-brand-tint text-brand-strong",
  good: "bg-good-tint text-good-ink",
  warn: "bg-warn-tint text-warn-ink",
  bad: "bg-bad-tint text-bad-ink",
  barter: "bg-barter-tint text-barter-ink",
};

export function Lozenge({ tone = "neutral", className = "", children }: { tone?: Tone; className?: string; children: ReactNode }) {
  return (
    <span className={`inline-flex h-5 items-center whitespace-nowrap rounded-[3px] px-1.5 text-xs font-medium leading-none ${lozengeStyles[tone]} ${className}`}>
      {children}
    </span>
  );
}

export function Field({
  label,
  hint,
  error,
  required,
  className = "",
  children,
}: {
  label: ReactNode;
  hint?: ReactNode;
  error?: string;
  required?: boolean;
  className?: string;
  children: (props: { id: string; "aria-invalid": boolean; "aria-describedby": string | undefined }) => ReactNode;
}) {
  const id = useId();
  const described = error !== undefined || hint !== undefined;
  return (
    <div className={`min-w-0 ${className}`}>
      <label htmlFor={id} className="mb-1 block text-xs font-semibold text-subtle">
        {label}
        {required && <span className="ml-0.5 text-bad">*</span>}
      </label>
      {children({ id, "aria-invalid": error !== undefined, "aria-describedby": described ? `${id}-text` : undefined })}
      {described && (
        <div id={`${id}-text`} className={`mt-1 flex items-start gap-1 text-xs ${error === undefined ? "text-faint" : "text-bad-ink"}`}>
          {error !== undefined && <CircleAlert className="mt-px h-3.5 w-3.5 shrink-0" aria-hidden />}
          <span>{error ?? hint}</span>
        </div>
      )}
    </div>
  );
}

/** What is wrong with a form when it belongs to none of its fields. */
export function FormProblem({ text }: { text: string | undefined }) {
  return text === undefined ? null : (
    <p role="alert" className="rounded bg-bad-tint px-3 py-2 text-bad-ink sm:col-span-2">
      {text}
    </p>
  );
}

export function Input({ className = "", ...props }: ComponentProps<"input">) {
  return <input autoComplete="off" {...props} className={`field ${className}`} />;
}

export function Textarea({ className = "", ...props }: TextareaHTMLAttributes<HTMLTextAreaElement>) {
  return <textarea {...props} className={`field !h-auto py-1.5 ${className}`} />;
}

export function Select({ className = "", children, ...props }: SelectHTMLAttributes<HTMLSelectElement>) {
  return (
    <span className={`relative block min-w-0 ${className}`}>
      <select {...props} className="field appearance-none truncate !pr-7">
        {children}
      </select>
      <ChevronDown className="pointer-events-none absolute right-2 top-2 h-4 w-4 text-subtle" aria-hidden />
    </span>
  );
}

export function Checkbox({ label, hideLabel, className = "", ...props }: InputHTMLAttributes<HTMLInputElement> & { label: ReactNode; hideLabel?: boolean }) {
  return (
    <label className={`inline-flex cursor-pointer items-center gap-2 ${className}`}>
      <input type="checkbox" {...props} className="h-4 w-4 shrink-0 cursor-pointer accent-brand" />
      <span className={hideLabel ? "sr-only" : ""}>{label}</span>
    </label>
  );
}

export function Segmented<T extends string>({
  options,
  value,
  onChange,
  label,
  className = "",
}: {
  options: { value: T; label: ReactNode; hint?: string }[];
  value: T;
  onChange: (value: T) => void;
  label: string;
  className?: string;
}) {
  return (
    <div role="radiogroup" aria-label={label} className={`inline-flex h-8 shrink-0 rounded-md border border-line bg-surface p-0.5 ${className}`}>
      {options.map((option) => (
        <button
          key={option.value}
          type="button"
          role="radio"
          aria-checked={option.value === value}
          title={option.hint}
          onClick={() => onChange(option.value)}
          className={`flex flex-1 items-center justify-center gap-1.5 whitespace-nowrap rounded px-2.5 text-[13px] font-medium transition-colors duration-100 ${
            option.value === value ? "bg-brand-tint text-brand-strong" : "text-subtle hover:bg-neutral"
          }`}
        >
          {option.label}
        </button>
      ))}
    </div>
  );
}

export function Tabs<T extends string>({
  tabs,
  value,
  onChange,
  label,
}: {
  tabs: { value: T; label: ReactNode; count?: number }[];
  value: T;
  onChange: (value: T) => void;
  label: string;
}) {
  return (
    <div role="tablist" aria-label={label} className="flex gap-4 overflow-x-auto border-b-2 border-line">
      {tabs.map((tab) => {
        const selected = tab.value === value;
        return (
          <button
            key={tab.value}
            type="button"
            role="tab"
            aria-selected={selected}
            onClick={() => onChange(tab.value)}
            className={`-mb-0.5 flex shrink-0 items-center gap-1.5 border-b-2 px-0.5 py-2 font-medium transition-colors duration-100 ${
              selected ? "border-brand text-brand" : "border-transparent text-subtle hover:border-field hover:text-ink"
            }`}
          >
            {tab.label}
            {tab.count !== undefined && <Count selected={selected}>{tab.count}</Count>}
          </button>
        );
      })}
    </div>
  );
}

export function Count({ children, selected }: { children: ReactNode; selected?: boolean }) {
  return (
    <span className={`num rounded-full px-1.5 text-xs leading-4 ${selected ? "bg-brand-tint text-brand-strong" : "bg-neutral-strong text-subtle"}`}>{children}</span>
  );
}

export function PageHeader({ title, note, actions }: { title: ReactNode; note?: ReactNode; actions?: ReactNode }) {
  return (
    <header className="flex flex-wrap items-center justify-between gap-x-6 gap-y-3">
      <div className="min-w-0">
        <h1 className="text-2xl font-semibold leading-7 tracking-[-0.01em]">{title}</h1>
        {note && <div className="mt-0.5 text-subtle">{note}</div>}
      </div>
      {actions && <div className="flex flex-wrap items-center gap-2">{actions}</div>}
    </header>
  );
}

/** A bordered area of the page with its own title. */
export function Panel({
  title,
  note,
  actions,
  className = "",
  children,
}: {
  title?: ReactNode;
  note?: ReactNode;
  actions?: ReactNode;
  className?: string;
  children: ReactNode;
}) {
  return (
    <section className={`min-w-0 rounded-lg border border-line bg-surface ${className}`}>
      {title && (
        <div className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2 px-4 pt-3">
          <div className="min-w-0 flex-1 basis-40">
            <h2 className="text-base font-semibold leading-6">{title}</h2>
            {note && <div className="text-pretty text-xs text-faint">{note}</div>}
          </div>
          {actions && <div className="flex flex-wrap items-center gap-2">{actions}</div>}
        </div>
      )}
      {children}
    </section>
  );
}

/** The figures a page starts with: one bordered row, split by hairlines. Without room for that they break into even rows. */
export function Strip({ children }: { children: ReactNode }) {
  const figures = Children.toArray(children).length;
  return (
    <div className="strip" style={{ "--figures": figures, "--half": Math.ceil(figures / 2) } as CSSProperties}>
      {children}
    </div>
  );
}

export function Figure({ label, value, note, to, children }: { label: ReactNode; value: ReactNode; note?: ReactNode; to?: string; children?: ReactNode }) {
  const content = (
    <>
      <div className="text-[13px] text-subtle">{label}</div>
      <div className="mt-1 text-[22px] font-semibold leading-7 tracking-[-0.01em]">{value}</div>
      {children}
      {note && <div className="mt-1 text-xs text-faint">{note}</div>}
    </>
  );
  return to === undefined ? (
    <div className="min-w-0 px-4 py-3">{content}</div>
  ) : (
    <Link to={to} className="min-w-0 px-4 py-3 outline-offset-[-2px] transition-colors duration-100 hover:bg-sunken">
      {content}
    </Link>
  );
}

/** A share of a whole. The track is a lighter step of the same blue. */
export function Meter({ percent, label, className = "" }: { percent: number; label: string; className?: string }) {
  const width = Math.min(100, Math.max(0, percent));
  return (
    <div
      role="meter"
      aria-label={label}
      aria-valuenow={width}
      aria-valuemin={0}
      aria-valuemax={100}
      className={`h-1.5 overflow-hidden rounded-full bg-brand-soft ${className}`}
    >
      <div className="h-full rounded-full bg-brand" style={{ width: `${width}%` }} />
    </div>
  );
}

export function EmptyState({ title, text, actions }: { title: string; text?: string; actions?: ReactNode }) {
  return (
    <div className="flex flex-col items-center gap-1 px-4 py-12 text-center">
      <div className="text-base font-semibold">{title}</div>
      {text && <p className="max-w-md text-subtle">{text}</p>}
      {actions && <div className="mt-3 flex flex-wrap justify-center gap-2">{actions}</div>}
    </div>
  );
}

export function Loading({ rows = 6 }: { rows?: number }) {
  const t = useText();
  return (
    <div role="status" aria-label={t.common.loading} className="flex flex-col gap-3 py-2">
      {Array.from({ length: rows }, (_, row) => (
        <div key={row} className="placeholder h-7" style={{ width: `${100 - ((row * 17) % 35)}%` }} />
      ))}
    </div>
  );
}

export function LoadError({ onRetry }: { onRetry: () => void }) {
  const t = useText();
  return <EmptyState title={t.common.failed} text={t.common.failedHint} actions={<Button onClick={onRetry}>{t.common.retry}</Button>} />;
}

export function Pager({ page, pageSize, count, onChange }: { page: number; pageSize: number; count: number; onChange: (page: number) => void }) {
  const t = useText();
  const pages = Math.max(1, Math.ceil(count / pageSize));
  if (pages === 1) {
    return null;
  }

  return (
    <nav className="flex items-center justify-center gap-1 py-3">
      <IconButton label={t.common.previousPage} icon={<ChevronLeft />} disabled={page <= 1} onClick={() => onChange(page - 1)} />
      <span className="num px-2 text-subtle">{t.common.pageOf(page, pages)}</span>
      <IconButton label={t.common.nextPage} icon={<ChevronRight />} disabled={page >= pages} onClick={() => onChange(page + 1)} />
    </nav>
  );
}

const focusable = 'a[href], button:not(:disabled), input:not(:disabled), select:not(:disabled), textarea:not(:disabled), [tabindex]:not([tabindex="-1"])';

/** Closes on Escape, keeps the Tab key inside, starts on the field marked for it and gives the focus back at the end. */
function useDialog(container: RefObject<HTMLElement | null>, onClose: () => void) {
  const close = useRef(onClose);
  useEffect(() => {
    close.current = onClose;
  });

  useEffect(() => {
    const before = document.activeElement as HTMLElement | null;
    const dialog = container.current!;
    if (!dialog.contains(document.activeElement)) {
      (dialog.querySelector<HTMLElement>('[data-autofocus="true"]') ?? dialog).focus();
    }

    const onKeyDown = (event: KeyboardEvent) => {
      if (event.defaultPrevented || [...document.querySelectorAll("[data-dialog]")].at(-1) !== dialog) {
        return;
      }

      if (event.key === "Escape") {
        event.preventDefault();
        close.current();
      } else if (event.key === "Tab") {
        const items = [...dialog.querySelectorAll<HTMLElement>(focusable)].filter((item) => item.offsetParent !== null);
        const edge = event.shiftKey ? items[0] : items[items.length - 1];
        const isInside = document.activeElement !== dialog && dialog.contains(document.activeElement);
        if (!isInside || document.activeElement === edge) {
          event.preventDefault();
          (event.shiftKey ? items[items.length - 1] : items[0])?.focus();
        }
      }
    };
    document.addEventListener("keydown", onKeyDown);
    document.body.style.overflow = "hidden";
    return () => {
      document.removeEventListener("keydown", onKeyDown);
      if (document.querySelectorAll("[data-dialog]").length <= 1) {
        document.body.style.overflow = "";
      }
      before?.focus?.({ preventScroll: true });
    };
  }, [container]);
}

export function Modal({
  title,
  onClose,
  footer,
  wide,
  children,
}: {
  title: ReactNode;
  onClose: () => void;
  footer?: ReactNode;
  wide?: boolean;
  children: ReactNode;
}) {
  const t = useText();
  const container = useRef<HTMLDivElement>(null);
  const titleId = useId();
  useDialog(container, onClose);
  return createPortal(
    <div className="fixed inset-0 z-50 flex animate-appear items-end justify-center bg-[rgb(9_30_66/0.49)] sm:items-start sm:p-4 sm:pt-[8vh]">
      <div
        ref={container}
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        data-dialog
        tabIndex={-1}
        className={`flex max-h-[94dvh] w-full animate-dialog flex-col rounded-t-xl bg-surface shadow-overlay outline-none sm:max-h-[84vh] sm:rounded-lg ${wide ? "sm:max-w-4xl" : "sm:max-w-xl"}`}
      >
        <div className="flex items-center justify-between gap-4 py-3 pl-6 pr-4">
          <h2 id={titleId} className="text-xl font-semibold leading-6">
            {title}
          </h2>
          <IconButton label={t.common.close} icon={<X />} onClick={onClose} />
        </div>
        <div data-body className="min-h-0 flex-1 overflow-y-auto px-6 pb-4 pt-1">
          {children}
        </div>
        {footer && <div className="flex flex-wrap items-center justify-end gap-2 border-t border-line px-6 py-3">{footer}</div>}
      </div>
    </div>,
    document.body,
  );
}

/** Details beside the page, which stays visible and in place. */
export function Drawer({ title, onClose, footer, children }: { title: ReactNode; onClose: () => void; footer?: ReactNode; children: ReactNode }) {
  const t = useText();
  const container = useRef<HTMLDivElement>(null);
  const titleId = useId();
  useDialog(container, onClose);
  return createPortal(
    <div className="fixed inset-0 z-40 flex animate-appear justify-end bg-[rgb(9_30_66/0.3)]" onMouseDown={(event) => event.target === event.currentTarget && onClose()}>
      <div
        ref={container}
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        data-dialog
        tabIndex={-1}
        className="flex h-full w-full max-w-[520px] animate-panel flex-col bg-surface shadow-overlay outline-none"
      >
        <div className="flex items-center justify-between gap-4 border-b border-line py-3 pl-6 pr-4">
          <h2 id={titleId} className="min-w-0 text-lg font-semibold leading-6">
            {title}
          </h2>
          <IconButton label={t.common.close} icon={<X />} onClick={onClose} />
        </div>
        <div data-body className="min-h-0 flex-1 overflow-y-auto px-6 py-4">
          {children}
        </div>
        {footer && <div className="flex flex-wrap items-center gap-2 border-t border-line px-6 py-3">{footer}</div>}
      </div>
    </div>,
    document.body,
  );
}

/** Asks before something with consequences is deleted, and says what they are. */
export function ConfirmDelete({ title, text, onConfirm, onClose, children }: {
  title: string;
  text: string;
  onConfirm: () => void;
  onClose: () => void;
  children?: ReactNode;
}) {
  const t = useText();
  return (
    <Modal
      title={title}
      onClose={onClose}
      footer={
        <>
          <Button variant="subtle" onClick={onClose}>
            {t.common.cancel}
          </Button>
          <Button variant="danger" data-autofocus onClick={onConfirm}>
            {t.common.delete}
          </Button>
        </>
      }
    >
      <p className="text-subtle">{text}</p>
      {children}
    </Modal>
  );
}

const Gap = 4;
const EdgeGap = 8;

/** Shows something under (or, without room there, above) the element it belongs to, over everything else on the page. */
export function Anchored({
  anchor,
  align = "start",
  matchWidth,
  className = "",
  children,
  ...props
}: ComponentProps<"div"> & { anchor: RefObject<HTMLElement | null>; align?: "start" | "end"; matchWidth?: boolean }) {
  const box = useRef<HTMLDivElement>(null);
  const [style, setStyle] = useState<CSSProperties>({ visibility: "hidden" });

  useLayoutEffect(() => {
    const place = () => {
      if (anchor.current === null || box.current === null) {
        return;
      }

      const target = anchor.current.getBoundingClientRect();
      const height = box.current.scrollHeight;
      const width = Math.max(box.current.offsetWidth, matchWidth ? target.width : 0);
      const below = window.innerHeight - target.bottom - Gap - EdgeGap;
      const above = target.top - Gap - EdgeGap;
      const goesUp = height > below && above > below;
      const left = align === "end" ? target.right - width : target.left;
      setStyle({
        left: Math.max(EdgeGap, Math.min(left, window.innerWidth - width - EdgeGap)),
        top: goesUp ? Math.max(EdgeGap, target.top - Gap - Math.min(height, above)) : target.bottom + Gap,
        maxHeight: goesUp ? above : below,
        minWidth: matchWidth ? target.width : undefined,
      });
    };
    place();
    const observer = new ResizeObserver(place);
    observer.observe(box.current!);
    window.addEventListener("scroll", place, true);
    window.addEventListener("resize", place);
    return () => {
      observer.disconnect();
      window.removeEventListener("scroll", place, true);
      window.removeEventListener("resize", place);
    };
  }, [anchor, align, matchWidth]);

  return createPortal(
    <div {...props} ref={box} style={style} className={`fixed z-60 max-w-[calc(100vw-16px)] overflow-auto rounded-md bg-surface shadow-overlay ${className}`}>
      {children}
    </div>,
    document.body,
  );
}

/** A button that opens a small area under it; a click elsewhere or Escape closes it. */
export function Popover({
  trigger,
  align,
  className = "",
  defaultOpen = false,
  children,
}: {
  trigger: (props: { onClick: () => void; "aria-expanded": boolean; "aria-haspopup": true }) => ReactNode;
  align?: "start" | "end";
  className?: string;
  defaultOpen?: boolean;
  children: (close: () => void) => ReactNode;
}) {
  const [open, setOpen] = useState(defaultOpen);
  const anchor = useRef<HTMLSpanElement>(null);
  const box = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (!open) {
      return;
    }

    const onPointerDown = (event: PointerEvent) => {
      const target = event.target as Node;
      if (!anchor.current?.contains(target) && !box.current?.contains(target)) {
        setOpen(false);
      }
    };
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") {
        event.preventDefault();
        event.stopPropagation();
        setOpen(false);
        anchor.current?.querySelector<HTMLElement>("button")?.focus();
      }
    };
    document.addEventListener("pointerdown", onPointerDown);
    document.addEventListener("keydown", onKeyDown, true);
    return () => {
      document.removeEventListener("pointerdown", onPointerDown);
      document.removeEventListener("keydown", onKeyDown, true);
    };
  }, [open]);

  return (
    <span ref={anchor} className="inline-flex min-w-0">
      {trigger({ onClick: () => setOpen((value) => !value), "aria-expanded": open, "aria-haspopup": true })}
      {open && (
        <Anchored anchor={anchor} align={align} className={className}>
          <div ref={box}>{children(() => setOpen(false))}</div>
        </Anchored>
      )}
    </span>
  );
}

export function MenuItem({ icon, selected, danger, className = "", children, ...props }: ButtonHTMLAttributes<HTMLButtonElement> & { icon?: ReactNode; selected?: boolean; danger?: boolean }) {
  return (
    <button
      type="button"
      {...props}
      className={`flex w-full items-center gap-2.5 px-4 py-2 text-left outline-offset-[-2px] hover:bg-neutral ${
        selected ? "bg-brand-tint text-brand-strong" : danger ? "text-bad-ink" : ""
      } ${className}`}
    >
      {icon && <span className="flex shrink-0 items-center text-subtle [&>svg]:h-4 [&>svg]:w-4">{icon}</span>}
      <span className="min-w-0 flex-1 truncate">{children}</span>
    </button>
  );
}
