# SILVERMOON Platform: Product Specification

**Version:** 1.0, 7 December 2026
**Project:** Meskhi St 19 (საცხოვრებელი სახლი, მესხის ქ. 19)
**Owner:** შპს დ. გრუპი
**Status:** a working prototype exists (Node + React, live updates). This document defines the full product.

---

## 1. Purpose

SILVERMOON currently runs each building project from a single Excel workbook. That one file holds the apartments, sales, buyer payments, expenses, partner money, bank loans and planned costs. The workbook has known problems:

- Totals are broken (`#REF!`).
- Two sales sheets disagree on prices (N5 at 650 vs 800 $/m²).
- Lari and dollar amounts are mixed in the same columns.
- One item is spelled several ways ("ხელფსი", "ალმატურა").
- Payments have no dates.
- History is kept by copying the whole file ("-4", "-17").

The platform replaces the workbook with one shared system. In it:

1. **Every figure is calculated from records.** Nothing is typed as a total.
2. **Everyone sees the same data at the same moment**, on desktop and phone.
3. **Data can be entered where the money is spent**: on the building site, by chat, voice or photo.
4. **The system warns about problems** before they become losses: late buyers, unusual expenses, cash gaps.

### 1.1 Is "add, edit and delete everything" the point?

**No. Editing everything is the minimum, not the value.** Excel already lets you add, edit and delete any cell. The platform is worth paying for because of what it does with the records:

| Excel | Platform |
| --- | --- |
| You type a total, and it can be wrong | Totals are calculated and can't be wrong |
| Each sheet is a separate island | A payment updates the sale, the buyer's debt, the cash and the forecast at once |
| One person edits, others wait for the file | Everyone works at the same time and sees changes live |
| Data is entered later, from memory | The foreman records it on the spot by voice or photo |
| You notice problems when it's too late | The system flags late buyers, outliers and cash gaps |
| No history of who changed what | Every change is logged with who, when, the old value and the new value |
| Only the owner understands it | Each role sees a simple screen for its job |

So: full add/edit/delete in the interface is **required** (section 6 lists it per entity). The value comes from the **connections, calculations, automation and warnings** built on top (sections 7 to 10).

---

## 2. Users and roles

| Role | Who | Needs | Can see | Can do |
| --- | --- | --- | --- | --- |
| Owner | Gela | Know where the money is, decide | Everything | Everything, approvals, price changes, data reset |
| Partner | Datuchi | Know their money and share | Dashboard, own partner statement, project totals | View and comment |
| Accountant | Bookkeeper | Correct, complete records | All finances | Add, edit and delete expenses, payments and loans; export |
| Foreman | Site manager (ბრიგადირი) | Record spending fast | Own project's expenses and workers | Add expenses (Telegram, phone), mark attendance |
| Sales | Sales person | Sell apartments | Apartments, prices, buyers, deals | Reserve, create deals, record payments |
| Buyer (later) | Apartment buyer | Know what they owe | Own apartment, payments, construction photos | View, download receipts |

**Rule:** permissions apply on the server, not only in the interface.

---

## 3. Design principles

1. **Faster than Excel to enter.** Adding an expense must take fewer steps than typing a row in Excel.
2. **Every number is traceable.** Clicking any total shows the records behind it.
3. **Two currencies, natively.** Every amount keeps its original currency (₾ or $) and the exchange rate on its date.
4. **Nothing disappears silently.** Deletes are logged and can be undone for 30 days.
5. **Georgian first.** The interface, messages, exports and AI answers are in Georgian, with English as an option.
6. **Live by default.** Changes appear in every open window and phone within 1 second, with no refresh.
7. **A person confirms money.** Automation and AI suggest entries, and a person approves them.

---

## 4. Glossary

