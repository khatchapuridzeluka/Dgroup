import { type ComponentProps, type KeyboardEvent, type ReactNode, type Ref, useEffect, useId, useImperativeHandle, useRef, useState } from "react";
import { CalendarDays, ChevronLeft, ChevronRight } from "lucide-react";
import type { Currency } from "../api/client";
import * as format from "../format";
import { addDays, parseAmount, parseDate } from "../parse";
import { useText } from "../text";
import { categoryColor } from "../theme";
import { Anchored, IconButton, Segmented } from "./ui";

type FieldProps = Omit<ComponentProps<"input">, "value" | "onChange" | "ref" | "defaultValue">;

const RateDigits = 4;

/** An amount as people type it, sums like 12*35 included, or an exchange rate. What was typed stays until the field is left. */
export function AmountInput({
  value,
  onChange,
  isRate,
  className = "",
  onBlur,
  ref,
  ...props
}: FieldProps & { value: number | null; onChange: (value: number | null) => void; isRate?: boolean; ref?: Ref<HTMLInputElement> }) {
  const [typed, setTyped] = useState<string | null>(null);
  const parse = (text: string) => parseAmount(text, isRate ? RateDigits : undefined);
  const show = isRate ? format.rate : format.number;
  return (
    <input
      autoComplete="off"
      inputMode="decimal"
      {...props}
      ref={ref}
      value={typed ?? (value === null ? "" : show(value))}
      onChange={(event) => {
        setTyped(event.target.value);
        onChange(parse(event.target.value));
      }}
      onBlur={(event) => {
        setTyped((text) => (text !== null && text.trim() !== "" && parse(text) === null ? text : null));
        onBlur?.(event);
      }}
      className={`field num text-right ${className}`}
    />
  );
}

export function CurrencyToggle({ value, onChange }: { value: Currency; onChange: (value: Currency) => void }) {
  const t = useText();
  return (
    <Segmented
      label={t.common.currency}
      value={value}
      onChange={onChange}
      options={[
        { value: "GEL", label: "₾" },
        { value: "USD", label: "$" },
      ]}
    />
  );
}

/** A date typed as 7, 7.12 or 07.12.2026, moved a day with the arrow keys, or chosen in a calendar. */
export function DateInput({
  value,
  onChange,
  className = "",
  onBlur,
  onKeyDown,
  bare,
  typedFirst = null,
  ref,
  ...props
}: FieldProps & {
  value: string | null;
  onChange: (value: string | null) => void;
  bare?: boolean;
  typedFirst?: string | null;
  ref?: Ref<HTMLInputElement>;
}) {
  const t = useText();
  const [typed, setTyped] = useState<string | null>(typedFirst);
  const [isOpen, setIsOpen] = useState(false);
  const anchor = useRef<HTMLSpanElement>(null);
  const calendar = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!isOpen) {
      return;
    }

    const close = (event: PointerEvent) => {
      const target = event.target as Node;
      if (!anchor.current?.contains(target) && !calendar.current?.contains(target)) {
        setIsOpen(false);
      }
    };
    document.addEventListener("pointerdown", close);
    return () => document.removeEventListener("pointerdown", close);
  }, [isOpen]);

  return (
    <span ref={anchor} className={`relative block min-w-0 ${className}`}>
      <input
        autoComplete="off"
        inputMode="numeric"
        {...props}
        ref={ref}
        value={typed ?? (value === null ? "" : format.date(value))}
        onChange={(event) => {
          setTyped(event.target.value);
          if (event.target.value.trim() === "") {
            onChange(null);
            return;
          }

          const date = parseDate(event.target.value);
          if (date !== null) {
            onChange(date);
          }
        }}
        onKeyDown={(event) => {
          if (event.key === "ArrowUp" || event.key === "ArrowDown") {
            event.preventDefault();
            setTyped(null);
            onChange(addDays(value ?? format.today(), event.key === "ArrowUp" ? 1 : -1));
          } else if (event.key === "Escape" && isOpen) {
            event.preventDefault();
            event.stopPropagation();
            setIsOpen(false);
          }
          onKeyDown?.(event);
        }}
        onBlur={(event) => {
          setTyped(null);
          onBlur?.(event);
        }}
        className={bare ? "cell-input num" : "field num !pr-8"}
      />
      {!bare && (
        <button
          type="button"
          tabIndex={-1}
          aria-label={t.common.date}
          onClick={() => setIsOpen((open) => !open)}
          className="absolute right-1 top-1 flex h-6 w-6 items-center justify-center rounded text-subtle hover:bg-neutral"
        >
          <CalendarDays className="h-4 w-4" />
        </button>
      )}
      {isOpen && (
        <Anchored anchor={anchor} className="p-3">
          <div ref={calendar}>
            <Calendar
              value={value}
              onChange={(date) => {
                setTyped(null);
                onChange(date);
                setIsOpen(false);
              }}
            />
          </div>
        </Anchored>
      )}
    </span>
  );
}

