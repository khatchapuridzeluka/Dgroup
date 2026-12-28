import { Building2, ChartNoAxesColumn, FileSpreadsheet, FolderOpen, Handshake, History, type LucideIcon, ReceiptText, Settings } from "lucide-react";
import type { Dictionary } from "./text/ka";

export type Section = { path: string; label: (t: Dictionary) => string; icon: LucideIcon };

export const mainSections: Section[] = [
  { path: "", label: (t) => t.nav.overview, icon: ChartNoAxesColumn },
  { path: "expenses", label: (t) => t.nav.expenses, icon: ReceiptText },
  { path: "units", label: (t) => t.nav.units, icon: Building2 },
  { path: "sales", label: (t) => t.nav.sales, icon: Handshake },
  { path: "documents", label: (t) => t.nav.documents, icon: FolderOpen },
];

export const toolSections: Section[] = [
  { path: "history", label: (t) => t.nav.history, icon: History },
  { path: "excel", label: (t) => t.nav.excel, icon: FileSpreadsheet },
  { path: "settings", label: (t) => t.nav.settings, icon: Settings },
];
