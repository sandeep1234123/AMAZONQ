# Jira Reporting Automation

## One-click refresh
1. Put the new Jira CSV export in `input/` (the newest `.csv` is used).
2. Double-click `jira_reporting.py` **or** `Run_Reports.bat`. No arguments are needed.
3. Open `outputs/`. **Everything is rebuilt together from that one CSV**, so all reports always agree.

Close the Excel/PowerPoint files in `outputs/` before running; a file that is open cannot be overwritten (the script tells you which one).

## What is refreshed (outputs/)
| File | Content |
|---|---|
| `JIRA_Status_Dynamic_Pivot_v3_Updated.xlsx` | Sheet **`Jira Input`** is filled from the CSV by column name; Dashboard, KPI %, Assignee, Ageing, Monthly, Pivot and Drill-down all recalculate. Opens on the Dashboard. |
| `Jira_Reporting_Tracker.xlsx` | Start Here, Dashboard, **Daily Productivity**, Employee Report Card, Pending Actions, Assignee Summary, Ageing, Email Drafts, data sheets, Mapping & QA |
| `Jira_Management_Synopsis.pptx`, `Jira_Pending_Actions.pptx` | Editable decks (the synopsis has a daily delivery & time-log slide) |
| `Management_Synopsis.md`, `Pending_Action_Report.md`, `Employee_Email_Drafts.md` | Text reports |

### How the `Jira Input` sheet is filled
The script reads the CSV header names and finds these 11 columns wherever they sit (case/punctuation ignored): Issue Type, Issue key, Summary, Assignee, Reporter, Priority, Status, Custom field (Application), Custom field (Package), Created, Custom field (Root Cause Category). Duplicate columns (Jira repeats custom fields) use the first non-blank value; `Created` is stored as a real date. Other CSV columns are not needed by the pivot formulas. The sheet keeps its own formatting, filters and banding. The workbook formulas read up to row 2000.

## Daily productivity (tracker, sheet `Daily Productivity`)
Per assignee, for a chosen date or range (yellow cells; default = the CSV snapshot date):
- **Done / Closed**: tickets whose Completed Date falls in the period.
- **Pending (end of period)**: assigned tickets created by the end date and not yet completed.
- **Completion %** = Done / (Done + Pending). Example: 10 done, 4 pending = 71%.
- **Hours logged** and **Efficiency** = hours / (8 standard hours x working days). The 8 hours, and the 75% / 110% flag thresholds, are editable inputs.
- **Time basis**: *Assigned tickets* (hours logged on the person's tickets, always available) or *Logged by author* (needs names, see below).
- `Assignee Daily Log` lists the same figures for every day with activity; Employee Report Card shows them for the selected employee.

Efficiency reflects logged time only. People who do not log work show 0%; it is not a performance rating.

**Completed Date** = Resolved date, else the `Done Date` custom field, else when the status category last changed (Mapping & QA shows how many of each).

## Status mapping (one rule for every report)
The pivot workbook's `Status Map` sheet is the single rule. Edit a yellow cell there and the next run applies it to the tracker, decks and reports too. Statuses new in a CSV are added automatically using Jira's own status category (marked in column D), so nothing shows as "Unmapped". Your edits are kept between runs.

## Worklog author names
The CSV identifies the person who logged time only by an ID. `input/Worklog_Authors.csv` holds ID to name pairs; the script keeps it complete and lists unknown IDs with a *hint* column (most common assignee on their tickets, **not verified**). Fill the `Person` column (use the same spelling as the Jira Assignee) to enable *Logged by author*. `JIRA_Worklog_Tracker*.xlsx` with a `Users` sheet is still read if present.

## Things kept between runs
Notes typed in Pending Actions (by Issue Key), SLA targets, pivot choices and Status Map edits in the pivot workbook, and author names. If the pivot workbook is ever damaged, `template/` holds a clean copy used automatically.

## Optional inputs / options
`input/Pending_Action_Inputs*.xlsx` (notes by Issue Key). Command line: `python jira_reporting.py file.csv --output-dir out --as-of 2026-10-30 --report-date 2026-11-02 --hours 8`.

## Method and limits
Age uses the latest Updated date as the snapshot reference (`--as-of` overrides). If the export is taken mid-day, that day's numbers are partial (the decks say so). Suggested actions are prompts. No performance ranking is generated. SLA targets remain unconfigured until provided.
