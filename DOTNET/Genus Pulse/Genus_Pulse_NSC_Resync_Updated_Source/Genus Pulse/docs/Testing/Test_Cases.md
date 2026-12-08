
# Genus Pulse – Test Cases

## A. NSC Repush to UBS

| ID | Scenario | Expected Result |
|---|---|---|
| UBS-001 | Search one consumer number | Matching records displayed |
| UBS-002 | Search multiple consumer numbers | All matching records displayed |
| UBS-003 | Search one meter number | Matching record displayed |
| UBS-004 | Search multiple meter numbers | All matching records displayed |
| UBS-005 | Invalid identifier | Validation error |
| UBS-006 | Empty identifier list | Validation error |
| UBS-007 | More than 200 identifiers | Request rejected |
| UBS-008 | No matching records | Empty result |
| UBS-009 | Repush one selected meter | UBS fields reset |
| UBS-010 | Repush multiple selected meters | All selected rows updated |
| UBS-011 | Audit verification | User and previous values recorded |
| UBS-012 | Read-only user executes repush | HTTP 403 |
| UBS-013 | Database failure | Transaction rolled back |

## B. Meter Inventory

| ID | Scenario | Expected Result |
|---|---|---|
| INV-001 | Search one meter | All related tables inspected |
| INV-002 | Search multiple meters | Results grouped by meter |
| INV-003 | Multiple meter readings | Correct count displayed |
| INV-004 | Multiple seal records | Correct count displayed |
| INV-005 | Old meter relationship | Old meter identified |
| INV-006 | Missing meter | Not eligible |
| INV-007 | SM-to-SM meter | Excluded |
| INV-008 | Select multiple eligible meters | Selection accepted |
| INV-009 | Execute inventory | Meter status updated |
| INV-010 | Delete related records | Correct affected counts |
| INV-011 | UAN shared by another installation | Service connection retained |
| INV-012 | Audit verification | Before/after state stored |
| INV-013 | Database error | All business changes rolled back |
| INV-014 | Read-only user executes | HTTP 403 |
| INV-015 | Duplicate concurrent execution | No duplicate destructive operation |
| INV-016 | Inspect and execute 1000 unique meters | Request is accepted |
| INV-017 | Submit 1001 unique meters | Request is rejected with the 1000-meter limit |
| INV-018 | Search returns eligible and restricted meters | They appear in separate lists and each list downloads as an Excel workbook |
| INV-019 | Database read timeout during inspection | User sees a friendly retry message |
| INV-020 | Database timeout during inventory operation | User is told to check audit/current status before retrying |

## C. Regression

- Login and JWT authentication.
- Existing NSC Resync to WFM.
- Meter Number Tracker.
- Consumer Search.
- User management.
- Role management.
- Existing dashboard.

## D. Shared Navigation and Project Name

| ID | Scenario | Expected Result |
|---|---|---|
| NAV-001 | Open the sidebar at a narrow viewport | Full navigation labels wrap; no label is truncated |
| NAV-002 | View inactive navigation links | Labels remain readable against the sidebar background |
| NAV-003 | Load the layout as a user with `metertracker:read` | The project name returned by `GET /api/assetpulse/project-name` appears beneath Genus Pulse |
| NAV-004 | Project-name API returns an empty value or fails | The sidebar displays `Project name unavailable` |
| NAV-005 | Load the layout without `metertracker:read` | The project-name API is not called and the default `MDMS Monitoring` subtitle remains |
| NAV-006 | Call the project-name API without `metertracker:read` | The backend denies the request |
| NAV-007 | Compare NSC menu actions | WFM resync and UBS repush use distinct, semantically appropriate icons |
| NAV-008 | View the sidebar at a short viewport height | Compact menu spacing preserves room for links; remaining links are reachable by scrolling |
| SYS-001 | Primary database responds to `SELECT 1` | `GET /api/system/health` returns HTTP 200 and the badge shows Live |
| SYS-002 | Primary database connection fails | Health endpoint returns HTTP 503 and the badge shows Offline |
| DBP-001 | Production login profile | Login requires an explicit project/environment selection and sends only the configured profile ID; successful JWT binds later database requests to that profile |
| DBP-002 | Local Development profile | Local is preselected only in Development when its default connection is configured; Production must not silently fall back to Local |
| DBP-003 | Admin connection grid | Administrator sees Default, Consumer, and MDMS status for the selected profile without hostnames or connection strings; missing and failed connections have distinct statuses |
| DBP-004 | Profile isolation | Two users authenticated to different profiles continue querying their own selected databases without affecting each other |
| SYS-003 | Call the health endpoint without authentication | The API denies the request |
| RPT-001 | Select all in the Exceptional Report, then change pages | All missing consumers remain selected across pages and are included in the bulk push |
| RPT-002 | Deselect all in the Exceptional Report | Selection is cleared across the complete result set |
