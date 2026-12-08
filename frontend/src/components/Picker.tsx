import { type ReactNode, useState } from "react";
import { Suggest } from "./inputs";

type PickerOption = { id: string; label: string; hint?: ReactNode };

/** A choice from a long list by typing a few letters; only what is in the list can be chosen. */
export function Picker({
  options,
  value,
  onChange,
  ...props
}: {
  options: readonly PickerOption[];
  value: string | null;
  onChange: (id: string | null) => void;
  id?: string;
  placeholder?: string;
  "aria-label"?: string;
  "aria-invalid"?: boolean;
  "data-autofocus"?: boolean;
}) {
  const [typed, setTyped] = useState<string | null>(null);
  const chosen = options.find((option) => option.id === value);
  return (
    <Suggest
      {...props}
      value={typed ?? chosen?.label ?? ""}
      filter={typed ?? ""}
      onFocus={(event) => event.target.select()}
      onChange={(text) => {
        setTyped(text);
        onChange(options.find((option) => option.label === text)?.id ?? null);
      }}
      onPick={(option) => {
        setTyped(null);
        onChange(option.id);
      }}
      onBlur={() => setTyped(null)}
      options={options}
      text={(option) => option.label}
      render={(option) => (
        <span className="flex items-baseline justify-between gap-4">
          <span className="truncate">{option.label}</span>
          {option.hint && <span className="num shrink-0 text-xs text-faint">{option.hint}</span>}
        </span>
      )}
    />
  );
}
