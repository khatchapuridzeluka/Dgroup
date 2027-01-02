# Features

What each page does and the rules behind its figures. Every total here comes from the records; none is typed or stored.

## Everywhere

- **Sign-in.** Every page except the privacy policy (`/privacy`, in Georgian and English, which Meta needs for the WhatsApp app) needs a Google account from the allowed list; anyone else sees why they cannot get in. The session is kept when the browser closes and lasts 30 days, renewed with every use, so signing in again is needed only after 30 days without opening the app. The menu at the bottom shows who is signed in and signs out; the history and the assistant record that name.
- **Adding.** "შექმნა" in the header or the key `C` opens one window for everything: an expense, a buyer's payment, a sale or reservation, or a unit. With "კიდევ ერთის დამატება" it stays open for the next one.
- **Changing in place.** A cell becomes a field with a click, `Enter`, `F2` or simply typing. `Enter` saves and goes down, `Tab` saves and goes on, `Escape` keeps the old value, the arrow keys walk from cell to cell.
- **Amounts** may be sums: `12*35+100`. Spaces, thousands separators and the comma of the Georgian keyboard are understood. **Dates** may be short: `7` is this month, `7.12` this year; the arrow keys move a day.
- **Deleting** happens at once and the message offers to undo it. A buyer with payments, a category and a project ask first and say what goes with them. Everything deleted can be brought back from the history.
- **Search** (`Ctrl+K`) finds pages, units by number, buyers by name or phone, expenses, and things to add.
- **Live.** A change appears in every open window without a refresh; its row is yellow for a moment and the others see who did what. Without a connection the header says so, nothing typed is lost, and it reconnects by itself.
- **Project logo.** The project menu in the header shows the project's logo when `frontend/public/project-logos/` has an SVG named after it, in lower case with other characters as `-` (`silvermoon.svg` for SILVERMOON), and otherwise its first letter.
- **Theme.** The user menu (the picture at the bottom left) offers three: ნათელი, the light Jira colours; ღამე, dark, black and silver like the SILVERMOON logo; and Silvermoon, gold on deep purple. Only the colours change, every text keeps at least 4.5:1 against its background, and the choice is kept in the browser and applied before the page draws.
- **Language.** Georgian, with English in the header. The choice is kept in the browser.
- **Phone.** Every page works at phone width; long tables become lists that open with a tap.

## Overview

The key figures first: what is sold, received and still to receive, what is spent in both currencies, and the free apartments. Each leads to its page.

- **Money per month:** spent and received side by side, in dollars at the rate of each day, per year or for everything, also as a table. A press on a month opens its expenses. Payments without a date cannot be in a month; the page says how many there are and leads to them.
- **Building:** every floor with its units as wide as their area. The bar at the bottom of a sold unit is the paid share.
- **Where the money went:** the largest categories; a press opens their expenses.

## Expenses

- **The first row** is always ready: name, `Enter`, next. The date stays, because people enter a whole day at once. The name field offers what was used before. The category is typed, here, in the table's cell and in the "შექმნა" window: the list shows every category of the project as soon as the field has the focus and narrows with each letter, and a name that is not in the list becomes a new category when the expense is saved (the window says so first). Picking a name used before also fills in its category. An expense saved without a category goes to სხვა, which is made the first time it is needed. A new project starts without categories; only the workbook import brings the workbook's own. The amount goes into the ₾ or the $ column, as in the workbook.
- **Paste from Excel:** rows copied from the journal, whole or only names and amounts. They are shown as they were understood before anything is saved. Rows that look like a buyer's money are not selected, because they belong to the sales, and rows without a name are named.
- **Several at once:** the category, the kind, the date, or delete.
- **Construction and other** are the two kinds of the workbook's columns.
- **Filters:** words or an amount, period, category, kind, currency. They are in the address, so a filtered list can be linked. The totals, the charts and the Excel download follow the filters.
- **Two views,** list and analytics (ანალიტიკა), with the same filters. Analytics shows the spending per month with its average, the running total, year against year, categories by month, the largest categories, companies and names, construction against other, and the largest single expenses, in ₾ or $. A press on a month, category or company filters the rest, and a second press takes it back; a press on a name or a category in a month opens the list.
- **"გამეორება"** (repeat) opens the same expense with today's date.

## Units

- **Status** comes from the deal: no deal is free, a sale is sold, a reservation is reserved, a barter is barter.
- **Price:** a free unit has a list price; a sold one shows the price of its deal. Dollars per square metre are calculated.
- **Analytics** (ანალიტიკა), per type of unit: what is received, still owed and possible from the free units; status and price per square metre by floor and by size; every unit as a dot by size and price; the largest debts. A press on a dot or a debt opens the unit.
- **New prices:** one price per square metre for all free units, for one type or one floor. The window shows how many change and the difference before it is done. Sold units never change.
- **Details** open beside the page: the unit, its buyer and every payment, all of which can be changed there.
- **Plan:** apartments and commercial spaces can have a picture of their plan in the details. The page shows a light WebP copy (at most 1600 px); a click enlarges it to the file as it was uploaded, which also opens in a new window at full resolution. Uploading again replaces it; the history records when. The pictures are kept in the database (`unit_plans`), so they are in its backups; the file stays exactly as uploaded, and the copy is made with SkiaSharp.

## Sales

