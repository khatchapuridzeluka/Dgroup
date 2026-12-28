# How the workbook is read

The import (`src/SilverMoon.Application/Import/`) turns the company's workbook into records. It is the same code for the preview and the real import, and it saves nothing itself. Two rules hold for all of it:

1. **Nothing is guessed silently.** Whatever is corrected, moved or left out becomes a note with its cell, which the Excel page shows before the import.
2. **Every total of the workbook is checked.** It is either reached exactly or the difference is explained by name (`ImportChecks`).

Sheets are found by what is in them, because people rename and move them (`SheetFinder`). Sheets with only templates and zeros are skipped.

## What comes from where

| In the workbook | Here |
|---|---|
| `ანგარიში`, the journal: date, name, company, amount in one of four columns | Expenses, construction or other, in ₾ or $ |
| `ანგარიში`, remarks on the right such as "485ლ თორნიკე" | Who paid, or a note |
| `განშლა2`: "ბინა N1" with area, price, buyer, phone and up to ten payments | Apartments, sales and payments |
| `განშლა2`, below: commercial space and parking | Units, reservations |
| `განშლა2`, below and beside: utilities, VAT, the bank list | The bank, utilities and VAT of each sale |
| `განშლა2`, the sum with the collected utilities | A calculation |
| `Sheet1`, the shorter list of the same units | Buyers' full names, registered and mortgage, what each sale still has to bring to the bank, the target in Settings |
| `Sheet3`: partners and the bank, interest, planned costs | Partners and bank, budget |
| `Sheet2`: small sums | Calculations |

## The journal

- **Dates** are written once and count until the next one. They are typed by hand, so impossible ones ("29.02.2026", "15.16.08.2025") and ones out of order are read as the date that fits between their neighbours.
- **Amounts** written one row too high go to the row with the name. A row with two amounts becomes two expenses. A row without an amount comes in with 0, so that nothing is lost.
- **Spelling:** only plain typing mistakes are corrected (`Spelling`), so that a search finds all of it. Words the builders use are left alone.
- **Category:** guessed from the words of the name and company (`CategoryGuess`), and changed later with one click.

## Buyers' money among the expenses

The journal's "other" columns also hold money that buyers brought, written as "მე-3 სართული 71.6კვ" or with the buyer's name. It is not an expense, and the sales sheet already has the same amount, but without a date. So each such line is matched with a payment (`PaymentMatcher`) by its amount and by the floor, area or name in its text (`BuyerClues`), and the payment gets the line's date. Money brought in lari is compared at about the usual rate. A line that looks like a buyer's money but fits no payment would be listed for a person to check.

Payments whose date is nowhere in the workbook stay without one. They count in every total but not in the month chart until a date is entered.

## A newer workbook

Import it on the Excel page. It becomes a new project next to the old one; projects that exist are never changed by an import. When the new numbers are right, the old project can be deleted in its settings.
