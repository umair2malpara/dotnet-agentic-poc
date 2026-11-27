# Issue #12 Technical Specification

**Status:** Approved
**Issue:** #12
**Source:** GitHub Issue #12

## Architecture Overview

Extend the existing customer controller/service/repository chain and Customer feature service while preserving the unpaged dashboard contract. The grid owns lazy-load state and sends validated query parameters to the API. The API applies the field allowlist, filter predicates, sorting, page clamping, and total calculation before returning a paged envelope.
PrimeNG column filter menus and sort controls remain integrated inside the customer table headers.

No database or external service is introduced. Customer mutations remain process-local and reset to the deterministic 250-record seed.

## Solution Approach

### Backend

- Extend `Customer` with eight optional string properties and use API request/response DTOs for customer endpoints.
- Normalize optional values to `null` after trimming blank strings.
- Enforce optional field length limits during create/update.
- Extend the existing `GET /api/customers` endpoint.
- With no grid query parameters, preserve an unpaged collection response.
- With grid query parameters, return a strongly typed paged response containing `Items` and `TotalCount`.
- Validate all paging, sorting, and filter input before repository querying.
- Apply field allowlists and fixed predicates only; do not accept arbitrary property names or expressions.
- Apply filtering and sorting before pagination and total count calculation.
- Clamp requested pages above the final page to the final valid page.
- Extend the deterministic seed to exactly 250 customers.

### Frontend

- Verify PrimeNG package version compatibility and license before adding `primeng` or its styles.
- Replace the Issue #11 native table with `p-table`.
- Use strongly typed customer, filter, sort, query, and paged response contracts.
- Use lazy grid events to send one server query per page/filter/sort/page-size change.
- Reset the grid to page 1 on filter changes.
- Preserve existing selection and action-bar behavior.
- Expand reactive create/edit forms with optional fields and matching limits.
- Preserve dashboard no-query API calls and existing list rendering.
- Add responsive CSS viewport bounds and vertical scrolling to dashboard record lists.

## Existing Pattern Analysis

- Keep the existing controller → service → repository layering.
- Continue to use constructor injection and `ILogger<T>` for meaningful failures.
- Continue using DTOs where API contracts differ from domain models.
- Continue using the shared API response interceptor and typed Angular services.
- Continue reusing the Issue #11 action bar, confirmation dialog, notification service, and floating page bars.
- Continue using xUnit/Moq and Angular Vitest/Jasmine-compatible tests already configured.

## Architecture Compliance

- No new layering or repository abstraction is required.
- Filtering and paging belong in the customer service/repository boundary; HTTP concerns remain in the controller.
- Domain models are not exposed directly where create/write validation differs from read shape.
- Static field allowlists and fixed predicates prevent Liskov/SOLID erosion and arbitrary reflection.
- PrimeNG integration remains customer-feature-owned.
- API compatibility is preserved through conditional query behavior.

## Backend Impact Analysis

### Models

Expected additions to `src/backend/Domain/Models/Customer.cs`:

- `Phone`
- `Company`
- `JobTitle`
- `AddressLine`
- `City`
- `StateOrProvince`
- `PostalCode`
- `Country`

The properties are optional strings with API-null normalization. ID, Name, and Email remain unchanged.

### DTOs/contracts

Add or modify contracts for:

- Customer write request DTO
- Customer read response DTO
- Paged customer response
- Customer grid query
- Customer field filter

Customer write requests omit `id`; create assigns it and update uses the route ID. Read responses retain the existing `id`, `name`, and `email` values and add the optional fields. JSON property names remain camelCase through ASP.NET Core defaults.

### Controller

Modify `CustomersController.GetAll` to accept optional grid query parameters and:

- Return `IReadOnlyCollection<Customer>` when no grid parameters are supplied.
- Return `PagedCustomerResult` when a grid query is supplied.
- Validate all parameters.
- Return Validation Problem Details for invalid query or write input.
- Delegate filtering/sorting/paging to the customer service/repository operation.

Keep existing GET-by-ID, POST, PUT, individual DELETE, and bulk-delete routes unchanged except for expanded create/update validation.

### Service

Extend `ICustomerService` with a paged query operation. The service delegates validation and result construction to approved repository methods or uses an existing focused query abstraction if repository patterns justify it.

