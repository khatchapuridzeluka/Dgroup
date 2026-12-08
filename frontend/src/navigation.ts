import { Building2, Calculator, ChartNoAxesColumn, FileSpreadsheet, Handshake, History, type LucideIcon, ReceiptText, Settings, Target, UsersRound } from "lucide-react";
import type { Dictionary } from "./text/ka";

export type Section = { path: string; label: (t: Dictionary) => string; icon: LucideIcon };

export const mainSections: Section[] = [
  { path: "", label: (t) => t.nav.overview, icon: ChartNoAxesColumn },
  { path: "expenses", label: (t) => t.nav.expenses, icon: ReceiptText },
  { path: "units", label: (t) => t.nav.units, icon: Building2 },
  { path: "sales", label: (t) => t.nav.sales, icon: Handshake },
  { path: "partners", label: (t) => t.nav.partners, icon: UsersRound },
  { path: "budget", label: (t) => t.nav.budget, icon: Target },
  { path: "calculations", label: (t) => t.nav.calculations, icon: Calculator },
];

export const toolSections: Section[] = [
  { path: "history", label: (t) => t.nav.history, icon: History },
  { path: "excel", label: (t) => t.nav.excel, icon: FileSpreadsheet },
  { path: "settings", label: (t) => t.nav.settings, icon: Settings },
];
