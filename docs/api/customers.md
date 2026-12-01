# Customer API

The customer endpoints expose fictional, in-memory proof-of-concept data. The API is unauthenticated and is not intended for production exposure. Records, including changes made through the API, reset when the API restarts.

The frontend origin must be explicitly permitted by the API CORS configuration. In Development, the configured frontend origin is `http://localhost:4200`. CORS does not provide authentication or authorization.

All successful endpoints return the [shared API response contract](./responses.md). The resource representation below is nested under the envelope's `data` property.

## Customer representation

```json
{
  "id": "11111111-1111-4111-8111-111111111111",
  "name": "Alex Morgan",
  "email": "alex.morgan@example.test",
  "phone": "+1-555-0100",
  "company": "Example Labs",
  "jobTitle": "Product Analyst",
  "addressLine": "100 Fictional Avenue",
  "city": "Austin",
  "stateOrProvince": "Texas",
  "postalCode": "78701",
  "country": "United States"
}
```

Names and emails are trimmed before create/update. A name must contain a non-whitespace character. Email must match the API's email syntax validation. Duplicate email addresses are allowed.

The eight expanded profile fields are optional:

| Field | JSON property | Maximum length |
|---|---|---:|
| Phone | `phone` | 30 |
| Company | `company` | 120 |
| Job title | `jobTitle` | 120 |
| Address line | `addressLine` | 250 |
| City | `city` | 100 |
| State/province | `stateOrProvince` | 100 |
| Postal code | `postalCode` | 20 |
| Country | `country` | 100 |

Omitted or whitespace-only optional values are returned as `null`. Optional fields do not require a phone or postal-code format.

Create and update requests use the same customer fields except `id`; the API assigns IDs on create and uses the route ID on update. Responses use a separate read representation that includes `id`.

## Endpoints

| Method | Path | Success | Failure |
|---|---|---|---|
| `GET` | `/api/customers` | `200 OK`, wrapped customer collection | Problem Details |
| `GET` | `/api/customers/{id}` | `200 OK`, wrapped customer | `404 Not Found`, Problem Details |
| `POST` | `/api/customers` | `201 Created`, wrapped customer | `400 Bad Request`, Validation Problem Details |
| `PUT` | `/api/customers/{id}` | `200 OK`, `{ "data": null }` | `400 Bad Request`, Validation Problem Details; `404 Not Found`, Problem Details |
| `DELETE` | `/api/customers/{id}` | `200 OK`, `{ "data": null }` | `404 Not Found`, Problem Details |
| `POST` | `/api/customers/bulk-delete` | `200 OK`, `{ "data": null }` | `400 Bad Request` for an empty/invalid request; `404 Not Found` if any ID does not exist |

### Paged grid contract

`GET /api/customers` remains unpaged when no grid parameters are supplied. This preserves dashboard and existing-client collection behavior.

When grid parameters are supplied, the endpoint returns the matching page and total count:

```text
GET /api/customers?page=1&pageSize=10&sortField=name&sortDirection=asc&
  filterField=name&filterOperator=contains&filterValue=alex
```

The approved parameters are:

| Parameter | Rules |
|---|---|
| `page` | Integer, minimum 1; default 1 |
| `pageSize` | 10, 25, or 50; default 10 |
| `sortField` | Any customer grid field: `name`, `email`, `phone`, `company`, `jobTitle`, `addressLine`, `city`, `stateOrProvince`, `postalCode`, or `country`; default `name` |
| `sortDirection` | `asc` or `desc`; default `asc` |
| `filterField` | Repeated with the matching operator and value |
| `filterOperator` | `contains`, `notContains`, `equals`, `notEquals`, `startsWith`, or `endsWith` |
| `filterValue` | Trimmed query text |

Repeated filter triplets combine with AND. Text matching is case-insensitive. `notEquals` excludes only exact matches, so a partial value such as `Alex` does not exclude `Alex Morgan`. Null optional values do not match any non-empty filter, including negative operators. Empty or whitespace-only filter values clear that field criterion. Filtering occurs before pagination and total-count calculation.

Example paged response:

```json
{
  "data": {
    "items": [
      {
        "id": "11111111-1111-4111-8111-111111111111",
        "name": "Alex Morgan",
        "email": "alex.morgan@example.test",
        "phone": "+1-555-0100",
        "company": "Example Labs",
        "jobTitle": "Product Analyst",
        "addressLine": "100 Fictional Avenue",
        "city": "Austin",
        "stateOrProvince": "Texas",
        "postalCode": "78701",
        "country": "United States"
      }
    ],
    "totalCount": 250,
    "page": 1,
    "pageSize": 10
  }
}
```

Field names and operators are allowlisted. Invalid page, page-size, field, sort, or operator values return Validation Problem Details. A valid page beyond the final page clamps to the final page.

### Atomic bulk deletion

`POST /api/customers/bulk-delete` accepts one or more customer IDs:

```json
{
  "ids": [
    "11111111-1111-4111-8111-111111111111",
    "22222222-2222-4222-8222-222222222222"
  ]
}
```

IDs are deduplicated. If every distinct ID exists, all requested customers are removed and the API returns `200 OK` with `{ "data": null }`. If any ID is missing, none are removed and the API returns `404 Not Found` with a Problem Details response. Empty ID collections and malformed requests are rejected without mutation.

The in-memory repository synchronizes bulk deletion with other customer reads and mutations so a batch is not partially applied by concurrent API calls.