### Repository

Extend `ICustomerRepository` with a paged customer query operation. The repository:

- Applies field allowlists to fixed predicate branches.
- Applies text matching with invariant, case-insensitive semantics.
- Trims incoming filter values.
- Sorts any of the ten approved customer fields by ascending/descending direction.
- Calculates the matching total before pagination.
- Clamps the requested page to the final valid page.
- Returns the items and total count atomically under the existing synchronization boundary.
- Preserves the existing in-memory mutations and atomic bulk delete behavior.

The seed function is updated to generate exactly 250 customers. The first three seed records preserve the existing IDs and values. The remaining 247 records use repeatable IDs and varied profile values.

## Frontend Impact Analysis

### Components

Modify:

- `src/frontend/src/app/features/customers/customers.component.ts`
- `src/frontend/src/app/features/customers/customers.component.html`
- `src/frontend/src/app/features/customers/customers.component.scss`
- `src/frontend/src/app/features/customers/customer-form.component.ts`
- `src/frontend/src/app/features/customers/customer-form.component.html`
- `src/frontend/src/app/features/customers/customer-form.component.scss`
- Dashboard customer/product list components

The customer grid owns:

- `page`
- `pageSize`
- active filters
- sort field/direction
- total count
- loading/error/empty state
- selection state

Create/edit forms expose all ten fields and optional-field validation.

### Models

Extend `customer.model.ts` with optional fields and add types for:

- `CustomerFilterField`
- `CustomerFilterOperator`
- `CustomerFilter`
- `CustomerGridQuery`
- `PagedCustomerResult`

No `any` is used.

### Customer API service

Add a paged query method and preserve `getCustomers(options?)` for dashboard compatibility.

Possible GET contract:

```text
GET /api/customers
GET /api/customers?page=1&pageSize=10&
    sortField=name&sortDirection=asc&
    filterField=name&filterOperator=contains&filterValue=alex
```

Repeated filter triplets represent multiple active filters. The frontend sends each triplet consistently. A request containing grid parameters is interpreted as a paged query; a request without any grid parameters remains unpaged.

When an HTTP response is wrapped in the existing `{ "data": ... }` envelope, the response interceptor unwraps it before the service receives it.

### PrimeNG integration

The implementation adds PrimeNG only after:

- Angular compatibility is confirmed.
- Dependency license is accepted for this project.
- Package and CSS entry points align with Angular 22 configuration.
- Paid/enterprise features are not used.

If verification fails, the setup/spec handoff is treated as blocked rather than introducing an unapproved dependency.

### Dashboard

Dashboard calls continue to omit grid parameters. The existing customer list receives the unpaged collection and displays the existing name/email fields. The customer count is the collection length, and the dashboard's visible behavior remains unchanged.

## API Impact Analysis

### Existing endpoint

`GET /api/customers`

No grid parameters:

```json
{
  "data": [
    {
      "id": "...",
      "name": "Alex Morgan",
      "email": "alex.morgan@example.test",
      "phone": null,
      "company": null,
      "jobTitle": null,
      "addressLine": null,
      "city": null,
      "stateOrProvince": null,
      "postalCode": null,
      "country": null
    }
  ]
}
```

This preserves the existing dashboard/API collection shape while adding new nullable properties.

### Paged request

```text
page=1
pageSize=10
sortField=name
sortDirection=asc
filterField=name
filterOperator=contains
filterValue=alex
```

Each active filter contributes three repeated parameters. A filter with an empty value is omitted.

Allowed fields:

- `name`
- `email`
- `phone`
- `company`
- `jobTitle`
- `addressLine`
- `city`
- `stateOrProvince`
- `postalCode`
- `country`

Allowed text operators:

- `contains`
- `notContains`
- `equals`
- `notEquals`
- `startsWith`
- `endsWith`

Optional field filters use the text operators. Non-empty filters do not match null optional values. `notEquals` is exact, case-insensitive inequality for non-null values. No numeric/date fields are introduced.

Allowed page sizes: 10, 25, 50.

### Paged response

```json
{
  "data": {
    "items": [],
    "totalCount": 250,
    "page": 1,
    "pageSize": 10
  }
}
```

