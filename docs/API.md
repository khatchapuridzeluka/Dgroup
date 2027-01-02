# API

Every endpoint with what it does, as Swagger shows it at `http://localhost:5026/swagger`. The frontend calls the same paths under `/api`, which Vite forwards. Requests and answers are JSON; the shapes are in `src/BuildMore.Application/Contracts/`, in one folder per controller.

- **Sign-in:** every endpoint needs the session cookie that Google sign-in sets (`buildmore_session`), and answers 401 without it; only `/health` and the sign-in routes are open. The signed-in name is recorded with every change; the header `X-Client-Id` says from which window, so a window is not told about its own changes.
- **Errors** are problem details with a `code` from `ErrorCode`, for example `AmountRequired`; the frontend has a text for each.
- **Deleting** only marks a record; `POST /activity/restore` brings it back.
- **Live updates:** the SignalR hub `/live` sends `changed` with a `DataChange` after every save: which project and kinds of records, what, how many and by whom.


## Projects

| Method | Path | What it does |
|---|---|---|
| `GET` | `/projects` | Returns every project (building), oldest first. |
| `POST` | `/projects` | Adds an empty project with the usual expense categories. |
| `PUT` | `/projects/{id}` | Changes a project's details, its reserve exchange rate and its bank target. |
| `DELETE` | `/projects/{id}` | Deletes a project (it is only marked deleted and can be brought back with everything in it). |

## Overview

| Method | Path | What it does |
|---|---|---|
| `GET` | `/projects/{projectId}/dashboard` | Returns the project at a glance: sales, expenses and units in total, money in and out per month, and expenses per category. |

## Expenses

| Method | Path | What it does |
|---|---|---|
| `GET` | `/projects/{projectId}/expenses` | Returns one page of the project's expenses, filtered and sorted, with the totals of everything that matches. |
| `GET` | `/projects/{projectId}/expenses/summary` | Returns what the matching expenses add up to per month, category, supplier, name and kind, with the largest ones; takes the same filters as the list. |
| `GET` | `/projects/{projectId}/expenses/suggestions` | Returns the names, suppliers and payers used before, most used first, with the category each name was last saved with. |
| `POST` | `/projects/{projectId}/expenses` | Adds one expense. |
| `POST` | `/projects/{projectId}/expenses/paste` | Reads rows copied from the workbook as expenses and marks the ones that look like money from a buyer; saves nothing. |
| `POST` | `/projects/{projectId}/expenses/add-many` | Adds several expenses at once, all or none. |
| `POST` | `/projects/{projectId}/expenses/change-many` | Changes one or more fields of several expenses at once. |
| `POST` | `/projects/{projectId}/expenses/delete-many` | Deletes several expenses at once (they are only marked deleted and can be brought back). |
| `PUT` | `/expenses/{id}` | Changes an expense. |
| `DELETE` | `/expenses/{id}` | Deletes an expense (it is only marked deleted and can be brought back). |

## Expense categories

| Method | Path | What it does |
|---|---|---|
| `GET` | `/projects/{projectId}/expense-categories` | Returns the project's expense categories in order, with how many expenses each has. |
| `POST` | `/projects/{projectId}/expense-categories` | Adds an expense category after the existing ones. |
| `PUT` | `/expense-categories/{id}` | Changes a category's name, colour or kind; its expenses follow. |
| `DELETE` | `/expense-categories/{id}` | Deletes a category and moves its expenses to another one. |

## Documents

| Method | Path | What it does |
|---|---|---|
| `GET` | `/projects/{projectId}/document-groups` | Returns the project's document groups in the order they were made, with how many documents each has. |
| `POST` | `/projects/{projectId}/document-groups` | Adds a document group after the existing ones. |
| `PUT` | `/document-groups/{id}` | Renames a document group. |
| `DELETE` | `/document-groups/{id}` | Deletes a document group together with its documents; bringing it back from the history brings them back too. |
| `GET` | `/projects/{projectId}/documents` | Returns the project's documents, newest first, optionally of one group or one unit, or matching words in their name. |
| `POST` | `/projects/{projectId}/documents` | Uploads one file into a group, optionally for a unit; at most 50 MB, and only kinds of files the app keeps. |
| `PUT` | `/documents/{id}` | Changes a document's name, its group, or the unit it belongs to. |
| `DELETE` | `/documents/{id}` | Deletes a document; it can be brought back from the history, its file stays kept. |
| `GET` | `/documents/{id}/file` | Returns a document's file: PDFs, pictures and plain text open in the browser, other files and any with download are downloaded. |

## Units