| Term | Meaning |
| --- | --- |
| Project | One building (for example, Meskhi St 19) |
| Unit | An apartment, commercial space or parking spot |
| Deal | The sale of one unit to one buyer |
| Payment | Money received from a buyer for a deal |
| Expense | Money spent on the project |
| Pending entry | An expense sent from the site and not yet approved |
| Entry (partner) | Money a partner put in (+) or took back (−) |
| Commitment | A large future cost that is planned or in progress |
| Receivable | Deal price minus payments received |
| Late buyer | A buyer who has paid less than 25% of the price (configurable), or who has a missed due date once schedules exist |

---

## 5. Data model

All records have `id`, `createdAt`, `createdBy`, `updatedAt` and `updatedBy`. Money is stored as decimal with a currency, never as a float.

### 5.1 Project
| Field | Type | Notes |
| --- | --- | --- |
| name | text | "მესხის ქ. 19" |
| address | text | |
| cadastralCode | text | 03.01.23.084 |
| company | text, tax ID | შპს დ. გრუპი, 405730847 |
| landPurchasedAt | date | 14.01.2025 |
| floors | number | 1 commercial + 5 residential |
| status | enum | planning, construction, sales, handover, closed |
| photo | file | |
| stages | list | name, status (done / now / next), date |

### 5.2 Unit
| Field | Type | Notes |
| --- | --- | --- |
| number | number | N1 to N47, unique within the project |
| type | enum | apartment, commercial, parking |
| floor | number | |
| area | decimal m² | |
| price | money ($) | for a sold unit, equals the deal price |
| pricePerM2 | calculated | price ÷ area |
| status | enum | free, reserved, sold, barter |
| cadastralCode | text | |
| floorPlan | file | PDF or image |
| priceHistory | list | old price, new price, date, who |

### 5.3 Deal
| Field | Type | Notes |
| --- | --- | --- |
| unit | reference | one active deal per unit |
| buyer | reference to Person | |
| type | enum | installments, full payment, mortgage, barter |
| price | money | |
| discount | money | optional |
| signedAt | date | |
| reservationExpiresAt | date | if reserved; the reservation is released automatically after it |
| schedule | list | due date, amount |
| payments | list of Payment | |
| contract | file | generated PDF |
| paid | calculated | sum of payments |
| remaining | calculated | price − paid |
| status | calculated | paid, installments, late |

### 5.4 Payment
| Field | Type | Notes |
| --- | --- | --- |
| deal | reference | |
| amount | money | |
| date | date | required for new payments; missing in imported Excel data |
| method | enum | bank transfer, cash, mortgage bank, card |
| receipt | file | optional |
| receivedBy | person | |

### 5.5 Expense
| Field | Type | Notes |
| --- | --- | --- |
| date | date | |
| name | text | item, normalized ("არმატურა Ф12") |
| supplier | reference or text | supplier or worker |
| category | enum | material, wages, utilities, equipment, services and fees, land |
| amount | money | |
| currency | enum | GEL, USD |
| rate | decimal | National Bank of Georgia rate on that date |
| construction | yes/no | construction vs non-construction (from the Excel columns) |
| paidBy | enum | partner name or company account |
| method | enum | cash, transfer, card |
| source | enum | manual, Excel import, Telegram voice, Telegram text, receipt photo |
| receipt | file | |
| note | text | for example "10000$ handed over at home" |

### 5.6 Pending entry (from the site)
| Field | Type | Notes |
| --- | --- | --- |
| text | text | original message or voice transcript |
| via | enum | Telegram voice, Telegram text, photo |
| from | person | |
| parsed | Expense draft | name, amount, currency, category, supplier |
| confidence | % | how sure the parser is |
| status | enum | waiting, approved, rejected |

### 5.7 Person / Supplier
Name, phone, personal or tax ID (encrypted), role (buyer, worker, supplier, partner), bank account, notes.

### 5.8 Partner and partner entry
- **Partner:** person, profit share %, planned interest.
- **Entry:** partner, label, amount (+ contribution / − payback), date, currency.

