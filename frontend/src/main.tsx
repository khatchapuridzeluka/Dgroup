import { type ReactNode, StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { MutationCache, QueryCache, QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { createBrowserRouter, Navigate, RouterProvider } from "react-router";
import "./index.css";
import { ApiError } from "./api/client";
import { Layout } from "./components/Layout";
import { RequireSignIn } from "./components/RequireSignIn";
import { ToastHost } from "./components/ToastHost";
import { showToast } from "./components/toasts";
import { BudgetPage } from "./pages/BudgetPage";
import { CalculationsPage } from "./pages/CalculationsPage";
import { ExcelPage } from "./pages/ExcelPage";
import { ExpensesPage } from "./pages/ExpensesPage";
import { HistoryPage } from "./pages/HistoryPage";
import { HomePage } from "./pages/HomePage";
import { NewProjectPage } from "./pages/NewProjectPage";
import { OverviewPage } from "./pages/OverviewPage";
import { PartnersPage } from "./pages/PartnersPage";
import { SalesPage } from "./pages/SalesPage";
import { PrivacyPage } from "./pages/PrivacyPage";
import { SettingsPage } from "./pages/SettingsPage";
import { SignInPage } from "./pages/SignInPage";
import { UnitsPage } from "./pages/UnitsPage";
import { currentText, errorText, TextProvider } from "./text";

const onUnauthorized = (error: Error) => {
  const wasSignedIn = queryClient.getQueryData(["auth", "me"]) !== undefined;
  if (error instanceof ApiError && error.status === 401 && wasSignedIn) {
    queryClient.removeQueries({ queryKey: ["auth", "me"], exact: true });
    window.location.assign(`/sign-in?returnUrl=${encodeURIComponent(window.location.pathname + window.location.search)}`);
  }
};

const queryClient: QueryClient = new QueryClient({
  queryCache: new QueryCache({ onError: onUnauthorized }),
  mutationCache: new MutationCache({
    onError: (error, _input, _context, mutation) => {
      onUnauthorized(error);
      if (error instanceof ApiError && error.status === 401) {
        return;
      }

      if (mutation.meta?.quiet !== true) {
        showToast({ tone: "bad", text: errorText(currentText(), error) });
      }
    },
  }),
  defaultOptions: {
    queries: { staleTime: 60_000, refetchOnWindowFocus: false, retry: 1 },
  },
});

const signedIn = (page: ReactNode) => <RequireSignIn>{page}</RequireSignIn>;

const router = createBrowserRouter([
  { path: "/sign-in", element: <SignInPage /> },
  { path: "/privacy", element: <PrivacyPage /> },
  { path: "/", element: signedIn(<HomePage />) },
  { path: "/new", element: signedIn(<NewProjectPage />) },
  {
    path: "/p/:projectId",
    element: signedIn(<Layout />),
    children: [
      { index: true, element: <OverviewPage /> },
      { path: "expenses", element: <ExpensesPage /> },
      { path: "units", element: <UnitsPage /> },
      { path: "sales", element: <SalesPage /> },
      { path: "partners", element: <PartnersPage /> },
      { path: "budget", element: <BudgetPage /> },
      { path: "calculations", element: <CalculationsPage /> },
      { path: "history", element: <HistoryPage /> },
      { path: "excel", element: <ExcelPage /> },
      { path: "settings", element: <SettingsPage /> },
    ],
  },
  { path: "*", element: <Navigate replace to="/" /> },
]);

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <TextProvider>
        <RouterProvider router={router} useTransitions={false} />
        <ToastHost />
      </TextProvider>
    </QueryClientProvider>
  </StrictMode>,
);
