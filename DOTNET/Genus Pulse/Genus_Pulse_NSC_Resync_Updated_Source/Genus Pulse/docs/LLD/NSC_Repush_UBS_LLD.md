# NSC Resynchronization and UBS Repush - Low-Level Design

The similarly named workflows are separate features backed by different
source tables, request contracts, permissions, and audit tables.

## 1. NSC WFM resynchronization

Controller: `NscResyncController`  
Frontend: `frontend/src/pages/NscResyncPage.jsx`

| Method and route | Permission | Purpose |
|---|---|---|
| `POST /api/nsc-resync/search` | `nsc:resync:read` | Search NSC applications |
| `POST /api/nsc-resync/repush` | `nsc:resync:execute` | Mark matching applications for resync |

Request:

```json
{
  "applicationIds": ["1201130001587"]
}
```

The handler trims and de-duplicates identifiers, requires 1-200 values, limits
each value to 30 characters, and rejects control characters. The repository
searches and updates `public.newserviceconnection`.

Repush sets `syncrequired = TRUE`, clears `syncremarks` and `syncdate`, resets
`syncattemptcount` to zero, then inserts an
`assetpulse.nsc_wfm_resync_audit` row for each updated application in the same
transaction. The transaction commits as a unit or rolls back on error.

This operation marks records for downstream processing. No WFM worker or
delivery transport is established by this repository, so a successful API
response does not confirm WFM delivery.

## 2. UBS repush

Controller: `NscUbsController`  
Frontend: `frontend/src/pages/NscUbsPage.jsx`

| Method and route | Permission | Purpose |
|---|---|---|
| `POST /api/nsc-ubs/search` | `nsc:ubs:read` | Search by consumer or meter number |
| `POST /api/nsc-ubs/repush` | `nsc:ubs:execute` | Reset UBS sync state for matches |

Request:

```json
{
  "values": ["GE5000031"],
  "searchType": "METER"
}
```

`searchType` is either `CONSUMER` or `METER`. Inputs are trimmed and
de-duplicated; 1-200 values are accepted, each up to 50 characters. Search uses
one of two predefined parameterized queries against `public.meterinstallation`.

Repush locks and captures matching rows, then updates only rows matching the
selected search key:

```sql
SET ubssyncremarks = NULL,
    ubssyncrequired = TRUE,
    ubssyncdate = NULL
```

The repository inserts before/after state and operation metadata into
`assetpulse.nsc_ubs_repush_audit` in the same transaction. On failure, it
rolls back and attempts failure-audit inserts separately before rethrowing the
original exception.

## 3. Request flow and boundaries

```text
React page -> Axios client -> authorized controller
-> MediatR query/command -> feature handler and input rules
-> repository -> PostgreSQL source update + assetpulse audit
```

The browser does not access PostgreSQL. NSC WFM and UBS have distinct
permissions and audit records. Neither flow should be documented as completed
external delivery without evidence from the downstream integration owner.
