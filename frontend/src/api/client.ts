import createClient, { type Middleware } from "openapi-fetch";
import { recall, remember } from "../storage";
import type { components, paths } from "./schema";

type Schemas = components["schemas"];

export type Currency = Schemas["Currency"];
export type PaymentMethod = Schemas["PaymentMethod"];
export type Project = Schemas["ProjectResponse"];
export type ProjectRequest = Schemas["ProjectRequest"];
export type Dashboard = Schemas["DashboardResponse"];
export type MoneyTotal = Schemas["MoneyTotal"];
export type Expense = Schemas["ExpenseResponse"];
export type ExpenseRequest = Schemas["ExpenseRequest"];
export type ExpenseList = Schemas["ExpenseListResponse"];
export type ExpenseSort = Schemas["ExpenseSort"];
export type ExpenseSuggestions = Schemas["ExpenseSuggestionsResponse"];
export type ExpenseNameSuggestion = Schemas["ExpenseNameSuggestion"];
export type ChangeExpensesRequest = Schemas["ChangeExpensesRequest"];
export type PastedExpense = Schemas["PastedExpense"];
export type ExpenseQuery = NonNullable<paths["/projects/{projectId}/expenses"]["get"]["parameters"]["query"]>;
export type Category = Schemas["ExpenseCategoryResponse"];
export type CategoryRequest = Schemas["ExpenseCategoryRequest"];
export type CategoryKind = Schemas["CategoryKind"];
export type Unit = Schemas["UnitResponse"];
export type UnitGroup = Schemas["UnitGroup"];
export type UnitRequest = Schemas["UnitRequest"];
export type UnitType = Schemas["UnitType"];
export type UnitStatus = Schemas["UnitStatus"];
export type RepriceRequest = Schemas["RepriceRequest"];
export type Deal = Schemas["DealResponse"];
export type DealGroup = Schemas["DealGroup"];
export type DealRequest = Schemas["DealRequest"];
export type DealKind = Schemas["DealKind"];
export type DealTotals = Schemas["DealTotals"];
export type DealAccountingRequest = Schemas["DealAccountingRequest"];
export type Payment = Schemas["PaymentResponse"];
export type PaymentRequest = Schemas["PaymentRequest"];
export type FundingSource = Schemas["FundingSourceResponse"];
export type FundingSourceRequest = Schemas["FundingSourceRequest"];
export type FundingKind = Schemas["FundingKind"];
export type FundingEntry = Schemas["FundingEntryResponse"];
export type FundingEntryRequest = Schemas["FundingEntryRequest"];
export type FundingEntryType = Schemas["FundingEntryType"];
export type Profit = Schemas["ProfitResponse"];
export type BudgetItem = Schemas["BudgetItemResponse"];
export type BudgetItemRequest = Schemas["BudgetItemRequest"];
export type BudgetStatus = Schemas["BudgetStatus"];
export type Calculation = Schemas["CalculationResponse"];
export type CalculationRequest = Schemas["CalculationRequest"];
export type CalculationLine = Schemas["CalculationLine"];
export type ActivityEntry = Schemas["ActivityEntryResponse"];
export type ActivityAction = Schemas["ActivityAction"];
export type RecordType = Schemas["RecordType"];
export type FieldChange = Schemas["FieldChange"];
export type ImportPreview = Schemas["ImportPreviewResponse"];
export type ImportCheck = Schemas["ImportCheck"];
export type ImportCheckKind = Schemas["ImportCheckKind"];
export type ImportReason = Schemas["ImportReason"];
export type ImportNote = Schemas["ImportNote"];
export type ImportNoteKind = Schemas["ImportNoteKind"];
export type Chat = Schemas["ChatResponse"];
export type ChatMessage = Schemas["ChatMessageResponse"];
export type DataChange = Schemas["DataChange"];
export type ErrorCode = Schemas["ErrorCode"];

export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
    readonly code?: ErrorCode,
  ) {
    super(message);
  }
}

/** This window, so a change made here is not announced here. */
export const clientId = Array.from(crypto.getRandomValues(new Uint8Array(8)), (byte) => byte.toString(16).padStart(2, "0")).join("");

export const userName = () => recall("user") ?? "";

export const setUserName = (name: string) => remember("user", name.trim());

export const requestHeaders = (): Record<string, string> => ({
  "X-Client-Id": clientId,
  ...(userName() === "" ? {} : { "X-User-Name": encodeURIComponent(userName()) }),
});

const identify: Middleware = {
  onRequest({ request }) {
    for (const [name, value] of Object.entries(requestHeaders())) {
      request.headers.set(name, value);
    }
    return request;
  },
};

export const api = createClient<paths>({ baseUrl: "/api" });
api.use(identify);

/** Waits for a call and returns its data, or throws an ApiError with the code the interface has a text for. */
export async function unwrap<T>(call: Promise<{ data?: T; error?: unknown; response: Response }>): Promise<T> {
  const { data, error, response } = await call;
  if (!response.ok) {
    const problem = (error ?? {}) as { detail?: string; title?: string; code?: ErrorCode };
    throw new ApiError(response.status, problem.detail ?? problem.title ?? response.statusText, problem.code);
  }

  return data as T;
}

export const exportUrl = (projectId: string) => `/api/projects/${projectId}/export`;

export function expensesExportUrl(projectId: string, query: ExpenseQuery): string {
  const parameters = new URLSearchParams();
  for (const [name, value] of Object.entries(query)) {
    if (value !== undefined && value !== null && value !== "") {
      parameters.set(name, String(value));
    }
  }
  return `/api/projects/${projectId}/export/expenses?${parameters}`;
}