The response includes the effective/clamped page so a valid out-of-range request can synchronize UI state.

### Create/update contract

Existing Name and Email rules remain. Optional fields:

- Normalize whitespace-only values to `null`.
- Trim surrounding whitespace for nonblank values.
- Reject values over the documented limits.
- Do not require a phone format or postal-code format.
- Do not add uniqueness rules.

Existing individual and bulk-delete endpoints remain unchanged apart from expanded customer representation.

### Validation

- Page: integer greater than or equal to 1.
- Page size: one of 10, 25, 50.
- Sort field: any of the ten approved customer fields.
- Sort direction: ascending/descending.
- Filter field: one approved field.
- Filter operator: one of the six approved text operators.
- Filter triplets: repeated arrays must have matching field/operator/value counts.
- Optional values: length limits enforced.

## Database Impact

No database changes required.

## Dependency Analysis

### Internal dependencies

- Existing customer controller, service, repository
- Existing shared API interceptor
- Existing Customer feature action bar/dialog/notification behavior
- Existing dashboard resource services
- Existing Angular route and shell layout

### External dependencies

- PrimeNG `p-table`, pending compatibility and license verification

No other library or provider integration is required.

## Security Considerations

- The API allowlists field names and operators.
- User text is not passed to reflection or dynamic query APIs.
- Angular bindings escape customer data.
- API input is trimmed and length-validated.
- CORS and demo-only authentication remain unchanged.
- No customer payload or secret is logged.

## Performance Considerations

- Filtering, sorting, paging, and count calculation happen in the repository before the response is created.
- Angular does not download the full dataset for grid operations.
- The 250-row in-memory dataset needs no caching or indexes.
- Wide-grid rendering remains bounded by an appropriate viewport; virtualization is not required.

## Error Handling Strategy

- Invalid grid or create/update input returns HTTP 400 with Validation Problem Details.
- Unknown customer IDs remain HTTP 404.
- API read failures preserve the existing retryable grid error state.
- Delete failures retain selection and list state.
- Save success followed by refresh failure remains a distinct UI warning.
- Empty filtered results are a successful 200 with an empty `items` collection and total 0.

## Logging and Monitoring

Use existing `ILogger<T>` patterns for unexpected API failures. Do not log submitted customer values or query payloads. No metrics or alerting changes are required.

## File Change Plan

### Files to add

- `specifications/issue-12/functional-spec.md`
- `specifications/issue-12/technical-spec.md`
- `specifications/issue-12/bdd-tests.md`
- `specifications/issue-12/traceability-matrix.md`
- Paged customer request/response and filter contract files as required by existing backend patterns
- Customer write and read DTOs in `src/backend/Api/Contracts/Customers/CustomerContracts.cs`
- Additional Angular grid filter/model contract files only if an existing customer model file is not sufficiently focused

### Files to modify

- `src/backend/Domain/Models/Customer.cs`
- `src/backend/Api/Controllers/CustomersController.cs`
- `src/backend/Application/Services/ICustomerService.cs`
- `src/backend/Application/Services/CustomerService.cs`
- `src/backend/Application/Abstractions/Repositories/ICustomerRepository.cs`
- `src/backend/Infrastructure/Repositories/InMemoryCustomerRepository.cs`
- Backend customer controller/repository/service tests
- `src/frontend/src/app/core/models/customer.model.ts`
- `src/frontend/src/app/core/services/customer-api.service.ts`
- `src/frontend/src/app/core/services/customer-api.service.spec.ts`
- `src/frontend/src/app/features/customers/customers.component.ts/.html/.scss/.spec.ts`
- Customer form component and validators
- Dashboard customer/product list styles/components as needed for bounded scrolling
- Dashboard tests
- `docs/api/customers.md`
- Issue #11 functional, technical, and traceability specifications
- `README.md` if Customer capabilities are described

### Files to delete

No files are required to be deleted.

## Development Readiness Review

- Discovery is complete and no unresolved requirement decisions remain.
- The API compatibility strategy is defined.
- Field validation, sorting, filtering, paging, and clamping behavior are defined.
- BDD scenarios and traceability must accompany this technical specification.
- Package compatibility/license verification is an setup prerequisite for PrimeNG.
