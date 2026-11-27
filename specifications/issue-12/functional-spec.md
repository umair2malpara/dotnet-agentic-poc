# Issue #12 Functional Specification

**Status:** Approved
**Issue:** [#12 — Add server-side customer grid, field search, and expanded profiles](https://github.com/umair2malpara/dotnet-agentic-poc/issues/12)
**Source:** GitHub Issue #12
**Work item type:** Enhancement
**Priority:** Not specified
**Reporter / assignee:** umair2malpara / umair2malpara
**Discovery:** Complete
**Supersedes:** The Issue #11 requirement that the customer list has no search or pagination

## Business Objective

Expand customer management so users can efficiently browse and manage a 250-record customer dataset. Provide server-side pagination, filtering, sorting, and an expanded customer profile while preserving the existing customer CRUD and dashboard behavior approved in Issue #11.

## Problem Statement

The existing Customer page displays a two-column list backed by an unpaged customer collection, and the in-memory seed contains approximately 20 records. It cannot support server-side paging or per-field search and does not expose the additional customer profile data required for future management workflows.

## Functional Requirements

### FR-001 - Expand the customer profile

**Priority:** Must

Preserve `Name` and `Email` and add `Phone`, `Company`, `Job title`, `Address line`, `City`, `State/province`, `Postal code`, and `Country`.

**Acceptance criteria**

- All ten fields are represented in the customer entity, API contract, frontend model, create/edit forms, grid, and seed data.
- Name and Email remain required and retain their existing validation rules.
- The eight new fields are optional.
- Omitted or blank optional values are stored and returned as `null`.
- The frontend and API reject optional values exceeding these limits:
  - Phone: 30 characters
  - Company: 120 characters
  - Job title: 120 characters
  - Address line: 250 characters
  - City: 100 characters
  - State/province: 100 characters
  - Postal code: 20 characters
  - Country: 100 characters
- Existing clients and records with absent optional values remain compatible.

### FR-002 - Replace the customer list with a server-driven grid

**Priority:** Must

Use an accessible, responsive PrimeNG `p-table` when the package is verified as compatible and appropriately licensed. The grid must preserve Issue #11 selection and mutation behavior.

**Acceptance criteria**

- The grid is keyboard operable and exposes accessible column headers and filter controls.
- The first open loads page 1 with 10 rows.
- The grid displays the current page and the accurate matching-record total.
- Horizontal scrolling is available when columns exceed the viewport.
- Vertical scrolling is bounded by the responsive available grid height.
- Paginator, column headers, filters, selection controls, and scroll behavior remain usable.

### FR-003 - Support server-side pagination

**Priority:** Must

The customer grid requests only the current page and reports the total matching record count.

**Acceptance criteria**

- Initial page is 1.
- Default page size is 10.
- Page-size choices are 10, 25, and 50.
- Changing page or page size sends a grid query to the server.
- Filters and sorting are applied before pagination.
- A valid page beyond the last available page clamps to the last valid page and returns that page with HTTP 200.
- Invalid page or page-size values receive a clear HTTP 400 validation response.

### FR-004 - Support per-field server-side column filtering

**Priority:** Must

Allow independent filtering for every customer field.

**Acceptance criteria**

- Filters are opened from each grid column header and provide Contains, Not Contains, Equals, Not Equals, Starts with, and Ends with.
- Filtering is case-insensitive for text fields.
- Not Equals negates exact case-insensitive equality; partial values remain matches unless they are exactly equal.
- Surrounding whitespace in filter values is trimmed.
- Multiple field filters combine with AND.
- Clearing a field filter removes only that field criterion.
- A filter change resets to page 1.
- Empty/null field values do not match non-empty filter queries.
- Filtering is applied before pagination and total-count calculation.

### FR-005 - Support server-side sorting for all columns

**Priority:** Must

Support server-side sorting for all ten customer columns.

**Acceptance criteria**

- Every customer column exposes ascending/descending sorting controls in the column header.
- Name ascending is the default.
- Sorting is applied before pagination.
- Invalid sort fields or directions receive a clear HTTP 400 validation response.

### FR-006 - Validate grid queries

**Priority:** Must

Use a strongly typed query contract rather than arbitrary property expressions.

**Acceptance criteria**

- Page and page size are validated as integers within approved ranges.
- Field names must belong to the approved customer field allowlist.
- Operators must belong to the approved operator allowlist.
- Empty filter values are treated as clearing the criterion.
- Invalid input is not interpreted as dynamic property access or a dynamic query expression.
- API validation returns Problem Details or Validation Problem Details.

### FR-007 - Preserve Customer CRUD behavior

**Priority:** Must

Expanded customer profiles must integrate with the existing create, edit, delete, confirmation, toast, selection, cancellation, and navigation behavior.

**Acceptance criteria**

- Edit remains enabled only with exactly one selected customer.
- Delete remains enabled with at least one selected customer.
- Deletion requires accessible confirmation.
- Create/edit validates both required fields and optional field limits.
- Save, cancel, success toast, navigation choice, list refresh, and API-failure behavior continue to match Issue #11.
- Individual and bulk-delete API compatibility remains available.

### FR-008 - Seed exactly 250 deterministic customers

**Priority:** Must

Every fresh repository initialization or API restart contains exactly 250 repeatable fictional customers.

**Acceptance criteria**

- The three existing sample customers remain included.
- Customer IDs and profile values are repeatable across repository/API restarts.
- Data includes varied values for all eight new fields.
- Mutations reset after restart.
- Data remains in-memory and ephemeral.

### FR-009 - Preserve dashboard behavior

**Priority:** Must

Dashboard fields and summary behavior remain unchanged except for bounded record-list scrolling and accurate customer totals.

**Acceptance criteria**

- The dashboard retains its existing limited customer and product fields.
- Total customer count is derived from 250 after seed initialization.
- Customer and product record lists have fixed responsive maximum heights and vertical scrollbars.
- Calls without grid pagination/filter parameters retain the existing customer collection response shape.
- No grid-only behavior is visible on the dashboard.

### FR-010 - Update API documentation and traceability

**Priority:** Must

Document the expanded customer contract and keep Issue #11/Issue #12 requirements traceable.

**Acceptance criteria**

- Customer API documentation describes required/optional fields and validation limits.
- Paged response and filtering/sorting query parameters are documented.
- Existing no-grid-parameter behavior is documented.
- Issue #11 specifications identify the pagination/filter amendment as a superseding update.
- Issue #12 has a complete BDD and traceability package.

## User Journeys

### Normal Flow

1. The user opens Customers.
2. The grid requests page 1, size 10, with Name ascending.
3. The user changes page or page size.
4. The user filters and/or sorts columns.
5. The server returns the matching page and total.
6. The user creates, edits, or deletes customers as approved in Issue #11.

### Alternative Flow

- The user clears one filter and retains other filters.
- The user sorts any customer column.
- The user chooses another page size.
- The user cancels create/edit/delete.
- The user requests a valid page beyond the last page.

### Exception Flow

- Invalid query parameters return clear validation errors.
- API failure retains selection and displayed state.
- A deleted edit target reports not found.
- A save succeeds but list refresh fails; the UI communicates both outcomes.
- Filtered results become empty; the grid displays an accessible empty state and a zero total.

## Non-Functional Requirements

- **Performance:** Ordinary grid operations remain responsive; filtering, sorting, pagination, and total count execute server-side.
- **Security:** Validate all external inputs; keep demo endpoints unauthenticated; do not log customer payloads or secrets.
- **Availability:** No production availability SLA or deployment change.
- **Maintainability:** Reuse Issue #11 customer components, services, repository patterns, and responsive shell behavior.
- **Monitoring:** No additional metrics or alerting.
- **Logging:** Use structured logging only for meaningful failures; do not log secrets or customer profile payloads.
- **Scalability:** The in-memory 250-record limit is not a production scalability target.
- **Accessibility:** Target WCAG 2.2 AA for the grid, filters, paginator, selection, dialogs, notifications, and scrolling regions.

## Constraints

### Technical Constraints

- Use the existing .NET and Angular versions.
- PrimeNG `p-table` requires compatibility and license verification before implementation.
- Customer data remains in-memory.
- No breaking change to dashboard or individual customer endpoint consumers.

### Business Constraints

- The issue's fictional-data scope applies.
- Name and Email are required.
- Optional fields have the documented limits.
- Duplicate email addresses remain permitted.

### Operational Constraints

- A local restart resets mutations to deterministic seed data.
- No database, migration, authentication, deployment, or production-hosting change.

## Assumptions

- The first page sorted by Name ascending is a predictable default.
- Clamping out-of-range pages is preferable to an empty successful page.
- Dashboard consumers can continue using the no-query collection response.
- PrimeNG is acceptable if license and Angular compatibility are confirmed.

## Risks

- Package incompatibility could require retaining the existing grid implementation.
- API response branching could break consumers if response shapes are inconsistent.
- Optional values risk inconsistent null/blank representation if normalization is incomplete.
- Wide grids and bounded scrolling can obscure controls or focus if viewport behavior is incorrect.
- Large filter lists can create ambiguous UI/payload behavior without strict field allowlists.

## Out of Scope

- Persistent database storage or migrations
- Authentication or authorization
- Deployment
- Paid/enterprise grid features
- Production scalability targets
- Dashboard card-field changes
- Field uniqueness rules beyond existing behavior
