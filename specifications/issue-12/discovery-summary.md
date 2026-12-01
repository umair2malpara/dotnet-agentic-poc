# Issue #12 Requirement Discovery Summary

**Work Item:** #12 - Add server-side customer grid, field search, and expanded profiles
**Source:** GitHub Issue #12
**Status:** Approved

## Business Goal

Provide efficient customer management for a larger deterministic dataset while preserving the approved Issue #11 CRUD experience and dashboard behavior.

## Stakeholders

- Customer-management users
- Dashboard users
- API and frontend maintainers
- Human reviewers and approvers

## Problem Statement

The existing Customer grid and seed do not support server-side paging, filtering, sorting, or the expanded profile required for the larger customer dataset.

## Approved Decisions

- Eight new fields are optional.
- Omitted or blank optional values normalize to `null`.
- Approved optional-field limits:
  - Phone: 30
  - Company: 120
  - Job title: 120
  - Address line: 250
  - City: 100
  - State/province: 100
  - Postal code: 20
  - Country: 100
- Allowed page sizes are 10, 25, and 50.
- Text filters support Contains, Not Contains, Equals, Not Equals, Starts with, and Ends with.
- Non-empty filters do not match null optional values; Not Equals negates exact case-insensitive equality for non-null values.
- Server-side sorting is enabled for all ten customer columns.
- Name ascending is the default sort.
- PrimeNG `p-table` is proposed, pending package compatibility and license verification.
- Out-of-range valid page requests clamp to the last valid page.
- Grid/dashboard vertical heights use responsive CSS viewport bounds.
- The seed is exactly 250 deterministic fictional customers.
- Calls without grid query parameters preserve the dashboard-compatible customer collection response.

## Assumptions

- Existing Issue #11 create/edit/delete/dialog/toast/navigation behavior remains in scope and unchanged.
- Issue #2 pagination is coordinated into one consistent paged contract.
- No exact fictional seed values are required beyond deterministic repeatability.
- The dashboard remains limited to existing customer/product fields.

## Open Items

None after requirement discovery.
