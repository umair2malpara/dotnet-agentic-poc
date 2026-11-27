namespace DotnetAgenticPoc.Domain.Models;

public sealed record CustomerFilter(
    CustomerFilterField Field,
    CustomerFilterOperator Operator,
    string Value);

public enum CustomerFilterField
{
    Name,
    Email,
    Phone,
    Company,
    JobTitle,
    AddressLine,
    City,
    StateOrProvince,
    PostalCode,
    Country
}

public enum CustomerFilterOperator
{
    Contains,
    NotContains,
    Equals,
    NotEquals,
    StartsWith,
    EndsWith
}

public sealed record CustomerGridQuery(
    int Page,
    int PageSize,
    CustomerFilterField? SortField,
    bool SortDescending,
    IReadOnlyCollection<CustomerFilter> Filters);

public sealed record PagedCustomerResult(
    IReadOnlyCollection<Customer> Items,
    int TotalCount,
    int Page,
    int PageSize);
