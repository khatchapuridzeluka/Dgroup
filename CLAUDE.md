# BuildMore

The company's Excel workbook as a web app: expenses, units, sales and payments of a building project, with totals, charts, history and live updates. Same architecture and conventions as gradewise (the Teaching-assistant repository). The product specification is in [docs/SPECIFICATION.md](docs/SPECIFICATION.md); this first version leaves out its AI, bots, alerts, sign-in and roles.

## Non-negotiables

If a task seems to need one of these broken, stop and ask Luka.

1. **Real people's data stays on Luka's computer and the project's own server.** The workbook and the database hold buyers' names and phone numbers. Nothing from `data/` is committed, nothing real goes into CI or the images, and buyers' names and phone numbers are not copied into tests, docs, commits or prompts. Tests use invented people (`SampleWorkbook`).
2. **Every endpoint needs sign-in.** Google sign-in with a cookie session, allowed only for the emails in `Auth:AllowedEmails`; the fallback policy requires it everywhere. Only `GET /health`, the sign-in routes (`AuthController`) and the WhatsApp webhook (`WhatsAppController`, which accepts only messages signed with the Meta app secret, and answers only the numbers in `WhatsApp:Contacts`) are `[AllowAnonymous]`; never add it anywhere else without asking.
3. **Money is `decimal` with its currency, never `double`, and no total is stored.** What is paid, left, spent or earned is calculated from the records every time.
4. **Nothing is really deleted.** Deleting marks a record (`TrackedRecord.Delete`), and it can be brought back. No code removes rows, and no migration drops data without asking.

## Commands

Run from the repository root; they work in bash and PowerShell alike. `.claude/launch.json` has `api` and `frontend` entries; `.run/` has Rider's `Database`, `API`, `Frontend` and `BuildMore` (the last two together).

```bash
docker compose up -d                                          # Postgres 18 on 127.0.0.1:5433 (gradewise uses 5432)

# Tests on Microsoft.Testing.Platform (global.json), which needs --project
dotnet test --project tests/BuildMore.Tests
dotnet test --project tests/BuildMore.Tests --filter-class "*DealServiceTests"

# API on :5026; Development applies pending migrations and imports data/*.xlsx when there is no project
dotnet run --project src/BuildMore.WebAPI --launch-profile http
dotnet run --project src/BuildMore.WebAPI -- --migrate           # only migrates; outside Development this is not done at the start

# Frontend: dev server on :5174, which forwards /api and the live connection to :5026 (set API_URL for another API)
npm --prefix frontend install
npm --prefix frontend run dev
npm --prefix frontend run build                               # type check, then a production build into frontend/dist
npm --prefix frontend run gen:api                             # regenerate frontend/src/api/schema.d.ts; needs the API running

# EF Core migrations (dotnet-ef is a local tool); stop the API first, they build it
dotnet tool restore
dotnet ef migrations add <Name> --project src/BuildMore.Infrastructure --startup-project src/BuildMore.WebAPI --output-dir Persistence/Migrations

# User-secrets of the WebAPI project; Luka fills in the values, never print them (no `user-secrets list`)
dotnet user-secrets set "Google:ClientId" "<client-id>" --project src/BuildMore.WebAPI
dotnet user-secrets set "Google:ClientSecret" "<client-secret>" --project src/BuildMore.WebAPI
dotnet user-secrets set "Auth:AllowedEmails:0" "<email>" --project src/BuildMore.WebAPI
dotnet user-secrets set "Anthropic:ApiKey" "<key>" --project src/BuildMore.WebAPI

# The deployed images, as CI builds them (deploy/; see README, "Deployment")
docker build -f deploy/api.Dockerfile -t buildmore-api .
docker build -f deploy/web.Dockerfile -t buildmore-web .
```

## Definition of done

1. `dotnet test --project tests/BuildMore.Tests` passes.
2. The build shows no IDE0011 (braces) warnings.
3. If contracts changed, the API types are regenerated and the frontend type-checks.
4. If the change touches something the README or `docs/` describe, they are updated in the same change.
5. The change was tried in the browser, in Georgian and at phone width, and the final message says what was checked and how.

## Architecture

Monolith, onion layering, four projects and tests on .NET 10:

