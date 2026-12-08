import * as format from "../format";

type Part = { label: string; value: number; color: string };

/** One amount in dollars split into its parts, with every part named and counted below. */
export function SplitBar({ parts }: { parts: Part[] }) {
  const whole = parts.reduce((sum, part) => sum + part.value, 0);
  return (
    <div className="flex flex-col gap-3">
      <div className="flex h-4 gap-0.5 overflow-hidden rounded">
        {parts
          .filter((part) => part.value > 0)
          .map((part) => (
            <span key={part.label} title={`${part.label}: ${format.roundMoney(part.value, "USD")}`} style={{ flex: `${part.value} 1 0`, background: part.color }} />
          ))}
      </div>
      <div className="flex flex-wrap gap-x-8 gap-y-2">
        {parts.map((part) => (
          <span key={part.label} className="flex items-center gap-2">
            <Swatch color={part.color} />
            <span className="text-subtle">{part.label}</span>
            <b className="num font-semibold">{format.roundMoney(part.value, "USD")}</b>
            <span className="num text-faint">{format.percent(part.value, whole)}</span>
          </span>
        ))}
      </div>
    </div>
  );
}

export function Swatch({ color }: { color: string }) {
  return <span className="h-2.5 w-2.5 shrink-0 rounded-[2px]" style={{ background: color }} aria-hidden />;
}
