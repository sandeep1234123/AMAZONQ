# Meter Status Change to Inventory - Low-Level Design

## API contract

Base route: `/api/meter-inventory`  
Controller: `MeterInventoryController`  
Frontend: `frontend/src/pages/MeterInventoryPage.jsx`

All routes require authentication.

| Method and route | Permission | Purpose |
|---|---|---|
| `POST /search` | `meterinventory:read` | Inspect meters and related records |
| `POST /export/excel/{category}` | `meterinventory:read` | Export eligible or ineligible inspection rows |
| `POST /change-to-inventory` | `meterinventory:execute` | Execute the confirmed inventory operation |

Request body for search and execution:

```json
{
  "meterNumbers": ["12286994", "GE5000031"]
}
```

## Input validation and inspection

- Input is trimmed, de-duplicated, and must contain 1-1,000 identifiers.
- Each identifier is limited to 50 characters; control characters are rejected.
- Inspection results are grouped by meter and include eligibility, restriction
  reason, current status, related meter, consumer, and table-level counts/details.
- The inspection query has a 120-second command timeout.
- Related tables include `meterimage`, `metersealdetails`, `meterreading`,
  `oldmeterdetails`, `meterinstallation`, `initialmaster`,
  `initialmastersync`, `meterstatus`, `meter`, and `allocatedmeters`.

## Eligibility rules

The repository marks a meter eligible only when it has a current meter-master
status, is not SM-to-SM, and either has an installation record or has no
`oldmeterdetails` relationship indicating a missing installation.

The operation procedure remains the authority for per-meter changes and final
audit outcomes. The API requires the caller to submit the meter list again for
execution; the inspection response itself is not a transaction reservation.

## Execution and transaction flow

1. The handler normalizes and validates the meter identifiers and authenticated
   actor.
2. The repository opens a PostgreSQL connection and transaction.
3. It calls `assetpulse.sp_change_meters_to_inventory` with the meter array,
   actor, and request ID.
4. It reads `assetpulse.meter_inventory_audit` rows for that request.
5. On success it commits and returns processed, skipped, and failed totals.
6. On error it rolls back, attempts failure-audit inserts outside the rolled
   back transaction, then rethrows the original exception.

The procedure owns deletion/update ordering for dependent source records,
eligibility checks at execution time, and audit status. Refer to the SQL
procedure as the source of truth for exact table-level mutation behavior.

## Export behavior

The export endpoint accepts up to 1,000 validated rows, filters rows by the
requested `eligible` or `not-eligible` category, and returns XLSX. The
repository prefixes spreadsheet formula-like text values before writing cells.

## Main implementation components

| Layer | Component |
|---|---|
| UI | `MeterInventoryPage.jsx` |
| API | `MeterInventoryController` |
| Application | `MeterInventoryFeature.cs` |
| Persistence contract | `IMeterInventoryRepository` |
| Persistence | `MeterInventoryRepository` |
| Database procedure / audit | `assetpulse.sp_change_meters_to_inventory`, `assetpulse.meter_inventory_audit` |

The request follows controller -> MediatR handler -> repository for search and
execution. Excel export calls the repository directly from the controller.
