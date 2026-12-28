import { type KeyboardEvent, type ReactNode, useEffect, useRef, useState } from "react";
import { ChevronDown } from "lucide-react";
import type { Currency } from "../api/client";
import * as format from "../format";
import { parseAmount, parseDate } from "../parse";
import { CategoryInput, DateInput, Suggest } from "./inputs";

type Direction = "up" | "down" | "left" | "right";

const arrows: Record<string, Direction> = { ArrowUp: "up", ArrowDown: "down", ArrowLeft: "left", ArrowRight: "right" };

const cellsOf = (row: Element | null | undefined) => [...(row?.querySelectorAll<HTMLElement>("[data-cell]") ?? [])];

/** Puts the focus on the neighbouring cell, as in Excel; at the edge of the table it stays where it is. */
function moveFocus(cell: HTMLElement, direction: Direction) {
  const row = cell.closest("tr");
  const column = cellsOf(row).indexOf(cell);
  const target =
    direction === "left" || direction === "right"
      ? (cellsOf(row)[column + (direction === "right" ? 1 : -1)] ??
        cellsOf(direction === "right" ? row?.nextElementSibling : row?.previousElementSibling).at(direction === "right" ? 0 : -1))
      : cellsOf(direction === "down" ? row?.nextElementSibling : row?.previousElementSibling)[column];
  (target ?? cell).querySelector<HTMLElement>("[tabindex], select, input")?.focus();
}

type Close = (move?: Direction) => void;

/**
 * A cell that is changed where it is. A click, Enter or simply typing starts; Enter saves and goes down, Tab saves and goes
 * on, Escape leaves the old value, and the arrow keys walk from cell to cell.
 */
function EditableCell({
  label,
  show,
  startOpen,
  className = "",
  children,
}: {
  label: string;
  show: ReactNode;
  startOpen?: boolean;
  className?: string;
  children: (typed: string | null, close: Close) => ReactNode;
}) {
  const [editing, setEditing] = useState<{ typed: string | null } | null>(startOpen ? { typed: null } : null);
  const cell = useRef<HTMLDivElement>(null);

  const close: Close = (move) => {
    const hadFocus = cell.current?.contains(document.activeElement) ?? false;
    setEditing(null);
    if (move !== undefined || hadFocus) {
      requestAnimationFrame(() => {
        if (cell.current !== null) {
          cell.current.querySelector<HTMLElement>("[tabindex]")?.focus();
          if (move !== undefined) {
            moveFocus(cell.current, move);
          }
        }
      });
    }
  };

  const onKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    if (event.ctrlKey || event.metaKey || event.altKey) {
      return;
    }

    if (event.key in arrows) {
      event.preventDefault();
      moveFocus(cell.current!, arrows[event.key]);
    } else if (event.key === "Enter" || event.key === "F2") {
      event.preventDefault();
      setEditing({ typed: null });
    } else if (event.key.length === 1 && event.key !== " ") {
      event.preventDefault();
      event.stopPropagation();
      setEditing({ typed: event.key });
    }
  };

  return (
    <div ref={cell} data-cell className="min-w-0">
      {editing === null ? (
        <div role="button" tabIndex={0} aria-label={label} className={`cell ${className}`} onClick={() => setEditing({ typed: null })} onKeyDown={onKeyDown}>
          {show}
        </div>
      ) : (
        children(editing.typed, close)
      )}
    </div>
  );
}

/** Saves once, whether by a key or by leaving the field. */
function useFinish(save: () => void, close: Close) {
  const isDone = useRef(false);
  const finish = (shouldSave: boolean, move?: Direction) => {
    if (!isDone.current) {
      isDone.current = true;
      if (shouldSave) {
        save();
      }
      close(move);
    }
  };
  return {
    onBlur: () => finish(true),
    onKeyDown: (event: KeyboardEvent<HTMLInputElement>) => {
      if (event.key === "Enter") {
        event.preventDefault();
        finish(true, "down");
      } else if (event.key === "Tab") {
        event.preventDefault();
        finish(true, event.shiftKey ? "left" : "right");
      } else if (event.key === "Escape") {
        event.preventDefault();
        event.stopPropagation();
        finish(false);
      }
    },
  };
}

const Empty = () => <span className="text-field opacity-0 group-hover:opacity-100">—</span>;

export function TextCell({
  value,
  label,
  onSave,
  required,
  startOpen,
  options = [],
  className = "",
  children,
}: {
  value: string;
  label: string;
  onSave: (value: string) => void;
  required?: boolean;
  startOpen?: boolean;
  options?: readonly string[];
  className?: string;
  children?: ReactNode;
}) {
  return (
    <EditableCell
      label={label}
      startOpen={startOpen}
      className={className}
      show={children ?? (value === "" ? <Empty /> : <span className="truncate">{value}</span>)}
    >
      {(typed, close) => (
        <TextEditor typed={typed} value={value} label={label} required={required} selected={startOpen} options={options} onSave={onSave} close={close} />
      )}
    </EditableCell>
  );
}

function TextEditor({
  typed,
  value,
  label,
  required,
  selected,
  options,
  onSave,
  close,
}: {
  typed: string | null;
  value: string;
  label: string;
  required?: boolean;
  selected?: boolean;
  options: readonly string[];
  onSave: (value: string) => void;
  close: Close;
}) {
  const [text, setText] = useState(typed ?? value);
  const latest = useRef(text);
  const keys = useFinish(() => {
    const next = latest.current.trim();
    if (next !== value && (next !== "" || !required)) {
      onSave(next);
    }
  }, close);
  const field = useRef<HTMLInputElement>(null);
  useEffect(() => {
    if (selected) {
      field.current?.select();
    }
  }, [selected]);
  return (
    <Suggest
      ref={field}
      bare
      autoFocus
      aria-label={label}
      value={text}
      onChange={(next) => {
        latest.current = next;
        setText(next);
      }}
      options={options}
      text={(option) => option}
      {...keys}
    />
  );
}

