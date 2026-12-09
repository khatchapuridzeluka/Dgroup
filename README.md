# D Group

**The company's Excel workbook as a shared web app.** Expenses, apartments, sales, payments, partners, the bank, the budget and small calculations: everything from the workbook is here, every total is calculated, and every open window shows a change at once.

> **Status:** first version. It covers what the workbook holds today: add, change, delete, totals and charts. The automation, alerts and AI of the [specification](docs/SPECIFICATION.md) are not started; see [What is left out](#what-is-left-out).

## What it does

One line per page; [docs/FEATURES.md](docs/FEATURES.md) has the detail.

| Page | What it does |
|---|---|
| **Overview** (მიმოხილვა) | Sales, received, still to receive, spent and free apartments; money in and out per month; the building floor by floor; where the money went; the latest expenses |
| **Expenses** (ხარჯები) | The journal as a sheet: the first row is always ready for the next expense, every cell is changed in place, rows can be pasted from Excel, several are changed or deleted at once; filters and totals; a second view with charts and analytics |
| **Units** (ბინები) | The building drawn with real proportions, or a list; prices, buyers, selling a free unit, new prices for all free units at once |
| **Sales** (გაყიდვები) | Buyers with what is paid and left, all payments, the bank, utilities and VAT |
| **Partners and bank** (პარტნიორები და ბანკი) | What each put in, got back and was paid in interest; the expected profit with a price slider |
| **Budget** (ბიუჯეტი) | Planned costs with what is already spent on each, found in the expenses by words |
| **Calculations** (გათვლები) | The small sums that used to be on a spare sheet |
| **History** (ისტორია) | Who added, changed or deleted what, with old and new values; brings deleted records back |
| **Excel** (ექსელი) | Reads the company's workbook into a new project and shows first whether every total agrees; downloads the project as a workbook |
| **Settings** (პარამეტრები) | The project's details, the reserve dollar rate, the expense categories |
| **Assistant** (ასისტენტი) | A chat beside every page that answers questions about the project from its data, through read-only tools; it never works a number out itself, and links the pages its answer is based on |

`Ctrl+K` searches everything, `C` adds something from any page, and the interface is Georgian with English as an option.

## Start it

You need the .NET 10 SDK, Node.js 22 or newer and Docker.

```bash
docker compose up -d                                              # Postgres 18 on 127.0.0.1:5433
dotnet run --project src/Dgroup.WebAPI --launch-profile http      # API on :5026, Swagger at /swagger
npm --prefix frontend install                                     # once
npm --prefix frontend run dev                                     # the app on http://localhost:5174
```

In Rider, open `Dgroup.sln`, add a Docker connection named `Docker` once (Settings, Build, Docker), run `Database`, then `D Group`, which starts the API and the website and opens the site.

The first start creates the tables and, when there is no project yet, imports the first `.xlsx` file in [`data/`](data/README.md), so the app opens with the real numbers. To start over, run `docker compose down -v` and start again.

The assistant needs an Anthropic API key, kept in user-secrets and never in the repository. Everything else works without it.

```bash
dotnet user-secrets set "Anthropic:ApiKey" "<key>" --project src/Dgroup.WebAPI
```

## Architecture

A monolith with onion layering, the same as in gradewise: one ASP.NET Core process serves the API and the live updates, and the React app is a thin client over it.

```mermaid
flowchart LR
    B["Browser<br/>React app"] -- "/api" --> W
    W -- "SignalR: what changed" --> B

    subgraph API ["ASP.NET Core API (one process)"]
        W["WebAPI<br/>thin controllers, Swagger, live hub"] --> A["Application<br/>use cases, workbook import"]
        A --> D["Domain<br/>records, money rules"]
        I["Infrastructure<br/>EF Core stores, .xlsx files"] -. "implements ports" .-> A
    end

    I --> PG[("PostgreSQL 18")]
```

- Dependencies point inward: WebAPI → Application → Domain; Infrastructure implements Application's ports. WebAPI references Infrastructure only to register it and to migrate and fill a new database at the start.
- Domain and Application use no outside packages. `ReferencesTests` fails if one is added.
- Contract first: controllers return Application contracts, Swagger describes them, and the frontend's TypeScript types are generated from that.
- Nothing is typed as a total. What is paid, left, spent and earned always comes from the records.
- Lari and dollars are added at the National Bank's rate of each amount's day. `ExchangeRateUpdates` fetches the days that are missing from nbg.gov.ge; only the date is sent.
- Every save goes through one place (`ActivityInterceptor`), which stamps who and when, writes the history and tells every open window what changed.
- Deleting only marks a record, so it can always be brought back.

| Folder | What is in it |
|---|---|
| `src/Dgroup.Domain` | Records (`Expense`, `Unit`, `Deal`, `Payment`, `FundingSource`, `BudgetItem`, `Calculation`) and rules: rounding, the default categories and how a category is guessed |
| `src/Dgroup.Application` | Use cases, contracts and ports; `Import/` reads the workbook |
| `src/Dgroup.Infrastructure` | EF Core with Postgres, the history, reading and writing `.xlsx` files without a library |
| `src/Dgroup.WebAPI` | Controllers, error answers, the live hub, start-up |
| `tests/Dgroup.Tests` | xUnit v3: money rules, use cases with fakes, the import against a small made-up workbook and, when it is in `data/`, the real one |
| `frontend/` | React + Vite |
| `docs/` | [Features](docs/FEATURES.md), [API](docs/API.md), [how the workbook is read](docs/EXCEL.md), [specification](docs/SPECIFICATION.md) |

**Backend:** C# and ASP.NET Core on .NET 10, EF Core 10 with Npgsql, SignalR, the Anthropic SDK, Swashbuckle, Serilog, PostgreSQL 18.

**Frontend:** React 19, TypeScript, Vite, Tailwind CSS with the project's own components, TanStack Query, React Router, Recharts, lucide icons, the FiraGO typeface (bundled, nothing is loaded from the internet).

## Tests

```bash
dotnet test --project tests/Dgroup.Tests
npm --prefix frontend run build      # type check and production build
```

## Data and privacy

- The assistant sends Anthropic what people write in the chat, the project's name and the date, and what its tools read: totals, expenses, units, and buyers' names with their payments. Phone numbers are never sent. The tools only read.
- The workbook has buyers' names and phone numbers. Everything in `data/` except its README is git-ignored; keep it that way.
- **There is no sign-in yet.** The API and the database listen only on this computer. Do not put them on a server or open them to the network before sign-in and roles are added. The name at the bottom of the menu only says who made a change; it is not a login.
- The database password in `appsettings.Development.json` and `docker-compose.yml` is for local development only.

## What is left out

From the [specification](docs/SPECIFICATION.md), on purpose, for later: sign-in and roles, AI, the Telegram bot and receipt photos, alerts about late buyers, payment schedules, contracts and receipts as PDF and the cash-flow forecast.
