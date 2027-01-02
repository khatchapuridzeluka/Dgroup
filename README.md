# BuildMore

**The company's Excel workbook as a shared web app.** Expenses, apartments, sales and payments: kept minimal for now and grown as it is tested, every total is calculated, and every open window shows a change at once.

> **Status:** first version. It covers what the workbook holds today: add, change, delete, totals and charts. The automation, alerts and AI of the [specification](docs/SPECIFICATION.md) are not started; see [What is left out](#what-is-left-out).

## What it does

One line per page; [docs/FEATURES.md](docs/FEATURES.md) has the detail.

| Page | What it does |
|---|---|
| **Overview** (მიმოხილვა) | Sales, received, still to receive, spent and free apartments; money in and out per month; the building floor by floor; where the money went; the latest expenses |
| **Expenses** (ხარჯები) | The journal as a sheet: the first row is always ready for the next expense, every cell is changed in place, rows can be pasted from Excel, several are changed or deleted at once; filters and totals; a second view with charts and analytics |
| **Units** (ბინები) | The building drawn with real proportions, or a list; prices, buyers, each apartment's plan picture, selling a free unit, new prices for all free units at once |
| **Sales** (გაყიდვები) | Buyers with what is paid and left, all payments, the bank, utilities and VAT |
| **Documents** (დოკუმენტები) | Groups the people make themselves, such as construction plans or contracts; files uploaded into them by button or by dropping, which open in the page (PDFs, pictures) or download; optionally linked to a unit, where they also show |
| **History** (ისტორია) | Who added, changed or deleted what, with old and new values; brings deleted records back |
| **Excel** (ექსელი) | Reads the company's workbook into a new project and shows first whether every total agrees; downloads the project as a workbook |
| **Settings** (პარამეტრები) | The project's details, the reserve dollar rate, the expense categories |
| **Assistant** (ასისტენტი) | A chat beside every page that answers questions about the project from its data, and writes down new expenses that are saved only when the person agrees; it never works a number out itself, and links the pages its answer is based on. The same assistant answers on WhatsApp, to the numbers allowed |

`Ctrl+K` searches everything, `C` adds something from any page, the interface is Georgian with English as an option, and the user menu switches between three colour themes: light, night and Silvermoon.

## Start it

You need the .NET 10 SDK, Node.js 22 or newer and Docker.

```bash
docker compose up -d                                              # Postgres 18 on 127.0.0.1:5433
dotnet run --project src/BuildMore.WebAPI --launch-profile http      # API on :5026, Swagger at /swagger
npm --prefix frontend install                                     # once
npm --prefix frontend run dev                                     # the app on http://localhost:5174
```

In Rider, open `BuildMore.sln`, add a Docker connection named `Docker` once (Settings, Build, Docker), run `Database`, then `BuildMore`, which starts the API and the website and opens the site.

The first start creates the tables and, when there is no project yet, imports the first `.xlsx` file in [`data/`](data/README.md), so the app opens with the real numbers. To start over, run `docker compose down -v` and start again.

Sign-in is with Google, and only the allowed accounts get in, locally too. Use a Web application OAuth client (gradewise's works) with `http://localhost:5174/api/auth/signin-google` as an authorized redirect URI, and put its values and your email in user-secrets, never in the repository. The assistant also needs an Anthropic API key; everything else works without it.

```bash
dotnet user-secrets set "Google:ClientId" "<client-id>" --project src/BuildMore.WebAPI
dotnet user-secrets set "Google:ClientSecret" "<client-secret>" --project src/BuildMore.WebAPI
dotnet user-secrets set "Auth:AllowedEmails:0" "<your Gmail>" --project src/BuildMore.WebAPI
dotnet user-secrets set "Anthropic:ApiKey" "<key>" --project src/BuildMore.WebAPI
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
| `src/BuildMore.Domain` | Records (`Expense`, `Unit`, `Deal`, `Payment`) and rules: rounding, the default categories and how a category is guessed |
| `src/BuildMore.Application` | Use cases, contracts and ports; `Import/` reads the workbook |
| `src/BuildMore.Infrastructure` | EF Core with Postgres, the history, reading and writing `.xlsx` files without a library |
| `src/BuildMore.WebAPI` | Controllers, error answers, the live hub, start-up |
| `tests/BuildMore.Tests` | xUnit v3: money rules, use cases with fakes, the import against a small made-up workbook and, when it is in `data/`, the real one |
| `frontend/` | React + Vite |
| `docs/` | [Features](docs/FEATURES.md), [API](docs/API.md), [how the workbook is read](docs/EXCEL.md), [specification](docs/SPECIFICATION.md) |

**Backend:** C# and ASP.NET Core on .NET 10, EF Core 10 with Npgsql, SignalR, the Anthropic SDK, Swashbuckle, Serilog, SkiaSharp (plan pictures), PostgreSQL 18.

**Frontend:** React 19, TypeScript, Vite, Tailwind CSS with the project's own components, TanStack Query, React Router, Recharts, lucide icons, the FiraGO typeface (bundled, nothing is loaded from the internet).

## Tests

```bash
dotnet test --project tests/BuildMore.Tests
npm --prefix frontend run build      # type check and production build
```

## Deployment

BuildMore runs on its own VM, Google Cloud's free-tier `e2-micro` (2 shared vCPUs, 1 GB of memory, a 2 GB swap file, Ubuntu 24.04) in `us-central1`, at `https://silvermoon.gradewise.ge`, with Docker Compose; everything is in `deploy/`:

| Service | Image | Role |
|---|---|---|
| `web` | `deploy/web.Dockerfile` | Caddy serving the built React app (falling back to `index.html` for its routes) and passing `/api/*`, the live connection included, to the API with the prefix stripped, as Vite does locally. The only public service: it listens on ports 80 and 443 and gets and renews the HTTPS certificate for `DOMAIN` itself, keeping it on the `caddy-data` volume. |
| `app` | `deploy/api.Dockerfile` | The API on port 8080, reachable only from `web`. Runs as a non-root user and keeps the sign-in keys and the documents' files (`/data/documents`) on the `app-data` volume, so sessions survive a restart. |
| `migrate` | same as `app` | Runs once before `app` with `--migrate`: applies pending migrations and exits. |
| `postgres` | `postgres:18` | The database, on the `postgres-data` volume, not published. |

Before the first deploy:

1. **DNS:** an `A` record for `silvermoon.gradewise.ge` pointing at the VM's IP address. The VM's address is ephemeral: it stays through restarts but changes if the VM is stopped, and then the record must change too.
2. **The VM:** ports 80 and 443 open (the console's "Allow HTTP/HTTPS traffic"), Docker installed and the VM user in the `docker` group.
3. **Google:** on the OAuth client, add `https://silvermoon.gradewise.ge/api/auth/signin-google` as an authorized redirect URI.
4. **On the VM:** `mkdir ~/BuildMore`, copy `deploy/.env.example` to `~/BuildMore/.env` and fill it in. If the repository is not under `khatchapuridzeluka`, add `IMAGE_PREFIX=ghcr.io/<owner>/buildmore`.

The deployed copy runs in Production: no Swagger, no automatic migrations or workbook import on start, and the configuration comes only from `.env`. It starts empty: import the workbook on the **ექსელი** page, or copy the local database:

```bash
docker exec buildmore-postgres pg_dump -U buildmore -Fc buildmore > buildmore.dump                    # on this computer
docker compose exec -T postgres pg_restore -U buildmore -d buildmore --clean --if-exists < buildmore.dump   # on the VM, in ~/BuildMore
```

### Backups

Every night at 03:00 Tbilisi time (cron at 23:00 UTC), `deploy/backup.sh` on the VM saves the whole database with `pg_dump` (custom format, plan pictures included) to `~/BuildMore/backups/buildmore-<date>.dump`, with its SHA-256 next to it, checks that the copy reads back, and keeps the newest 14 (`BACKUP_KEEP`). The documents' names and groups are in it, but not their files, which are on the `app-data` volume and are not backed up yet. CI copies the script, installs the cron line and makes one copy on every deploy; `backups/backup.log` shows each run.

The copies leave the VM through `deploy/pull-backups.ps1` on the Windows computer: over SSH with the deploy key it fetches the copies it does not have yet, checks each SHA-256, keeps the newest 60 and logs each run to `pull.log`. They go to `OneDrive\Backups\BuildMore` (so OneDrive also holds them), or `~\Backups\BuildMore` without OneDrive. The copies hold buyers' names and phone numbers: keep them in a personal folder, never in the repository. Once, from the repository folder, to fetch every day at 12:00 (or as soon as the computer is on again):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File deploy\pull-backups.ps1 -Register
```

Restoring a night, on the VM or on a new one with the stack running (it replaces everything in the database):

```bash
scp -i $HOME\dgroup_deploy_key "$env:OneDrive\Backups\BuildMore\buildmore-2026-12-28.dump" <user>@<VM>:BuildMore/backups/   # on the computer, if the VM lacks it
docker compose exec -T postgres pg_restore -U buildmore -d buildmore --clean --if-exists < backups/buildmore-2026-12-28.dump  # on the VM, in ~/BuildMore
docker compose restart app
```

### WhatsApp

The assistant also answers on WhatsApp, through Meta's WhatsApp Business Platform. Meta sends each message to `https://silvermoon.gradewise.ge/api/whatsapp/webhook`; the API checks Meta's signature, answers at once and queues the message; a background worker answers it with the same assistant and tools, as the person in `WhatsApp:Contacts`, and sends the answer back with links to the app. A number keeps one conversation until it has been quiet for 12 hours, or until it writes `ახალი`. A voice message is downloaded from Meta, turned into text by ElevenLabs Scribe (Georgian) and answered like a written question; the recording itself is not kept. Without `ELEVENLABS_API_KEY` the bot asks for a written question instead. Photos and other files are not read. An expense somebody asks to add comes back as a message with the buttons `თანხმობა` and `წაშლა`; a pressed button goes straight to the app, without a call of the language model.

Setting it up, in test mode (free, no business verification, up to 5 numbers):

1. At developers.facebook.com, create an app of type **Business** and add **WhatsApp**. Meta gives it a test number.
2. **WhatsApp → API Setup:** under **To**, add and confirm every number that will write to the bot. Note the **Phone number ID**.
3. **A permanent token:** in Meta Business settings, create a system user, give it the app with full control, and generate a token with `whatsapp_business_messaging` and `whatsapp_business_management`. The token on the API Setup page expires after a day.
4. **App settings → Basic:** note the **App secret**.
5. Fill in the `WHATSAPP_*` lines of `.env` on the VM (the verify token is any text you make up), and `ELEVENLABS_API_KEY` for voice messages, then run `docker compose pull && docker compose up -d` in `~/BuildMore` (without `pull`, Compose may start an older `latest` image).
6. **WhatsApp → Configuration → Webhook:** callback URL `https://silvermoon.gradewise.ge/api/whatsapp/webhook`, the same verify token, **Verify and save**; then subscribe to the **messages** field.
7. **Connect the WhatsApp account to the app**, which Meta does not always do itself (`subscribed_apps` then lists only Meta's own test app): on the VM, in `~/BuildMore`, `set -a && . ./.env && set +a`, then `curl -X POST "https://graph.facebook.com/v23.0/<WhatsApp account ID>/subscribed_apps" -H "Authorization: Bearer $WHATSAPP_ACCESS_TOKEN"`.
8. **Publish** the app (it needs the privacy policy URL `https://silvermoon.gradewise.ge/privacy`): an unpublished app gets only the dashboard's test events, no real messages.

### Continuous deployment

`.github/workflows/ci.yml` runs on every push and pull request to `master`:

| Job | What it does |
|---|---|
| Backend tests | `dotnet test` on Ubuntu. No test calls a paid model. |
| Frontend build | `npm ci`, the type check and production build, then `caddy validate` on `deploy/Caddyfile`. |
| Build and push images | Push to `master` only, after both checks pass: builds `deploy/api.Dockerfile` and `deploy/web.Dockerfile` and pushes them to GitHub's registry as `ghcr.io/<owner>/buildmore-api` and `-web`, tagged `latest` and with the commit. |
| Deploy to the VM | Only when the repository has the `VM_HOST` secret (without it the deploy shows as skipped). Over SSH: checks that `.env` exists (moving `~/SilverMoon`, the folder of the app's earlier name, to `~/BuildMore` once, after stopping its containers), copies `deploy/docker-compose.yml` into `~/BuildMore`, logs in to the registry with the run's short-lived token, pulls the images tagged with the commit, runs `docker compose up -d` (the `migrate` service applies new migrations first) and logs out; then copies `deploy/backup.sh`, schedules it nightly and makes one backup (see Backups). The VM needs no copy of the repository. |

One-time setup:

1. **Repository secrets** (GitHub → Settings → Secrets and variables → Actions): `VM_SSH_KEY` (the deploy key's private key), `VM_HOST` (the VM's IP address; without it the deploy is skipped), `VM_USER` (the VM user, in the `docker` group) and, optionally, `VM_HOST_KEY` (the VM's SSH host key; it changes with a new VM, so update or delete it then). If the folder on the VM is not `~/BuildMore`, set the variable `VM_APP_DIR`.
2. **An environment** named `production` (Settings → Environments), where a required reviewer can be added to approve each deploy.

## Data and privacy

- On WhatsApp, the questions and answers, with the numbers and names they mention, also pass through Meta's servers, and voice messages through ElevenLabs. Only the numbers in `WhatsApp:Contacts` get an answer; messages from any other number are ignored and only logged by their last three digits.
- The assistant sends Anthropic what people write in the chat, the project's name and the date, and what its tools read: totals, expenses with their payers, units, and buyers' names with their payments. Phone numbers are never sent. The tools only read, except that they can write down an expense as a draft, which a person has to agree to.
- The workbook has buyers' names and phone numbers. Everything in `data/` except its README is git-ignored; keep it that way.
- **Sign-in:** every page and endpoint needs a Google account from `Auth:AllowedEmails`; only `/health`, the sign-in routes, the WhatsApp webhook and the privacy policy page `/privacy` are open. The history and the assistant record the signed-in name. There are no roles yet: everyone allowed can change everything.
- The deployed database and the documents' files live only on the VM, in Docker volumes. Secrets live only in user-secrets locally and in `.env` on the VM; CI never sees them.
- The database password in `appsettings.Development.json` and `docker-compose.yml` is for local development only.

## What is left out

From the [specification](docs/SPECIFICATION.md), on purpose, for later: roles, the Telegram bot and receipt photos, alerts about late buyers, payment schedules, contracts and receipts as PDF and the cash-flow forecast.
