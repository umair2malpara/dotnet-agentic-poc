# Issue #17 BDD Test Specification

**Status:** Agent-approved for this automated run
**Issue:** #17

## TC-001 - First page-number interaction loads selected page

**Given** the Customers grid is on page 1<br />
**When** the user selects a different page number for the first time<br />
**Then** `getPagedCustomers` receives the selected page<br />
**And** the grid renders the records returned for that page

## TC-002 - First Next interaction loads page 2

**Given** the Customers grid is on page 1<br />
**When** the user activates Next for the first time<br />
**Then** `getPagedCustomers` receives page 2 with the current page size<br />
**And** the grid renders page 2 records

## TC-003 - First pagination interaction works after route re-entry

**Given** the user leaves Customers for Dashboard and returns to Customers<br />
**When** the user clicks a page number or activates Next for the first time after return<br />
**Then** `getPagedCustomers` receives the selected page or page 2 respectively<br />
**And** the returned records are displayed

## TC-004 - Subsequent pagination remains functional

**Given** the first pagination interaction completed successfully<br />
**When** the user selects another page or changes page size<br />
**Then** the corresponding page request is sent<br />
**And** the returned records replace the prior page

## TC-005 - Pagination failure preserves existing error behavior

**Given** the Customers grid receives a failed request after a pagination interaction<br />
**When** the API returns an error<br />
**Then** the existing inline error state is displayed<br />
**And** no customer data from the failed request is presented as success

## TC-006 - Existing pagination-adjacent behavior remains unchanged

**Given** the Customers grid is initialized successfully<br />
**When** sorting, filtering, page-size selection, selection, or retry behavior is exercised<br />
**Then** its existing behavior remains functional<br />
**And** pagination requests continue to use the correct page and page size

## TC-007 - No duplicate request is introduced for one unchanged lazy-load state

**Given** the same lazy-load pagination state is emitted more than once without a user-visible state change<br />
**When** the duplicate event is processed<br />
**Then** it does not create an unnecessary redundant customer read

## Validation

Run focused Vitest tests for `CustomersComponent`, followed by the repository frontend test suite and frontend build.