| Method | Path | What it does |
|---|---|---|
| `GET` | `/projects/{projectId}/units` | Returns the project's apartments, commercial spaces and parking spots with their status, price and buyer, and totals per type and floor. |
| `GET` | `/projects/{projectId}/units/analytics` | Returns the units of one type by price, floor and size, and what they brought and still can bring. |
| `POST` | `/projects/{projectId}/units` | Adds a unit. |
| `POST` | `/projects/{projectId}/units/reprice` | Sets the list price of the free units of one type, or of one floor, from a price per square metre; with preview it only shows the result. |
| `PUT` | `/units/{id}` | Changes a unit. |
| `DELETE` | `/units/{id}` | Deletes a unit that has no deal (it is only marked deleted and can be brought back). |
| `GET` | `/units/{unitId}/plan?original=` | Returns the unit's plan picture: a WebP copy at most 1600 px on its longer side, or with `original=true` the file as it was uploaded. Cached by the browser for good; the unit's `planAt` goes into the address, so a new plan gets a new one. |
| `PUT` | `/units/{unitId}/plan` | Uploads the plan picture (PNG, JPEG or WebP, up to 25 MB; form field `file`), replacing the one it had, and returns the unit. |
| `DELETE` | `/units/{unitId}/plan` | Removes the plan picture and returns the unit. |

## Sales

| Method | Path | What it does |
|---|---|---|
| `GET` | `/projects/{projectId}/deals` | Returns the project's sales, reservations and barters with their payments, what is paid and left, and the totals. |
| `GET` | `/projects/{projectId}/deals/analytics` | Returns how the buyers pay: money received per month, how far the sales are paid, and mortgages and registrations apart. |
| `POST` | `/units/{unitId}/deals` | Sells, reserves or barters a free unit, with a first payment when there is one. |
| `PUT` | `/deals/{id}` | Changes a deal's buyer, price and other details. |
| `PUT` | `/deals/{id}/accounting` | Changes a deal's bank, utility and VAT figures. |
| `DELETE` | `/deals/{id}` | Deletes a deal with its payments; the unit is free again (it is only marked deleted and can be brought back). |

## Payments

| Method | Path | What it does |
|---|---|---|
| `POST` | `/deals/{dealId}/payments` | Adds a buyer's payment and returns the deal with its new totals. |
| `PUT` | `/payments/{id}` | Changes a payment and returns the deal with its new totals. |
| `DELETE` | `/payments/{id}` | Deletes a payment (it is only marked deleted and can be brought back). |

## History

| Method | Path | What it does |
|---|---|---|
| `GET` | `/projects/{projectId}/activity` | Returns one page of the project's history, newest first: who added, changed, deleted or brought back what, with the old and new values. |
| `POST` | `/activity/restore` | Brings deleted records back. |

## Import from Excel

| Method | Path | What it does |
|---|---|---|
| `POST` | `/import/preview` | Reads the company's workbook and returns what would be imported, with the workbook's totals next to it; saves nothing. |
| `POST` | `/import` | Imports the workbook as a new project; projects that exist already are not changed. |

## Export to Excel

| Method | Path | What it does |
|---|---|---|
| `GET` | `/projects/{projectId}/export` | Returns everything in the project as an Excel workbook: expenses, units, deals and payments. |
| `GET` | `/projects/{projectId}/export/expenses` | Returns the expenses that match the filters as an Excel workbook; takes the same filters as the list. |

## Assistant

| Method | Path | What it does |
|---|---|---|
| `GET` | `/projects/{projectId}/chats/{id}` | Returns a conversation with the assistant. |
| `POST` | `/projects/{projectId}/chats` | Asks the assistant and returns the conversation with its answer, the tools it used and the pages it is based on; a paid call of the language model. |
| `POST` | `/expense-drafts/{id}/confirm` | Saves an expense the assistant wrote down; takes the version that was on the screen, and agreeing again changes nothing. |
| `POST` | `/expense-drafts/{id}/discard` | Throws a draft away. |
| `POST` | `/expense-drafts/{id}/undo` | Takes a saved draft back by deleting its expense, which the history can bring back. |

## WhatsApp

Open to Meta only: both answer 404 while WhatsApp is not configured, and every message must carry Meta's signature.

| Method | Path | What it does |
|---|---|---|
| `GET` | `/whatsapp/webhook` | Answers Meta's check of the webhook address with `hub.challenge`, when `hub.verify_token` matches `WhatsApp:VerifyToken`; 403 otherwise. |
| `POST` | `/whatsapp/webhook` | Takes the messages Meta sends, checks the `X-Hub-Signature-256` signature against `WhatsApp:AppSecret` (401 when it is wrong) and queues them; the answers follow on WhatsApp. |

## Exchange rate

| Method | Path | What it does |
|---|---|---|
| `GET` | `/exchange-rates/latest` | Returns the newest official dollar rate of the National Bank; empty until the first one was received. |

## Sign-in

| Method | Path | What it does |
|---|---|---|
| `GET` | `/auth/login?returnUrl=` | Sends the browser to Google's sign-in page; after sign-in it returns to the given page of the app. Open. |
| `GET` | `/auth/me` | Returns the signed-in user: email, name and picture. |
| `POST` | `/auth/logout` | Signs the user out by deleting the session cookie. Open. |

Google returns to `/auth/signin-google`, which ASP.NET handles: it allows only the verified emails in `Auth:AllowedEmails`, and sends anyone else to `/sign-in?error=not-allowed`.

## Health

| Method | Path | What it does |
|---|---|---|
| `GET` | `/health` | Returns "ok" when the API is running. Does not check the database. Open. |