```
src/BuildMore.Domain          records, enums and pure rules (money, categories)
src/BuildMore.Application     use cases, ports, contracts, Import/ (reads the workbook)
src/BuildMore.Infrastructure  EF Core/Postgres, history, .xlsx reading and writing
src/BuildMore.WebAPI          thin controllers, OpenAPI, live hub, DI composition root
tests/BuildMore.Tests         xUnit v3, with fakes
frontend/                  React + Vite
```

- Dependencies point inward: WebAPI → Application → Domain; Infrastructure → Application/Domain. Domain and Application reference **no** external packages.
- No MediatR/CQRS, no generic repository over EF, no mapping layers between identical shapes.
- Application: `Interfaces/` (ports), `Interfaces/Services/` (use-case interfaces), `Services/`, `Contracts/` (what the API takes and returns), `Models/` (port types), `Exceptions/`, `Import/`.
- **Every save goes through `ActivityInterceptor`.** It stamps the record, writes the `activity` entry with the old and new values and tells the open windows through `IChangeNotifier`. Never call `ExecuteUpdate` or `ExecuteDelete`, which would go past it. The import is the one exception: it writes a single entry for the whole file.
- **A new kind of record** is a `TrackedRecord` with a `RecordType` and a `Title`, a configuration that calls `ConfigureRecord`, and a `HideDeleted` line in `AppDbContext`. History, undo and live updates then work by themselves.
- **Errors people can cause** are an `InvalidRequestException` with an `ErrorCode`. The frontend has a text for every code in both languages, so a new code needs both (TypeScript complains until it has them).
- Lists are sorted by date and then by ID. IDs are version 7 GUIDs; records imported together get theirs from `RecordIdSequence`, so they keep the workbook's order.

### Money

- Amounts keep the currency they were made in. Sums across both go through `MoneyTotals` with `UsdRates`: each amount at the National Bank's rate of its own day, plans and undated amounts at the newest. `Project.UsdRate` is only a reserve for when no rate is known. Never convert a total with one rate.
- Unit prices, deals and payments are in dollars; utility fees and VAT are in lari, as in the workbook.
- A debt of up to `Deal.PaidTolerance` dollars is a rounding difference, and the deal counts as paid.
- Expenses in a category of the kind `Financing` (interest, money given to partners) are money spent but not a cost of the building, so the overview's costs leave them out.

### The workbook import

[docs/EXCEL.md](docs/EXCEL.md) describes how each sheet is read. Sheets are found by what is in them, not by their names. The import never guesses silently: whatever it corrects, moves or leaves out becomes an `ImportNote`, and every total of the workbook is compared in `ImportChecks` and must be reached or explained. `RealWorkbookTests` run only when the workbook is in `data/`.

### The assistant

- Every call of the language model goes through `ILanguageModel`; only `Infrastructure/LanguageModel/` uses the Anthropic SDK. Each call is saved as a `ModelCall` with its tokens, also when it failed.
- The prompt is `src/BuildMore.Application/Prompts/chat.md`. Wording goes there, never in C# strings.
- **Never make paid calls** to test something unless the owner asks for it; use `FakeLanguageModel`. The API key lives only in user-secrets (`Anthropic:ApiKey`) or `ANTHROPIC_API_KEY`; never print it.
- **Tools** are public methods marked `[AgentTool("name")]` with a `[Description]`, in classes in `Application/Tools/`. A tool calls an existing service and returns plain text with every total, rank and share already worked out in C#, so the model never calculates and the assistant always agrees with the pages. Arithmetic goes through `calculate`. Bad input comes back as text that tells the model what to fix.
- Tools are general queries with filters and a grouping, not one tool per question. Add a filter to an existing tool before adding a tool.
- `ChatContext` (scoped) holds the project, counts the calls (at most `MaxToolCalls`) and collects the tools used and the pages to link; both are saved with the answer. Each link uses the page's own URL parameters.
- Only Infrastructure references `Microsoft.Agents.AI`; `ClaudeLanguageModel` wraps the marked methods with `AIFunctionFactory` and lets `ChatClientAgent` call them. Tools only read, except `DraftTools`. Buyers' names may reach the model, their phone numbers never.
- **The assistant never saves a record.** `draft_expense` writes an `ExpenseDraft`, which counts nowhere. Only a person's press of თანხმობა saves it, through `ExpenseDraftService` and the same `ExpenseService` as the form; no tool may call that service. The expense takes the draft's ID, so one draft is never two expenses, and a button carries the version it was shown with, so an old one saves nothing. What is shown is written from the stored draft, never by the model. Another kind of record the assistant may add follows the same way.
- **Every parameter of a tool that may be left out needs a default value**, or a call without it fails.
- **WhatsApp** is a second way into the same assistant: `WhatsAppWebhook` (Application) reads Meta's notifications and checks their signature, the controller only queues the messages, `WhatsAppReplies` (a background service) answers each once through `WhatsAppService`, which asks `IChatService.AskOnWhatsAppAsync` with `Prompts/whatsapp.md` added to the prompt, and `IWhatsAppSender` sends through Meta. Voice messages are downloaded through `IWhatsAppSender.DownloadAsync` and turned into text by `ISpeechToText` (ElevenLabs Scribe, `ElevenLabs:ApiKey`), each a paid call. Testing it never calls Meta or ElevenLabs: use `FakeWhatsAppSender` and `FakeSpeechToText`. A webhook message answered by the background service is a paid call, like a question in the app.