/** A category typed in the cell: the list shows them all and narrows with typing; a new name becomes a new category. */
export function CategoryCell({
  value,
  label,
  categories,
  onSave,
  children,
}: {
  value: string;
  label: string;
  categories: readonly { name: string; color: string }[];
  onSave: (name: string) => void;
  children: ReactNode;
}) {
  return (
    <EditableCell label={label} show={children}>
      {(typed, close) => <CategoryEditor typed={typed} value={value} label={label} categories={categories} onSave={onSave} close={close} />}
    </EditableCell>
  );
}

function CategoryEditor({
  typed,
  value,
  label,
  categories,
  onSave,
  close,
}: {
  typed: string | null;
  value: string;
  label: string;
  categories: readonly { name: string; color: string }[];
  onSave: (name: string) => void;
  close: Close;
}) {
  const [text, setText] = useState(typed ?? value);
  const latest = useRef(text);
  const keys = useFinish(() => {
    const next = latest.current.trim();
    if (next !== "" && next !== value) {
      onSave(next);
    }
  }, close);
  return (
    <CategoryInput
      bare
      autoFocus
      aria-label={label}
      maxLength={60}
      value={text}
      onChange={(next) => {
        latest.current = next;
        setText(next);
      }}
      categories={categories}
      {...keys}
    />
  );
}

export function AmountCell({
  value,
  currency,
  label,
  onSave,
  optional,
  warn,
}: {
  value: number | null;
  currency?: Currency;
  label: string;
  onSave: (value: number | null) => void;
  optional?: boolean;
  warn?: boolean;
}) {
  const shown = value === null ? <Empty /> : currency === undefined ? format.number(value) : format.money(value, currency);
  return (
    <EditableCell label={label} show={<span className={`num whitespace-nowrap ${warn ? "text-faint" : ""}`}>{shown}</span>}>
      {(typed, close) => <AmountEditor typed={typed} value={value} label={label} optional={optional} onSave={onSave} close={close} />}
    </EditableCell>
  );
}

function AmountEditor({
  typed,
  value,
  label,
  optional,
  onSave,
  close,
}: {
  typed: string | null;
  value: number | null;
  label: string;
  optional?: boolean;
  onSave: (value: number | null) => void;
  close: Close;
}) {
  const [text, setText] = useState(typed ?? (value === null ? "" : format.number(value)));
  const keys = useFinish(() => {
    const next = parseAmount(text);
    if (next !== value && (next !== null || (optional && text.trim() === ""))) {
      onSave(next);
    }
  }, close);
  return (
    <input
      autoFocus
      autoComplete="off"
      inputMode="decimal"
      aria-label={label}
      value={text}
      onFocus={(event) => typed === null && event.target.select()}
      onChange={(event) => setText(event.target.value)}
      className="cell-input num text-right"
      {...keys}
    />
  );
}

export function DateCell({
  value,
  label,
  onSave,
  optional,
  placeholder,
}: {
  value: string | null;
  label: string;
  onSave: (value: string | null) => void;
  optional?: boolean;
  placeholder?: string;
}) {
  const empty = placeholder === undefined ? <Empty /> : <span className="truncate text-faint">{placeholder}</span>;
  return (
    <EditableCell label={label} show={value === null ? empty : <span className="num whitespace-nowrap">{format.date(value)}</span>}>
      {(typed, close) => <DateEditor typed={typed} value={value} label={label} optional={optional} onSave={onSave} close={close} />}
    </EditableCell>
  );
}

function DateEditor({
  typed,
  value,
  label,
  optional,
  onSave,
  close,
}: {
  typed: string | null;
  value: string | null;
  label: string;
  optional?: boolean;
  onSave: (value: string | null) => void;
  close: Close;
}) {
  const [date, setDate] = useState(typed === null ? value : (parseDate(typed) ?? value));
  const keys = useFinish(() => {
    if (date !== value && (date !== null || optional)) {
      onSave(date);
    }
  }, close);
  return <DateInput bare autoFocus typedFirst={typed} aria-label={label} value={date} onChange={setDate} {...keys} />;
}

/** A choice from a list. The browser's own list opens, which also works well on a phone. */
export function SelectCell<T extends string>({
  value,
  label,
  options,
  onSave,
  children,
}: {
  value: T;
  label: string;
  options: readonly { value: T; label: string }[];
  onSave: (value: T) => void;
  children?: ReactNode;
}) {
  const cell = useRef<HTMLDivElement>(null);
  return (
    <div
      ref={cell}
      data-cell
      className="group/select relative min-w-0 rounded-[3px] has-[select:focus-visible]:outline-2 has-[select:focus-visible]:outline-offset-0 has-[select:focus-visible]:outline-focus"
    >
      <div className="cell gap-1">
        <span className="min-w-0 flex-1 truncate">{children ?? options.find((option) => option.value === value)?.label}</span>
        <ChevronDown className="h-3.5 w-3.5 shrink-0 text-subtle opacity-0 group-hover/select:opacity-100 max-sm:hidden" aria-hidden />
      </div>
      <select
        aria-label={label}
        value={value}
        onChange={(event) => onSave(event.target.value as T)}
        onKeyDown={(event) => {
          if (event.key in arrows && !event.altKey) {
            event.preventDefault();
            moveFocus(cell.current!, arrows[event.key]);
          }
        }}
        className="absolute inset-0 w-full cursor-pointer opacity-0"
      >
        {options.map((option) => (
          <option key={option.value} value={option.value}>
            {option.label}
          </option>
        ))}
      </select>
    </div>
  );
}
