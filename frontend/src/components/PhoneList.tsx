import type { ReactNode } from "react";

/** A table's rows on a phone, where columns do not fit. */
export function PhoneList({ children }: { children: ReactNode }) {
  return <ul className="border-t border-line sm:hidden">{children}</ul>;
}

/** What it is, a line under it and the figure on the right; a tap opens it. */
export function PhoneRow({
  mark,
  title,
  note,
  value,
  isChanged,
  onClick,
  children,
}: {
  mark?: ReactNode;
  title: ReactNode;
  note: ReactNode;
  value: ReactNode;
  isChanged?: boolean;
  onClick: () => void;
  children?: ReactNode;
}) {
  return (
    <li>
      <button type="button" onClick={onClick} className={`flex w-full items-start gap-3 border-b border-line py-2.5 text-left active:bg-neutral ${isChanged ? "bg-warn-tint" : ""}`}>
        {mark}
        <span className="min-w-0 flex-1">
          <span className="block truncate font-medium">{title}</span>
          <span className="block truncate text-[13px] text-faint">{note}</span>
          {children}
        </span>
        <span className="num shrink-0 text-right font-medium">{value}</span>
      </button>
    </li>
  );
}