- **Buyers:** search by name, phone or unit; who still owes and how much, the largest debt first when wanted. Price, name and phone are changed in place.
- **Paid and remaining** are the sum of the payments. A difference of up to $5 is a rounding difference, and the deal counts as paid.
- **Payments:** all of them, newest first, with a row to enter the next one for any buyer. "მხოლოდ თარიღის გარეშე" shows the imported payments that still need a date.
- **Analytics** (ანალიტიკა): money received per month, how many sales are paid how far, every debt with the buyer's last dated payment, progress to the bank target, and sales with and without a mortgage or registration. A press on a buyer opens the sale.
- **Bank:** what of each sale went through the bank and what still has to, against the target in Settings.
- **Utilities and VAT:** the fee each buyer pays and whether it is paid; the amounts the VAT is and is not paid on.

## Documents

- **Groups** are made, renamed and deleted by the people themselves ("ახალი ჯგუფი"), for example construction plans, contracts or permits. Deleting a group with documents asks first and says how many go with it; bringing the group back from the history brings them back too.
- **Uploading:** several files at once, with the button or by dropping them on the list, up to 50 MB each. PDF, pictures (PNG, JPEG, WebP, GIF, HEIC), Word, Excel, PowerPoint, OpenDocument, RTF, CSV, text, DWG and DXF drawings, ZIP, RAR and 7z are kept; anything else, web pages and SVG included, is refused with the file's name, so no uploaded file can run as a page.
- **Opening:** a press on the name opens PDFs, pictures and text in a new tab and downloads the rest under its own name; the arrow always downloads. The type comes from the extension, never from the browser, and files are sent with `nosniff`.
- **Changing:** the name, the group and, optionally, the unit. A linked document also shows in the unit's details.
- **Search** by words of the name finds documents in every group.
- **Deleting** happens at once and the message offers to undo it; history records every upload, change and deletion with the group's and unit's names.
- **Storage:** the names, groups and links are in the database; the files are kept on the server's disk (`Documents:Folder`, `/data/documents` on the VM, `data/documents` locally), each under its document's ID. They are not in the nightly database backup.

## History

Every change with who, when, the old and the new value, filtered by kind and action. Deleted records have a button that brings them back; it is refused when the place is taken, for example when the unit has a new buyer.

## Excel

- **Import:** the company's workbook becomes a new project. First the page shows what was found, every total of the workbook next to the total here, and everything that was corrected or left out with its cell. Nothing is saved before it is confirmed. [How the workbook is read](EXCEL.md).
- **Download:** the whole project as one workbook, or the filtered expenses.

## Settings

- The project's name, address, company and codes.
- **Dollar rate:** the National Bank's official rate, fetched once for each day that needs it. An expense is converted at the rate of its own day; amounts without a date at the newest one. The reserve rate in Settings is only used while no bank rate is known.
- **Categories:** name, colour and kind. A financing category (interest, money given to partners) is money spent but not a cost of the building. Deleting a category moves its expenses to another.

## Assistant (ასისტენტი)

- A chat beside the page, answered by Claude Sonnet. It reads the project through six tools, and can write down a new expense for somebody to agree to:
  - `query_expenses`: expenses filtered by period, category, company, words and kind, grouped by month, category, company, name or payer, or the largest single ones; `missing=amount` finds those written down without an amount. Every row comes ranked, with lari, dollars, both together at the rate of each day, and its share.
  - `query_cash_flow`: buyers' payments against expenses month by month, in dollars, with the difference, its rank and the running balance. Undated payments have no month, so they are given as a total.
  - `query_units`: units by type, state and floor, sorted by number, price, area or price per m², with the totals of each type; `missing=price|area` finds the gaps.
  - `query_sales`: deals by buyer and state, sorted by debt, paid, price, unit or unpaid VAT, with the totals, the bank, utility fees and VAT (the amounts it is due on); every payment when three deals or fewer match, and `missing=date` lists the payments without a date. No phone numbers.
  - `get_overview`: sales, spending and units at once.
  - `calculate`: exact arithmetic, so the model never works a number out itself.
- **Adding an expense.** "დამიმატე ხარჯი 3000 ლარი" makes a draft (`expense_drafts`), which counts nowhere.
  - The assistant asks for what the form requires and nobody said: the name and the amount. The currency is lari, the date today and the kind construction until somebody says otherwise.
  - The complete draft is shown with every field, the optional ones still empty, and the buttons `თანხმობა` and `წაშლა`. It is written from the stored draft, not by the model.
  - A correction ("არა, 3000") changes the same draft. The buttons under its older version then save nothing and show the newest one.
  - Only the button saves, never words or the model. The saved expense can be taken back with `გაუქმება`; the history shows both as "name (ასისტენტით)".
  - A category nobody has yet is added only after the assistant asked. Without one, the expense gets the category its name had last, or სხვა, as in the form.
  - A draft can be agreed to for 24 hours; after that the assistant has to show it again.
- Every number in an answer must come from a tool or from the question. Under the answer are the pages it is based on, opened with the same filters, and a note when the calculator was used. One answer may call tools at most 10 times.
- **Saved:** every conversation is in the database (`chat_conversations`, `chat_messages`), with who asked. Only its newest 20 messages are sent, so a long one does not cost more and more.
- **Cost:** every call is in `model_calls` with its model, tokens, duration and error. After `Anthropic:DailyQuestions` calls in a day (100) the assistant stops until midnight.
- **On WhatsApp.** The same assistant answers the allowed numbers on WhatsApp, in plain WhatsApp formatting, with the app's pages to open under the answer. Each person's questions are saved under their name, in one conversation until it has been quiet for 12 hours or they write `ახალი`. A voice message is turned into text (ElevenLabs Scribe, Georgian) and answered like a written one; the assistant is told it may contain misheard words. A photo or file gets a short reply that only text and voice are read; the daily limit counts WhatsApp questions too, but not pressed buttons.