### 5.9 Loan
Bank, purpose, principal, currency, annual rate, term, schedule, payments made, interest paid.

### 5.10 Commitment (planned cost)
Name, amount, currency, supplier, planned month, status (planned / in progress / paid), linked expenses.

### 5.11 Activity log
Who, when, action (create / update / delete / approve), entity, old value, new value, message.

### 5.12 Relationships
```
Project 1─* Unit 1─0..1 Deal 1─* Payment
Deal *─1 Person (buyer)
Project 1─* Expense *─0..1 Person (supplier)
Project 1─* Commitment 1─* Expense (when paid)
Project 1─* Partner 1─* PartnerEntry
Project 1─* Loan 1─* LoanPayment
Every write ─> ActivityLog
```

---

## 6. Add, edit and delete: per entity

Every entity below can be fully managed from the interface. **Delete always asks for confirmation** and states what will be affected. Deleted records can be restored for 30 days from the activity log.

| Entity | Add | Edit | Delete | Where in the interface | Side effects |
| --- | --- | --- | --- | --- | --- |
| Project | ✓ | ✓ | archive only | Project switcher | — |
| Unit | ✓ | ✓ | ✓ (only if no deal) | Apartments: chessboard + detail panel | Totals, chessboard |
| Unit prices (bulk) | — | ✓ | — | Apartments → "Change prices" | Price history, free-unit value, forecast |
| Deal | ✓ | ✓ | ✓ | Sales table, unit panel | Unit becomes sold (or free on delete), receivables |
| Payment | ✓ | ✓ | ✓ | Sales → buyer panel, payment log | Deal status, receivables, cash |
| Payment schedule line | ✓ | ✓ | ✓ | Sales → buyer panel | Late detection, reminders |
| Expense | ✓ | ✓ | ✓ | Expenses table, quick add | Category totals, monthly chart, forecast |
| Pending entry | from bot | ✓ (correct) | reject | Expenses → top banner | Approving creates an expense |
| Supplier / worker | ✓ | ✓ | ✓ (if unused) | Suppliers (phase 2) | — |
| Partner | ✓ | ✓ | ✓ | Partners | Profit split |
| Partner entry | ✓ | ✓ | ✓ | Partner card ledger | Partner balance |
| Loan | ✓ | ✓ | ✓ | Partners → loans | Forecast, interest |
| Commitment | ✓ | ✓ | ✓ | Budget | Forecast |
| Document / file | ✓ | rename | ✓ | Any record | — |
| User and role | ✓ | ✓ | deactivate | Settings | Access |

### 6.1 Form rules
- **Validation:** required fields are checked on save, with a plain Georgian message next to the field ("შეავსე დასახელება და თანხა"). Amounts must be greater than 0.
- **Defaults:** today's date, the current project, ₾ for expenses and $ for sales.
- **Uniqueness:** unit numbers are unique, and each unit can have only one active deal. The server refuses duplicates with a message.
- **Conflicts:** if two people edit the same record, the later save wins, and the other person sees a live notice that it changed.
- **Keyboard:** Esc closes, Enter saves, and focus starts on the first field.

---

## 7. Modules and features

### 7.1 Dashboard (მიმოხილვა)
Opens directly on the key figures, with no header block.

- **Key figures:**
  - total sales, received from buyers, receivable
  - spent in ₾ and in $
  - free units (count, m², value)
- **Monthly expenses chart:** period filter (all, 2025, 2026), average line, and a click on a month shows its total.
- **Buyer debt:** paid vs remaining bar and the 5 largest debts.
- **Floor map:** units coloured by status; clicking one opens it in the chessboard.
- **Where the money went:** totals by category.
- **Needs attention:** pending approvals, late buyers, outlier expenses, monthly spikes. Each opens a detail window with an action.
- **Recent expenses and live log:** who changed what, as it happens.

