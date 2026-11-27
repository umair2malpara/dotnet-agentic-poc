namespace DotnetAgenticPoc.Domain.Models;

public sealed class Customer
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    public required string Email { get; set; }

    public string? Phone { get; set; }

    public string? Company { get; set; }

    public string? JobTitle { get; set; }

    public string? AddressLine { get; set; }

    public string? City { get; set; }

    public string? StateOrProvince { get; set; }

    public string? PostalCode { get; set; }

    public string? Country { get; set; }
}