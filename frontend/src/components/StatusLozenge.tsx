import type { UnitStatus } from "../api/client";
import { useText } from "../text";
import { Lozenge, type Tone } from "./ui";

const tones: Record<UnitStatus, Tone> = { Free: "good", Sold: "brand", Reserved: "warn", Barter: "barter" };

export function StatusLozenge({ status }: { status: UnitStatus }) {
  const t = useText();
  return <Lozenge tone={tones[status]}>{t.unitStatus[status]}</Lozenge>;
}
