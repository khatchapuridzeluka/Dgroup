import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  api,
  type BudgetItemRequest,
  type CalculationRequest,
  type CategoryRequest,
  type ChangeExpensesRequest,
  type DealAccountingRequest,
  type DealRequest,
  type ActivityAction,
  type Expense,
  type ExpenseList,
  type ExpenseQuery,
  type ExpenseRequest,
  type FundingEntryRequest,
  type FundingSourceRequest,
  type ImportPreview,
  type PaymentRequest,
  type Project,
  type ProjectRequest,
  type RecordType,
  type RepriceRequest,
  requestHeaders,
  type UnitRequest,
  unwrap,
  type UnitType,
} from "./client";

const projectKey = (projectId: string, ...rest: unknown[]) => ["projects", projectId, ...rest];

export const useCurrentUser = () =>
  useQuery({ queryKey: ["auth", "me"], queryFn: () => unwrap(api.GET("/auth/me")), retry: false, staleTime: Infinity });

export const useSignOut = () =>
  useMutation({
    mutationFn: () => unwrap(api.POST("/auth/logout")),
    onSuccess: () => {
      window.location.assign("/sign-in");
    },
  });

export const useProjects = () => useQuery({ queryKey: ["projects"], queryFn: () => unwrap(api.GET("/projects")) });

export const useLatestRate = () =>
  useQuery({ queryKey: ["projects", "latest-rate"], queryFn: () => unwrap(api.GET("/exchange-rates/latest")) });

export const useDashboard = (projectId: string) =>
  useQuery({
    queryKey: projectKey(projectId, "dashboard"),
    queryFn: () => unwrap(api.GET("/projects/{projectId}/dashboard", { params: { path: { projectId } } })),
  });

export const useExpenses = (projectId: string, query: ExpenseQuery, enabled = true) =>
  useQuery({
    queryKey: projectKey(projectId, "expenses", "list", query),
    queryFn: () => unwrap(api.GET("/projects/{projectId}/expenses", { params: { path: { projectId }, query } })),
    placeholderData: keepPreviousData,
    enabled,
  });

export const useExpenseSummary = (projectId: string, query: ExpenseQuery) =>
  useQuery({
    queryKey: projectKey(projectId, "expenses", "summary", query),
    queryFn: () => unwrap(api.GET("/projects/{projectId}/expenses/summary", { params: { path: { projectId }, query } })),
    placeholderData: keepPreviousData,
  });

export const useExpenseSuggestions = (projectId: string) =>
  useQuery({
    queryKey: projectKey(projectId, "expenses", "suggestions"),
    queryFn: () => unwrap(api.GET("/projects/{projectId}/expenses/suggestions", { params: { path: { projectId } } })),
  });

export const useCategories = (projectId: string) =>
  useQuery({
    queryKey: projectKey(projectId, "categories"),
    queryFn: () => unwrap(api.GET("/projects/{projectId}/expense-categories", { params: { path: { projectId } } })),
  });

export const useUnits = (projectId: string) =>
  useQuery({
    queryKey: projectKey(projectId, "units"),
    queryFn: () => unwrap(api.GET("/projects/{projectId}/units", { params: { path: { projectId } } })),
  });

export const useUnitAnalytics = (projectId: string, type: UnitType) =>
  useQuery({
    queryKey: projectKey(projectId, "units", "analytics", type),
    queryFn: () => unwrap(api.GET("/projects/{projectId}/units/analytics", { params: { path: { projectId }, query: { type } } })),
    placeholderData: keepPreviousData,
  });

export const useDealAnalytics = (projectId: string) =>
  useQuery({
    queryKey: projectKey(projectId, "deals", "analytics"),
    queryFn: () => unwrap(api.GET("/projects/{projectId}/deals/analytics", { params: { path: { projectId } } })),
  });

export const useDeals = (projectId: string) =>
  useQuery({
    queryKey: projectKey(projectId, "deals"),
    queryFn: () => unwrap(api.GET("/projects/{projectId}/deals", { params: { path: { projectId } } })),
  });

export const useFunding = (projectId: string) =>
  useQuery({
    queryKey: projectKey(projectId, "funding"),
    queryFn: () => unwrap(api.GET("/projects/{projectId}/funding", { params: { path: { projectId } } })),
  });

export const useProfit = (projectId: string, pricePerM2: number | undefined) =>
  useQuery({
    queryKey: projectKey(projectId, "profit", pricePerM2),
    queryFn: () => unwrap(api.GET("/projects/{projectId}/profit", { params: { path: { projectId }, query: { pricePerM2 } } })),
    placeholderData: keepPreviousData,
  });

export const useBudget = (projectId: string) =>
  useQuery({
    queryKey: projectKey(projectId, "budget"),
    queryFn: () => unwrap(api.GET("/projects/{projectId}/budget", { params: { path: { projectId } } })),
  });

export const useCalculations = (projectId: string) =>
  useQuery({
    queryKey: projectKey(projectId, "calculations"),
    queryFn: () => unwrap(api.GET("/projects/{projectId}/calculations", { params: { path: { projectId } } })),
  });

