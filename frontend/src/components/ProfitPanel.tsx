import { useDeferredValue, useState } from "react";
import type { Profit } from "../api/client";
import { useProfit } from "../api/hooks";
import * as format from "../format";
import { useText } from "../text";
import { useProjectId } from "./project";
import { Button, Panel } from "./ui";

const Step = 10;

/** What would be left if every free unit were sold, at a price that can be tried out with the slider. */
export function ProfitPanel() {
  const t = useText();
  const projectId = useProjectId();
  const [price, setPrice] = useState<number | null>(null);
  const asked = useDeferredValue(price);
  const today = useProfit(projectId, undefined).data;
  const profit = useProfit(projectId, asked ?? undefined).data;
  if (today === undefined || profit === undefined) {
    return null;
  }

  const listPrice = Math.round(today.freePerM2 ?? 0);
  const shown = price ?? listPrice;
  return (
    <Panel title={t.partners.profit} note={t.partners.profitText}>
      <div className="grid gap-6 p-4 xl:grid-cols-[minmax(0,1fr)_minmax(0,1.4fr)]">
        <div>
          {listPrice > 0 && (
            <div className="rounded-lg bg-sunken p-4">
              <label htmlFor="free-price" className="flex items-baseline justify-between gap-3">
                <span className="text-[13px] text-subtle">{t.partners.freePrice}</span>
                <b className="text-lg font-semibold">{t.units.perM2Value(format.money(shown, "USD"))}</b>
              </label>
              <input
                id="free-price"
                type="range"
                min={Math.round((listPrice * 0.5) / Step) * Step}
                max={Math.round((listPrice * 2) / Step) * Step}
                step={Step}
                value={shown}
                onChange={(event) => setPrice(Number(event.target.value))}
                className="mt-3 w-full accent-brand"
              />
              <Button small variant="subtle" className="mt-1" disabled={price === null} onClick={() => setPrice(null)}>
                {t.partners.listPrices}: {format.money(listPrice, "USD")}
              </Button>
            </div>
          )}
          <Shares profit={profit} />
        </div>
        <div className="grid gap-x-8 gap-y-6 sm:grid-cols-2">
          <Sum
            title={t.partners.byActual}
            rows={[
              { label: t.partners.signedSales, value: profit.sales },
              { label: t.partners.freeValue, value: profit.free },
              { label: t.partners.costs, value: -profit.costs, hint: t.partners.costsHint },
              { label: t.partners.interest, value: -profit.interest },
            ]}
            result={profit.profit}
          />
          <Sum
            title={t.partners.byBudget}
            rows={[
              { label: t.partners.signedSales, value: profit.sales },
              { label: t.partners.freeValue, value: profit.free },
              { label: t.partners.budget, value: -profit.planned },
            ]}
            result={profit.plannedProfit}
          />
        </div>
      </div>
    </Panel>
  );
}

function Sum({ title, rows, result }: { title: string; rows: { label: string; value: number; hint?: string }[]; result: number }) {
  const t = useText();
  return (
    <div className="flex flex-col">
      <h3 className="mb-1 font-semibold">{title}</h3>
      <dl className="flex flex-1 flex-col">
        {rows.map((row) => (
          <div key={row.label} className="flex items-baseline justify-between gap-3 border-b border-line py-2">
            <dt className="text-subtle" title={row.hint}>
              {row.label}
              {row.hint && <span className="block text-xs text-faint">{row.hint}</span>}
            </dt>
            <dd className="num whitespace-nowrap">{format.roundMoney(row.value, "USD")}</dd>
          </div>
        ))}
        <div className="mt-auto flex items-baseline justify-between gap-3 border-t-2 border-line pt-2">
          <dt className="font-semibold">{t.partners.result}</dt>
          <dd className={`text-lg font-semibold ${result < 0 ? "text-bad-ink" : ""}`}>{format.roundMoney(result, "USD")}</dd>
        </div>
      </dl>
    </div>
  );
}

function Shares({ profit }: { profit: Profit }) {
  const t = useText();
  return (
    <div className="mt-4">
      <h3 className="mb-1 font-semibold">{t.partners.shares}</h3>
      {profit.shares.length === 0 ? (
        <p className="text-[13px] text-subtle">{t.partners.noShares}</p>
      ) : (
        <ul>
          {profit.shares.map((share) => (
            <li key={share.sourceId} className="flex items-baseline justify-between gap-3 border-b border-line py-2">
              <span>
                {share.name} <span className="text-faint">{share.percent}%</span>
              </span>
              <b className="num font-semibold">{format.roundMoney(share.amount, "USD")}</b>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
