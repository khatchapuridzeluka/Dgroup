# data

Put the company's workbook (`.xlsx`) here. The first time the API starts with an empty database, it imports the first `.xlsx` file of this folder as a project (`Import:FirstWorkbook` in `appsettings.Development.json`). After that the file is not read again; a newer workbook is imported on the Excel page, as a new project.

Everything in this folder except this file is git-ignored, because the workbook has buyers' names and phone numbers.

`RealWorkbookTests` read the workbook from here too and are skipped without it.