### 7.2 Apartments (ბინები)
- **Summary:** sold, free, reserved, barter, average $/m².
- **Filters:** status, size band, floor.
- **Chessboard:** floors × units, coloured by status, with a paid-progress bar on each cell.
- **Detail panel:** area, price, $/m², buyer, cadastral code, payment progress, floor plan, contract PDF.
- **Bulk price change:** free units only, by floor, with a before/after preview.
- **Per-floor table:** units, sold, free, area, sales total, average $/m², value of what's left.

### 7.3 Sales and payments (გაყიდვები)
- **Tabs:** deals, payment log, reminders.
- **Deals table:** search, status filter (installments, late, paid, mortgage), sorting, pagination, total row.
- **Buyer panel:** payments received, remaining schedule, record a payment, send a reminder.
- **Reminders:** an SMS is drafted for every late buyer and sent after a person approves it.
- **Contract:** generated from a Georgian template with the buyer and unit data filled in.

### 7.4 Expenses (ხარჯები)
- **Pending entries from the site**, shown on top with approve, correct or reject.
- **Summary:** last month vs the month before, totals in ₾ and $, monthly average, number awaiting approval.
- **Filters:** search (name, supplier, note), category, month, currency, clear all.
- **Table:** flagged outliers, edit and delete on each row, pagination, filter total.
- **Side panels:** totals by category and the largest payees.
- **Receipt photo:** lines are read from the photo and approved before they're saved.

### 7.5 Partners and loans (პარტნიორები და სესხები)
- **Partner cards:** contributed, paid back, balance, ledger with edit and delete, planned interest.
- **Expected profit:** sales + value of free units − expenses − interest, split by partner share. A slider for the price of the remaining units updates it live.
- **Bank loans:** principal, interest paid, schedule.

### 7.6 Budget and cash flow (ბიუჯეტი)
- **12-month forecast**, money in vs money out:
  - In: buyer receivables spread over the year, plus sales of free units.
  - Out: the average of the last 6 months, plus large commitments and loan payments.
  - Three scenarios: base, buyers pay late, slow sales.
  - It warns which month cash drops lowest and suggests what to do.
- **Spending by category** and **large commitments** (add, edit, delete).

