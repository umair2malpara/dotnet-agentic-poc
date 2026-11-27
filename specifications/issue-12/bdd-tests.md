# Issue #12 BDD Test Specification

**Status:** Approved
**Issue:** #12

## TC-001 - Initial customer grid page

**Given** 250 deterministic customers exist
**When** the user opens Customers
**Then** the grid requests page 1 with page size 10
**And** Name ascending is the default sort
**And** the grid shows 10 rows and the matching total 250

## TC-002 - Change customer page

**Given** the first customer page is visible
**When** the user moves to page 2
**Then** the API requests only page 2
**And** the grid replaces page 1 rows with page 2 rows
**And** the total remains accurate

## TC-003 - Change customer page size

**Given** the customer grid is visible
**When** the user selects 25 rows per page
**Then** the API requests page size 25
**And** the grid shows at most 25 matching rows

## TC-004 - Filter with Contains

**Given** customers include varied Name values
**When** the user filters Name using Contains and value `alex`
**Then** only case-insensitive matching rows are returned
**And** the filtered total matches the returned criteria

## TC-005 - Filter with Equals

**Given** customers have known Email values
**When** the user filters Email using Equals
**Then** only exact case-insensitive Email matches are returned

## TC-006 - Filter with text prefix and suffix

**Given** customers have varied text values
**When** the user applies Starts with or Ends with
**Then** only rows matching the selected text boundary are returned

## TC-007 - Combine filters with AND

**Given** multiple field filters are available
**When** the user activates filters on two fields
**Then** a row is returned only when it matches every filter
**And** the total represents the combined match set

## TC-008 - Clear one filter

**Given** multiple field filters are active
**When** the user clears only one criterion
**Then** the remaining criteria stay active
**And** the grid returns to page 1

## TC-009 - Trim and empty filters

**Given** a text filter is entered
**When** it contains surrounding whitespace
**Then** the whitespace is trimmed before querying
**And** an empty or whitespace-only value clears that filter

## TC-010 - Empty optional values do not match

**Given** an optional customer field is null for some records
**When** a non-empty filter is applied to that field
**Then** null values are not returned
**And** this applies to Contains, Not Contains, Equals, Not Equals, Starts with, and Ends with

## TC-011 - Sort every customer column

**Given** the grid is paged
**When** the user sorts any customer column ascending or descending
**Then** server results are sorted before pagination

## TC-012 - Reject invalid page input

**Given** the grid API is called directly
**When** page is zero or nonnumeric
**Then** the API returns HTTP 400 Validation Problem Details

## TC-013 - Reject invalid page size

**Given** the grid API is called directly
**When** pageSize is not 10, 25, or 50
**Then** the API returns HTTP 400

## TC-014 - Reject invalid field or operator

**Given** the grid API is called directly
**When** a field or operator is outside the allowlist
**Then** the API returns HTTP 400
**And** no dynamic property access occurs

## TC-015 - Clamp out-of-range page

**Given** a filter produces fewer pages than the requested page
**When** the client requests a valid integer page beyond the final page
**Then** the API clamps to the final valid page
**And** returns HTTP 200 with that page and accurate total

## TC-016 - Filter totals update

**Given** the unfiltered total is 250
**When** a filter leaves 37 matches
**Then** the grid reports 37 as the matching total
**And** pagination is calculated from 37 matches

## TC-017 - Clear all filters

**Given** filters are active
**When** all filters are cleared
**Then** the grid returns to the unfiltered set
**And** the total returns to 250 unless records have changed

## TC-018 - Optional field create

**Given** the user creates a customer
**When** optional fields are omitted or blank
**Then** the API stores and returns null values

## TC-019 - Optional field limits

**Given** the create or edit form is open
**When** an optional field exceeds its approved limit
**Then** frontend validation prevents a save
**And** API direct calls return HTTP 400

## TC-020 - Preserve required name and email

**Given** the create or edit form is open
**When** Name or Email is blank or invalid
**Then** the save remains disabled or the API rejects it
**And** existing #11 validation behavior is preserved

## TC-021 - Create expanded customer

**Given** a valid expanded profile is submitted
**When** Save succeeds
**Then** the customer is returned with all ten fields
**And** the existing success toast/navigation flow remains unchanged

## TC-022 - Edit expanded customer

**Given** one customer is selected
**When** Edit opens and fields are changed
**Then** Save updates all represented profile fields
**And** cancellation does not mutate the customer

## TC-023 - Preserve selection and delete behavior

**Given** one or more customers are selected
**When** the user confirms deletion
**Then** the existing atomic delete behavior runs
**And** selection, confirmation, toast, and list refresh behavior are preserved

## TC-024 - Grid horizontal and vertical scrolling

**Given** the customer grid is wider than the viewport
**When** the grid has more rows than the configured viewport
**Then** it scrolls horizontally and vertically in bounded regions
**And** headers, filters, paginator, selection, and keyboard controls remain usable

## TC-025 - Dashboard compatibility

**Given** the dashboard loads customer data
**When** it calls the customer API without grid parameters
**Then** the API returns the existing unpaged collection shape
**And** dashboard names, emails, counts, and visible fields remain unchanged

## TC-026 - Dashboard bounded record lists

**Given** the dashboard customer and product lists contain many records
**When** the dashboard is rendered
**Then** each record list has a fixed responsive maximum height
**And** a vertical scrollbar is available

## TC-027 - Deterministic 250 seed

**Given** a new repository is constructed
**When** the seed initializes
**Then** exactly 250 fictional customers exist
**And** the three existing sample records remain present
**And** IDs and data are repeatable

## TC-028 - Restart resets mutations

**Given** customers were added, changed, or deleted
**When** the API restarts
**Then** the repository recreates the same deterministic 250-record seed

## TC-029 - No full-grid download

**Given** server-side grid mode is active
**When** page/filter/sort state changes
**Then** the Angular grid requests a server page
**And** does not download and filter the complete 250-record dataset

## TC-030 - API documentation and traceability

**Given** the Issue #12 package is complete
**When** the customer API contract is reviewed
**Then** it documents optional fields, limits, paging, filtering, sorting, compatibility, and validation
**And** each approved requirement maps to implementation and test artifacts

## TC-031 - Filter with Not Contains

**Given** customers include varied Name values
**When** the user filters Name using Not Contains and value `alex`
**Then** rows containing `alex` case-insensitively are excluded
**And** null optional values do not match the non-empty query
## TC-032 - Filter with Not Equals

**Given** customers have known Name values
**When** the user filters Name using Not Equals and value `Alex`
**Then** only exact case-insensitive matches are excluded
**And** partial matches such as `Alex Morgan` remain
**And** null optional values do not match the non-empty query
