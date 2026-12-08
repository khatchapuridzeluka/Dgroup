import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { MutationCache, QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { createBrowserRouter, Navigate, RouterProvider } from "react-router";
import "./index.css";
import { Layout } from "./components/Layout";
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
import { SettingsPage } from "./pages/SettingsPage";
import { UnitsPage } from "./pages/UnitsPage";
import { currentText, errorText, TextProvider } from "./text";

const queryClient = new QueryClient({
  mutationCache: new MutationCache({
    onError: (error, _input, _context, mutation) => {
      if (mutation.meta?.quiet !== true) {
        showToast({ tone: "bad", text: errorText(currentText(), error) });
      }
    },
  }),
  defaultOptions: {
    queries: { staleTime: 60_000, refetchOnWindowFocus: false, retry: 1 },
  },
});

const router = createBrowserRouter([
  { path: "/", element: <HomePage /> },
  { path: "/new", element: <NewProjectPage /> },
  {
    path: "/p/:projectId",
    element: <Layout />,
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
