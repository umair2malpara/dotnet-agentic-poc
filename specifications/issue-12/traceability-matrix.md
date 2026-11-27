# Issue #12 Traceability Matrix

**Status:** Approved
**Issue:** #12

| Requirement | Design / implementation component | Test case(s) |
|---|---|---|
| FR-001 — Expanded customer profile | Customer domain model; API write/read contracts; frontend customer model/forms; seed | TC-018, TC-019, TC-020, TC-021, TC-022, TC-027 |
| FR-002 — Server-driven accessible grid | PrimeNG `p-table`; Customer grid component/styles | TC-001, TC-024, TC-029 |
| FR-003 — Server-side pagination | Grid query contract; customer controller/service/repository; paginator | TC-001–TC-003, TC-015, TC-016 |
| FR-004 — Per-field filtering | Filter allowlist; fixed predicates; grid filter controls | TC-004–TC-010, TC-016, TC-017, TC-031, TC-032 |
| FR-005 — Server-side sorting for all columns | Sort allowlist; integrated column sort controls; repository ordering | TC-011 |
| FR-006 — Strongly typed validated queries | Query DTO; ASP.NET Core validation; field/operator allowlists | TC-012–TC-014 |
| FR-007 — Preserve CRUD behavior | Existing Issue #11 form/list/action/dialog/notification components | TC-020–TC-023 |
| FR-008 — Deterministic 250 seed | InMemoryCustomerRepository seed and seed tests | TC-027, TC-028 |
| FR-009 — Dashboard compatibility | Existing dashboard resource call; no-grid parameter compatibility; bounded list styles | TC-025, TC-026 |
| FR-010 — Documentation and traceability | Customer API documentation; Issue #11 amendment; Issue #12 specification package | TC-030 |
| NFR-001 — Accessibility | PrimeNG accessible APIs; semantic wrappers; selection/dialog/toast states | TC-024 |
| NFR-002 — Security | Input allowlists; typed binding; API validation; no secret payload logging | TC-012–TC-014, TC-019 |
| NFR-003 — In-memory maintainability | Existing repository/service layering; deterministic seed | TC-027, TC-028 |
| NFR-004 — Responsive performance | Paged server queries; bounded grid/dashboard scrolling | TC-001–TC-003, TC-024, TC-026, TC-029 |

Every functional requirement has at least one associated BDD test. Backend test coverage must additionally verify:

- Page boundaries at first, middle, last, and beyond-last pages
- Combined filters and individual filter clearing
- All text operators
- Invalid page, size, field, and operator values
- Optional-field length limits
- 250 deterministic records
- Backward-compatible unpaged GET behavior
- Existing dashboard/API and CRUD behavior
