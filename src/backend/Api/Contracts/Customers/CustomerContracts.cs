namespace DotnetAgenticPoc.Api.Contracts.Customers;

public sealed record CustomerWriteRequest
{
    public required string Name { get; init; }

    public required string Email { get; init; }

    public string? Phone { get; init; }

    public string? Company { get; init; }

    public string? JobTitle { get; init; }

    public string? AddressLine { get; init; }

    public string? City { get; init; }

    public string? StateOrProvince { get; init; }

    public string? PostalCode { get; init; }

    public string? Country { get; init; }
}

public sealed record CustomerResponse(
    Guid Id,
    string Name,
    string Email,
    string? Phone,
    string? Company,
    string? JobTitle,
    string? AddressLine,
    string? City,
    string? StateOrProvince,
    string? PostalCode,
    string? Country);

public sealed record PagedCustomerResponse(
    IReadOnlyCollection<CustomerResponse> Items,
    int TotalCount,
    int Page,
    int PageSize);