### 7.7 Assistant (ასისტენტი)
- **Questions in Georgian, answered from live data**, always with the source and a link to the records behind the answer.
- **Phase 1:** built-in questions (last month's spending, late buyers, units left, concrete and rebar, wages).
- **Phase 3:** a language model answers any question by querying the database, with the same rule of showing sources.
- **Weekly summary** every Monday at 09:00.

### 7.8 Data: import and export (მონაცემები)
- **Export:** any list as a CSV that opens in Excel with Georgian letters intact. Later also xlsx, PDF reports and the accountant's format (ORIS / FINA).
- **Import:** upload an Excel file, then:
  1. Match sheets to modules.
  2. Match columns to fields.
  3. Review problems: broken formulas, duplicates, spelling variants, missing dates, currencies written in text.
  4. Confirm.
  Each import can be undone for 30 days.
- **Reset to original data** (owner only, with confirmation).

### 7.9 Field app: Telegram bot and phone
- **Expenses from the site:**
  - Voice: "ფანერა 15 ფურცელი, 1500 ლარი, გელამ გადაიხადა" → parsed draft → pending entry.
  - Text messages and receipt photos work the same way.
- **Attendance:** which workers were on site today.
- **Questions:** for example "how much cash is left?", answered from the database.
- **Phone:** the whole web app works on a phone. The sidebar becomes a slide-out menu, windows become bottom sheets, and tables scroll sideways.

### 7.10 Global features
- **Top bar:** breadcrumb, search window (Ctrl K) for units, buyers and actions, quick "New" menu, bell with the activity log, live connection light, user selector.
- **Notifications:** a pop-up for the current user's own actions, and a "live" message for other people's changes.
- **Highlights:** changed rows flash for about 2 seconds.

---

## 8. Calculations and business rules

| Name | Rule |
| --- | --- |
| Paid (deal) | Sum of the deal's payments |
| Remaining | Price − paid, never below 0 |
| Deal status | Paid if remaining ≤ $5; late if paid < 25% of the price (until schedules exist, then a missed due date); otherwise installments |
| Receivable (total) | Sum of remaining over all deals |
| Spent in ₾ / in $ | Sum of expenses by currency, kept separate |
| Combined cost in $ | ₾ total ÷ that day's rate + $ total (prototype uses a fixed 2.70) |
| Outlier expense | Amount > max(₾20,000, 50 × the median for the same item name), with at least 4 records of that item |
| Monthly spike | Last month > 1.8 × the month before |
| Free-unit value | Sum of free-unit prices; a bulk price change sets price = area × new $/m² |
| Expected profit | Sales + free-unit value − combined cost − interest |
| Partner balance | Contributions − paybacks |
| Forecast month | In = receivables ÷ 12 × scenario factor + unit sales; Out = recent monthly average × factor + commitments ÷ 4 (first 4 months) + loan payments |
| Unit status on deal | Creating a deal marks the unit sold; deleting the deal makes it free again |
| Reservation | Released automatically when the reservation expires without a deposit |

---

## 9. Live updates

- **How it works:** every change is saved on the server, then broadcast to all connected clients. The prototype uses Server-Sent Events; production uses SignalR.
- **Speed:** changes appear in other windows within 1 second.
- **What each event carries:** what changed (collection, records), who did it, and a readable message.
- **Reconnecting:** after a dropped connection, the client reconnects automatically and reloads the current state.
- **What the user sees:** a "ცოცხალი" (live) indicator in the top bar, a notification for other people's changes, and a short highlight on the changed row.
- **Activity log:** the last 60 events are shown; the full history is kept in the database.

---

## 10. AI and automation

| Feature | Input | Output | Human step |
| --- | --- | --- | --- |
| Voice/text → expense | Telegram message | Expense draft with confidence | Approve or correct |
| Receipt photo | Image | Line items | Approve |
| Excel import mapping | Workbook | Sheet/column mapping, issue list | Review |
| Spelling normalization | Item names | One standard name per item | Automatic, can be undone |
| Questions in Georgian | Question | Answer, table, source link | — |
| Reminder drafting | Late buyer | SMS text | Approve before sending |
| Weekly summary | All data | Short report | — |
| Anomaly detection | Expenses, prices | Warnings | Review |

**Rules:**
- AI never saves money records by itself.
- Personal data (ID numbers, phones) is never sent to an AI model unless the task needs it.
- Every answer shows its source records.

---

## 11. Integrations (later phases)

| System | Use | Phase |
| --- | --- | --- |
| National Bank of Georgia exchange rate | Daily ₾/$ rate | 2 |
| Telegram Bot API | Field entry | 2 |
| SMS provider (Georgian) | Receipts, reminders | 2 |
| Bank statements (TBC, Bank of Georgia, ProCredit, Credo) | Import first; direct bank APIs where offered | 3 |
| RS.ge e-invoices and waybills (ზედნადები) | Supplier purchases, VAT | 4 |
| ORIS / FINA | Accountant export | 3 |
| Public Registry (NAPR) | Cadastral codes | 4 |

Access and API terms must be confirmed for each before it's promised to the client.

---

## 12. Non-functional requirements

| Area | Requirement |
| --- | --- |
| Security | Login by phone + one-time code; two-factor for owner and accountant; roles checked on the server; HTTPS |
| Personal data | Buyer ID and phone encrypted at rest and shown only to permitted roles |
| Audit | Every create, update, delete and approve logged with old and new values |
| Backup | Daily automatic backup, 30-day retention, tested restore; full data export at any time |
| Performance | Pages load in under 2 s on 4G; tables stay smooth with 50,000 expense records (server-side pagination) |
| Live updates | Changes reach other clients in under 1 s |
| Availability | 99.5% monthly |
| Responsive | Usable from a 360 px phone to a 1920 px desktop |
| Accessibility | Keyboard navigation, visible focus, labels on icon buttons, 4.5:1 text contrast, motion off when the device asks for reduced motion |
| Localization | Georgian interface; fonts with full Georgian support; dd.mm.yyyy dates; ₾ and $ formatting |
| Browsers | Latest Chrome, Edge, Safari, Firefox; Android and iOS |

---

## 13. Technology

| Layer | Prototype (now) | Production (target) |
| --- | --- | --- |
| Backend | Node.js + Express | ASP.NET Core (.NET), modular monolith |
| Live updates | Server-Sent Events | SignalR |
| Database | JSON file | PostgreSQL |
| Frontend | React + Vite | React + Vite (kept as is) |
| Files | — | S3-compatible storage |
| Background jobs | — | Hangfire (rates, reminders, imports, forecasts) |
| AI | Rule-based answers | LLM API + Georgian speech-to-text + receipt OCR, each behind its own service |
| Hosting | localhost | Azure App Service or a cloud VM, daily backups |

### 13.1 API (current shape, kept in production)
| Method | Path | Purpose |
| --- | --- | --- |
| GET | /api/state | All data for the project (split per module in production) |
| GET | /api/events | Live update stream |
| POST | /api/{collection} | Create |
| PUT | /api/{collection}/{id} | Update |
| DELETE | /api/{collection}/{id} | Delete |
| POST | /api/deals/{id}/payments | Record a payment |
| POST | /api/units/reprice | Bulk price change for free units |
| POST | /api/pending/{id}/approve | Approve a site entry → expense |
| POST | /api/reset | Restore original data (owner) |

Collections: units, deals, expenses, partners, entries, loans, commitments, pending.

---

## 14. Roadmap

| Phase | Scope | Done when |
| --- | --- | --- |
| **1. Replace the workbook** (done as prototype) | Apartments, sales, payments, expenses, partners, loans, budget, dashboard, live updates, export, Excel data imported | The owner stops opening the Excel file |
| **2. Real use** | Login and roles, PostgreSQL, payment dates and schedules, Telegram bot, exchange rates, audit log with undo, hosting | Foreman and accountant use it daily |
| **3. Plan and control** | Real forecast with schedules, suppliers and purchase orders, bank statement import, AI questions, weekly summary, accountant export | Monthly report comes from the system |
| **4. Buyers and growth** | Buyer portal, contracts, SMS, RS.ge, site cameras and safety (Tempo), multi-project and multi-company | A second project or developer uses it |

---

## 15. Acceptance criteria (Phase 2)

1. An expense added on a phone appears on the owner's dashboard within 1 second, with totals updated.
2. Every record type in section 6 can be added, edited and deleted from the interface, and deletes can be undone.
3. Each dashboard total equals the sum of the records it links to.
4. Imported Excel totals match the workbook: ₾3,431,232 and $945,469 in expenses, $1,601,123 in sales.
5. The foreman can't see sales or partner data; a partner can't edit anything.
6. Every change appears in the activity log with the user, the time and the old and new values.
7. The app works on a 390 px phone with no horizontal page scroll, except inside tables.

---

## 16. Open questions for the owner

1. The partner figures in Sheet3 (who contributed what, interest) need confirming; the columns had no headers.
2. Which N5 price is correct: 650 or 800 $/m²? The same question applies to N2.
3. Status of the 485.5 m² of commercial space on the ground floor.
4. Payment schedules for each buyer (amounts and due dates).
5. Is "late" < 25% paid, or a missed due date?
6. Real loan terms for ProCredit and Credo.
7. Who will enter data every day, and on which device?
8. Which exchange rate should be used for past entries: the day's rate or a fixed one?