function Calendar({ value, onChange }: { value: string | null; onChange: (value: string) => void }) {
  const t = useText();
  const [month, setMonth] = useState((value ?? format.today()).slice(0, 7));
  const first = `${month}-01`;
  const weekday = (new Date(Number(month.slice(0, 4)), Number(month.slice(5)) - 1, 1).getDay() + 6) % 7;
  const start = addDays(first, -weekday);
  const move = (months: number) =>
    setMonth(format.localIso(new Date(Number(month.slice(0, 4)), Number(month.slice(5)) - 1 + months, 1)).slice(0, 7));
  return (
    <div className="w-[252px]">
      <div className="mb-2 flex items-center justify-between">
        <IconButton label={t.common.previousMonth} icon={<ChevronLeft />} onClick={() => move(-1)} />
        <span className="font-semibold">
          {t.months[Number(month.slice(5)) - 1]} {month.slice(0, 4)}
        </span>
        <IconButton label={t.common.nextMonth} icon={<ChevronRight />} onClick={() => move(1)} />
      </div>
      <div className="grid grid-cols-7 text-center">
        {t.weekdays.map((day) => (
          <span key={day} className="py-1 text-xs text-faint">
            {day}
          </span>
        ))}
        {Array.from({ length: 42 }, (_, index) => {
          const day = addDays(start, index);
          const isSelected = day === value;
          const isToday = day === format.today();
          return (
            <button
              key={day}
              type="button"
              onClick={() => onChange(day)}
              className={`num h-8 rounded ${
                isSelected ? "bg-brand text-on-brand" : day.slice(0, 7) === month ? "hover:bg-neutral" : "text-field hover:bg-neutral"
              } ${isToday && !isSelected ? "font-bold text-brand" : ""}`}
            >
              {Number(day.slice(8))}
            </button>
          );
        })}
      </div>
      <button type="button" onClick={() => onChange(format.today())} className="mt-2 w-full rounded py-1.5 font-medium text-brand hover:bg-brand-tint">
        {t.common.today}
      </button>
    </div>
  );
}

const MaxSuggestions = 8;

/**
 * A text field that offers what was typed before. The list opens with typing, a click or the down arrow; arrow keys choose,
 * Enter or Tab takes the chosen one; whatever is typed is accepted too. With a filter the field is a choice from a list,
 * which opens as soon as the field has the focus and shows everything that fits the filter.
 */