export const useActivity = (projectId: string, filter: { recordType?: RecordType; action?: ActivityAction; page: number }) =>
  useQuery({
    queryKey: projectKey(projectId, "activity", filter),
    queryFn: () => unwrap(api.GET("/projects/{projectId}/activity", { params: { path: { projectId }, query: filter } })),
    placeholderData: keepPreviousData,
  });

/** Every total can depend on every record, so after a change all that is on the screen is read again. */
function useChange<TInput, TResult>(mutationFn: (input: TInput) => Promise<TResult>, meta?: { quiet?: boolean }) {
  const queryClient = useQueryClient();
  return useMutation({ mutationFn, meta, onSuccess: () => queryClient.invalidateQueries({ queryKey: ["projects"] }) });
}

export const useAddProject = () => useChange((body: ProjectRequest) => unwrap(api.POST("/projects", { body })), { quiet: true });

export const useUpdateProject = () =>
  useChange(({ id, body }: { id: string; body: ProjectRequest }) => unwrap(api.PUT("/projects/{id}", { params: { path: { id } }, body })), {
    quiet: true,
  });

export const useAddExpense = (projectId: string) =>
  useChange((body: ExpenseRequest) => unwrap(api.POST("/projects/{projectId}/expenses", { params: { path: { projectId } }, body })), {
    quiet: true,
  });

export const useAddExpenses = (projectId: string) =>
  useChange((expenses: ExpenseRequest[]) =>
    unwrap(api.POST("/projects/{projectId}/expenses/add-many", { params: { path: { projectId } }, body: { expenses } })),
  );

export const useReadPaste = (projectId: string) =>
  useMutation({
    mutationFn: (text: string) =>
      unwrap(api.POST("/projects/{projectId}/expenses/paste", { params: { path: { projectId } }, body: { text } })),
  });

/** The new value shows at once; when the server refuses it, the old one comes back. */
export const useUpdateExpense = (projectId: string) => {
  const queryClient = useQueryClient();
  const lists = { queryKey: projectKey(projectId, "expenses", "list") };
  return useMutation({
    mutationFn: ({ id, ...body }: ExpenseRequest & { id: string }) => unwrap(api.PUT("/expenses/{id}", { params: { path: { id } }, body })),
    onMutate: async ({ id, ...body }) => {
      await queryClient.cancelQueries(lists);
      const before = queryClient.getQueriesData<ExpenseList>(lists);
      queryClient.setQueriesData<ExpenseList>(lists, (list) =>
        list === undefined
          ? list
          : { ...list, items: list.items.map((e) => (e.id === id ? ({ ...e, ...body, categoryId: body.categoryId ?? e.categoryId } as Expense) : e)) },
      );
      return before;
    },
    onError: (_error, _input, before) => before?.forEach(([key, list]) => queryClient.setQueryData(key, list)),
    onSettled: () => queryClient.invalidateQueries({ queryKey: ["projects"] }),
  });
};

export const useChangeExpenses = (projectId: string) =>
  useChange((body: ChangeExpensesRequest) =>
    unwrap(api.POST("/projects/{projectId}/expenses/change-many", { params: { path: { projectId } }, body })),
  );

export const useDeleteExpenses = (projectId: string) =>
  useChange((ids: string[]) =>
    unwrap(api.POST("/projects/{projectId}/expenses/delete-many", { params: { path: { projectId } }, body: { ids } })),
  );

export const useAddCategory = (projectId: string) =>
  useChange((body: CategoryRequest) =>
    unwrap(api.POST("/projects/{projectId}/expense-categories", { params: { path: { projectId } }, body })),
  );

export const useUpdateCategory = () =>
  useChange(({ id, body }: { id: string; body: CategoryRequest }) =>
    unwrap(api.PUT("/expense-categories/{id}", { params: { path: { id } }, body })),
  );

export const useDeleteCategory = () =>
  useChange(({ id, moveTo }: { id: string; moveTo?: string }) =>
    unwrap(api.DELETE("/expense-categories/{id}", { params: { path: { id }, query: { moveTo } } })),
  );

export const useAddUnit = (projectId: string) =>
  useChange((body: UnitRequest) => unwrap(api.POST("/projects/{projectId}/units", { params: { path: { projectId } }, body })), { quiet: true });

export const useUpdateUnit = () =>
  useChange(({ id, body }: { id: string; body: UnitRequest }) => unwrap(api.PUT("/units/{id}", { params: { path: { id } }, body })), {
    quiet: true,
  });

export const useReprice = (projectId: string) =>
  useChange(
    (body: RepriceRequest) => unwrap(api.POST("/projects/{projectId}/units/reprice", { params: { path: { projectId } }, body })),
    { quiet: true },
  );

export const useAddDeal = () =>
  useChange(
    ({ unitId, body }: { unitId: string; body: DealRequest }) =>
      unwrap(api.POST("/units/{unitId}/deals", { params: { path: { unitId } }, body })),
    { quiet: true },
  );