### Conventions

- **One type per file**, named after it. Namespaces match folders, except that every contract is in the flat `BuildMore.Application.Contracts`, in a folder named after its controller. Only `private` helper types may be nested. SA1402 and SA1649 are errors.
- **Contracts** end in `Response` (returned), `Request` (taken) or `Summary` (result of an action), never in `Dto`. Names are unique, because Swagger and the generated types use the bare name; `ContractsTests` checks that.
- **Records** have `init` properties, one per line, never a positional parameter list, and are built with object initializers. What must be set is `required`; `RecordsTests` checks the rest.
- **Controllers** are thin: call one service and return its result as `ActionResult<T>`, with a block body, an `Async` suffix, a one-sentence `<summary>` and one `<response code>` line per status.
- **Braces** around every body, in C# and TypeScript, even for one line. `dotnet build` warns (IDE0011), and `dotnet format style --diagnostics IDE0011` fixes them.
- **Comments:** no comments inside code. A type or method whose purpose its name cannot carry gets a short `<summary>` (or `/** */` in the frontend) that says why it is there.

### Frontend

A thin client: it shows and edits what the API returns. Sums, paid and remaining amounts come from the server; the only sums made here are the totals under a list that was filtered in the browser.

- `src/api/`: `schema.d.ts` is generated; `client.ts` has the client, the error type and short aliases of the generated types; every TanStack Query hook is in `hooks.ts`; `live.ts` listens for changes and refreshes what they touch. Pages and components never call `api` or `fetch` themselves.
- `src/pages/`: one `<Name>Page.tsx` per route; routes are in `main.tsx` and the menu in `navigation.ts`.
- `src/components/`: `ui.tsx` has the basic parts (`Button`, `Field`, `Modal`, `Drawer`, `Strip`, …), `inputs.tsx` the fields (`AmountInput` accepts sums like `12*35`, `DateInput` accepts `7.12`, `Suggest` offers what was typed before), `cells.tsx` the cells that are changed in place with Excel's keys. Use these before writing new ones.
- `src/text/`: `ka.ts` is the dictionary and its type, `en.ts` must have the same entries. No text is written in a component.
- What filters a list (search, period, tab, opened record) is in the address, so it can be linked, reloaded and left with the back button.
- Small deletions happen at once and offer "Undo" (`useRemove`); a deletion that takes other records with it asks first and says what goes (`ConfirmDelete`).

### Design

Jira's look, with everything that stays on the screen in the left menu and no top bar (phones get a slim one to open the menu): white pages, dark blue text (`ink`), hairlines (`line`) instead of shadows and floating cards, one blue (`brand`) for what can be pressed or is selected. Other colours only say a state: green is free or received, yellow is reserved or just changed, purple is barter, red is a deletion or a problem. **No gradients, no glow, no emoji, no decoration.** Titles are in sentence case, numbers line up (`num`), and figures come before charts. Charts use one hue per meaning (spent is blue, received is green), thin bars and a table view. The tokens are in `frontend/src/index.css`.

## Working conventions

- **Rider locks the WebAPI's DLLs** while the API runs from it: stop it before anything that builds the WebAPI, `dotnet ef` included, or build the test project instead.
- **API types:** after changing contracts, restart the API and run `npm --prefix frontend run gen:api`. Never edit `schema.d.ts` by hand.
- **No Prettier** or other formatters on the frontend.
- **Georgian first.** Write texts as people here say them, short and without exclamation marks; then the English one.
- **Commits** only when Luka asks.