export function Suggest<T>({
  value,
  onChange,
  options,
  text,
  render,
  onPick,
  filter,
  bare,
  className = "",
  onKeyDown,
  onFocus,
  onBlur,
  ref,
  ...props
}: FieldProps & {
  value: string;
  onChange: (value: string) => void;
  options: readonly T[];
  text: (option: T) => string;
  render?: (option: T) => ReactNode;
  onPick?: (option: T) => void;
  filter?: string;
  bare?: boolean;
  ref?: Ref<HTMLInputElement>;
}) {
  const [isOpen, setIsOpen] = useState(false);
  const [active, setActive] = useState(-1);
  const input = useRef<HTMLInputElement>(null);
  useImperativeHandle(ref, () => input.current!);
  const listId = useId();

  const typed = (filter ?? value).trim().toLowerCase();
  const matches = isOpen
    ? options
        .map((option, index) => ({ option, index, place: text(option).toLowerCase().indexOf(typed) }))
        .filter((match) => match.place >= 0 && text(match.option).toLowerCase() !== typed)
        .sort((a, b) => Math.min(a.place, 1) - Math.min(b.place, 1) || a.index - b.index)
        .slice(0, filter === undefined ? MaxSuggestions : options.length)
    : [];
  const chosen = matches[active];

  useEffect(() => {
    document.getElementById(`${listId}-${active}`)?.scrollIntoView({ block: "nearest" });
  }, [listId, active]);

  const pick = (option: T) => {
    onChange(text(option));
    onPick?.(option);
    setIsOpen(false);
    setActive(-1);
  };

  const handleKeys = (event: KeyboardEvent<HTMLInputElement>) => {
    if (matches.length > 0 && (event.key === "ArrowDown" || event.key === "ArrowUp")) {
      event.preventDefault();
      setActive((index) => (event.key === "ArrowDown" ? (index + 1) % matches.length : (index <= 0 ? matches.length : index) - 1));
      return;
    }

    if (!bare && !isOpen && event.key === "ArrowDown") {
      event.preventDefault();
      setIsOpen(true);
      return;
    }

    if (event.key === "Escape" && matches.length > 0) {
      event.preventDefault();
      event.stopPropagation();
      setIsOpen(false);
      return;
    }

    if (chosen !== undefined && (event.key === "Enter" || event.key === "Tab")) {
      pick(chosen.option);
      if (event.key === "Enter") {
        event.preventDefault();
        return;
      }
    }

    onKeyDown?.(event);
  };

  return (
    <>
      <input
        autoComplete="off"
        {...props}
        ref={input}
        role="combobox"
        aria-expanded={matches.length > 0}
        aria-controls={listId}
        aria-activedescendant={chosen === undefined ? undefined : `${listId}-${active}`}
        value={value}
        onChange={(event) => {
          onChange(event.target.value);
          setIsOpen(true);
          setActive(-1);
        }}
        onFocus={(event) => {
          setIsOpen(filter !== undefined);
          onFocus?.(event);
        }}
        onClick={() => setIsOpen(true)}
        onBlur={(event) => {
          setIsOpen(false);
          setActive(-1);
          onBlur?.(event);
        }}
        onKeyDown={handleKeys}
        className={bare ? `cell-input ${className}` : `field ${className}`}
      />
      {matches.length > 0 && (
        <Anchored anchor={input} matchWidth className="py-1">
          <div id={listId} role="listbox" className="max-h-80 overflow-y-auto">
            {matches.map((match, index) => (
              <div
                key={text(match.option)}
                id={`${listId}-${index}`}
                role="option"
                aria-selected={index === active}
                onMouseDown={(event) => {
                  event.preventDefault();
                  pick(match.option);
                }}
                onMouseMove={() => setActive(index)}
                className={`cursor-pointer px-3 py-1.5 ${index === active ? "bg-neutral" : ""}`}
              >
                {render?.(match.option) ?? text(match.option)}
              </div>
            ))}
          </div>
        </Anchored>
      )}
    </>
  );
}

/**
 * The category of an expense, typed: the list shows every category while nothing is typed and narrows with each letter.
 * A name that is not in the list becomes a new category when the expense is saved.
 */
export function CategoryInput({
  value,
  onChange,
  categories,
  bare,
  ...props
}: FieldProps & {
  value: string;
  onChange: (value: string) => void;
  categories: readonly { name: string; color: string }[];
  bare?: boolean;
  ref?: Ref<HTMLInputElement>;
}) {
  const [isTyping, setIsTyping] = useState(false);
  return (
    <Suggest
      {...props}
      bare={bare}
      value={value}
      onChange={(next) => {
        setIsTyping(true);
        onChange(next);
      }}
      onFocus={(event) => {
        setIsTyping(false);
        props.onFocus?.(event);
      }}
      filter={isTyping ? value : ""}
      options={categories}
      text={(category) => category.name}
      render={(category) => (
        <span className="flex items-center gap-2">
          <span className="h-2 w-2 shrink-0 rounded-[2px]" style={{ background: categoryColor(category.color) }} aria-hidden />
          {category.name}
        </span>
      )}
    />
  );
}
