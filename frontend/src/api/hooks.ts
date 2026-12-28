import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  api,
  type CategoryRequest,
  type ChangeExpensesRequest,
  type DealAccountingRequest,
  type DealRequest,
  type ActivityAction,
  type DocumentGroup,
  type DocumentRequest,
  type Expense,
  type ExpenseList,
  type ExpenseQuery,
  type ExpenseRequest,
  type ImportPreview,
  type PaymentRequest,
  type Project,
  type ProjectDocument,
  type ProjectRequest,
  type RecordType,
  type RepriceRequest,
  requestHeaders,
  type Unit,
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

export const useCategoryGuess = (projectId: string, name: string, supplier: string, enabled: boolean) =>
  useQuery({
    queryKey: projectKey(projectId, "expenses", "category-guess", name.trim(), supplier.trim()),
    queryFn: () =>
      unwrap(api.GET("/projects/{projectId}/expenses/category-guess", { params: { path: { projectId }, query: { name, supplier } } })),
    enabled,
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

/** Deletes one record of any type; each type has its own address. */
const deletions: Record<Exclude<RecordType, "ExpenseCategory">, (id: string) => Promise<unknown>> = {
  DocumentGroup: (id) => unwrap(api.DELETE("/document-groups/{id}", { params: { path: { id } } })),
  Document: (id) => unwrap(api.DELETE("/documents/{id}", { params: { path: { id } } })),
  Project: (id) => unwrap(api.DELETE("/projects/{id}", { params: { path: { id } } })),
  Unit: (id) => unwrap(api.DELETE("/units/{id}", { params: { path: { id } } })),
  Deal: (id) => unwrap(api.DELETE("/deals/{id}", { params: { path: { id } } })),
  Payment: (id) => unwrap(api.DELETE("/payments/{id}", { params: { path: { id } } })),
  Expense: (id) => unwrap(api.DELETE("/expenses/{id}", { params: { path: { id } } })),
};

export type DeletableType = keyof typeof deletions;

export const useDelete = () => useChange(({ type, id }: { type: DeletableType; id: string }) => deletions[type](id));

export const useRestore = () =>
  useChange((body: { recordType: RecordType; ids: string[] }) => unwrap(api.POST("/activity/restore", { body })));

async function upload<T>(path: string, fields: Record<string, string | Blob>, method = "POST"): Promise<T> {
  const body = new FormData();
  for (const [name, value] of Object.entries(fields)) {
    body.append(name, value);
  }

  const response = await fetch(`/api${path}`, { method, body, headers: requestHeaders() });
  const content: unknown = await response.json().catch(() => undefined);
  return unwrap<T>(Promise.resolve({ data: content as T, error: content, response }));
}

export const useUploadPlan = () =>
  useChange(({ unitId, file }: { unitId: string; file: File }) => upload<Unit>(`/units/${unitId}/plan`, { file }, "PUT"), { quiet: true });

export const useDeletePlan = () =>
  useChange((unitId: string) => unwrap(api.DELETE("/units/{unitId}/plan", { params: { path: { unitId } } })), { quiet: true });

export const useDocumentGroups = (projectId: string) =>
  useQuery({
    queryKey: projectKey(projectId, "documents", "groups"),
    queryFn: (): Promise<DocumentGroup[]> =>
      unwrap(api.GET("/projects/{projectId}/document-groups", { params: { path: { projectId } } })),
  });

export const useDocuments = (projectId: string, filter: { groupId?: string; unitId?: string; search?: string }, enabled = true) =>
  useQuery({
    queryKey: projectKey(projectId, "documents", "list", filter),
    queryFn: (): Promise<ProjectDocument[]> =>
      unwrap(api.GET("/projects/{projectId}/documents", { params: { path: { projectId }, query: filter } })),
    placeholderData: keepPreviousData,
    enabled,
  });

export const useAddDocumentGroup = (projectId: string) =>
  useChange(
    (name: string) => unwrap(api.POST("/projects/{projectId}/document-groups", { params: { path: { projectId } }, body: { name } })),
    { quiet: true },
  );

export const useRenameDocumentGroup = () =>
  useChange(
    ({ id, name }: { id: string; name: string }) => unwrap(api.PUT("/document-groups/{id}", { params: { path: { id } }, body: { name } })),
    { quiet: true },
  );

export const useUploadDocument = (projectId: string) =>
  useChange(
    ({ file, groupId, unitId }: { file: File; groupId: string; unitId?: string }) =>
      upload<ProjectDocument>(`/projects/${projectId}/documents`, { file, groupId, ...(unitId ? { unitId } : {}) }),
    { quiet: true },
  );

export const useUpdateDocument = () =>
  useChange(
    ({ id, body }: { id: string; body: DocumentRequest }) => unwrap(api.PUT("/documents/{id}", { params: { path: { id } }, body })),
    { quiet: true },
  );

export const usePreviewImport = () =>
  useMutation({ mutationFn: (file: File) => upload<ImportPreview>("/import/preview", { file }), meta: { quiet: true } });

export const useImport = () =>
  useChange(
    ({ file, name, usdRate }: { file: File; name: string; usdRate: number }) =>
      upload<Project>("/import", { file, name, usdRate: String(usdRate) }),
    { quiet: true },
  );