export const useUpdateDeal = () =>
  useChange(({ id, body }: { id: string; body: DealRequest }) => unwrap(api.PUT("/deals/{id}", { params: { path: { id } }, body })), {
    quiet: true,
  });

export const useUpdateAccounting = () =>
  useChange(({ id, body }: { id: string; body: DealAccountingRequest }) =>
    unwrap(api.PUT("/deals/{id}/accounting", { params: { path: { id } }, body })),
  );

export const useAddPayment = () =>
  useChange(
    ({ dealId, body }: { dealId: string; body: PaymentRequest }) =>
      unwrap(api.POST("/deals/{dealId}/payments", { params: { path: { dealId } }, body })),
    { quiet: true },
  );

export const useUpdatePayment = () =>
  useChange(({ id, body }: { id: string; body: PaymentRequest }) => unwrap(api.PUT("/payments/{id}", { params: { path: { id } }, body })));

export const useAddFundingSource = (projectId: string) =>
  useChange(
    (body: FundingSourceRequest) =>
      unwrap(api.POST("/projects/{projectId}/funding-sources", { params: { path: { projectId } }, body })),
    { quiet: true },
  );

export const useUpdateFundingSource = () =>
  useChange(
    ({ id, body }: { id: string; body: FundingSourceRequest }) =>
      unwrap(api.PUT("/funding-sources/{id}", { params: { path: { id } }, body })),
    { quiet: true },
  );

export const useAddFundingEntry = () =>
  useChange(
    ({ sourceId, body }: { sourceId: string; body: FundingEntryRequest }) =>
      unwrap(api.POST("/funding-sources/{id}/entries", { params: { path: { id: sourceId } }, body })),
    { quiet: true },
  );

export const useUpdateFundingEntry = () =>
  useChange(({ id, body }: { id: string; body: FundingEntryRequest }) =>
    unwrap(api.PUT("/funding-entries/{id}", { params: { path: { id } }, body })),
  );

export const useAddBudgetItem = (projectId: string) =>
  useChange(
    (body: BudgetItemRequest) => unwrap(api.POST("/projects/{projectId}/budget-items", { params: { path: { projectId } }, body })),
    { quiet: true },
  );

export const useUpdateBudgetItem = () =>
  useChange(({ id, body }: { id: string; body: BudgetItemRequest }) => unwrap(api.PUT("/budget-items/{id}", { params: { path: { id } }, body })));

export const useAddCalculation = (projectId: string) =>
  useChange(
    (body: CalculationRequest) => unwrap(api.POST("/projects/{projectId}/calculations", { params: { path: { projectId } }, body })),
    { quiet: true },
  );

export const useUpdateCalculation = () =>
  useChange(({ id, body }: { id: string; body: CalculationRequest }) => unwrap(api.PUT("/calculations/{id}", { params: { path: { id } }, body })));

/** Deletes one record of any type; each type has its own address. */
const deletions: Record<Exclude<RecordType, "ExpenseCategory">, (id: string) => Promise<unknown>> = {
  Project: (id) => unwrap(api.DELETE("/projects/{id}", { params: { path: { id } } })),
  Unit: (id) => unwrap(api.DELETE("/units/{id}", { params: { path: { id } } })),
  Deal: (id) => unwrap(api.DELETE("/deals/{id}", { params: { path: { id } } })),
  Payment: (id) => unwrap(api.DELETE("/payments/{id}", { params: { path: { id } } })),
  Expense: (id) => unwrap(api.DELETE("/expenses/{id}", { params: { path: { id } } })),
  FundingSource: (id) => unwrap(api.DELETE("/funding-sources/{id}", { params: { path: { id } } })),
  FundingEntry: (id) => unwrap(api.DELETE("/funding-entries/{id}", { params: { path: { id } } })),
  BudgetItem: (id) => unwrap(api.DELETE("/budget-items/{id}", { params: { path: { id } } })),
  Calculation: (id) => unwrap(api.DELETE("/calculations/{id}", { params: { path: { id } } })),
};

export type DeletableType = keyof typeof deletions;

export const useDelete = () => useChange(({ type, id }: { type: DeletableType; id: string }) => deletions[type](id));

export const useRestore = () =>
  useChange((body: { recordType: RecordType; ids: string[] }) => unwrap(api.POST("/activity/restore", { body })));

async function upload<T>(path: string, fields: Record<string, string | Blob>): Promise<T> {
  const body = new FormData();
  for (const [name, value] of Object.entries(fields)) {
    body.append(name, value);
  }

  const response = await fetch(`/api${path}`, { method: "POST", body, headers: requestHeaders() });
  const content: unknown = await response.json().catch(() => undefined);
  return unwrap<T>(Promise.resolve({ data: content as T, error: content, response }));
}

export const usePreviewImport = () =>
  useMutation({ mutationFn: (file: File) => upload<ImportPreview>("/import/preview", { file }), meta: { quiet: true } });

export const useImport = () =>
  useChange(
    ({ file, name, usdRate }: { file: File; name: string; usdRate: number }) =>
      upload<Project>("/import", { file, name, usdRate: String(usdRate) }),
    { quiet: true },
  );
