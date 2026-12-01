using System.Text.RegularExpressions;
using DotnetAgenticPoc.Api.Contracts;
using DotnetAgenticPoc.Api.Contracts.Customers;
using DotnetAgenticPoc.Application.Services;
using DotnetAgenticPoc.Domain.Models;
using Microsoft.AspNetCore.Mvc;

namespace DotnetAgenticPoc.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CustomersController(
    ICustomerService customerService) : ControllerBase
{
    private static readonly Regex EmailRegex = new(
        @"^(?=.{1,254}$)(?=.{1,64}@)[a-zA-Z0-9!#$%&'*+/=?^_`{|}~-]+(?:\.[a-zA-Z0-9!#$%&'*+/=?^_`{|}~-]+)*@(?:[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?\.)+[a-zA-Z]{2,63}$",
        RegexOptions.CultureInvariant);

    [HttpGet]
    public async Task<ActionResult<ApiResponse<object>>> GetAll(
        CancellationToken cancellationToken,
        [FromQuery] int? page = null,
        [FromQuery] int? pageSize = null,
        [FromQuery] string? sortField = null,
        [FromQuery] string? sortDirection = null,
        [FromQuery] string[]? filterField = null,
        [FromQuery] string[]? filterOperator = null,
        [FromQuery] string[]? filterValue = null)
    {
        var gridRequested = page.HasValue ||
            pageSize.HasValue ||
            !string.IsNullOrWhiteSpace(sortField) ||
            !string.IsNullOrWhiteSpace(sortDirection) ||
            filterField is not null ||
            filterOperator is not null ||
            filterValue is not null;

        if (!gridRequested)
        {
            var customers = await customerService.GetAllAsync(cancellationToken);
            return Ok(ApiResponse<object>.Success(
                customers.Select(ToResponse).ToArray()));
        }

        if (!TryBuildGridQuery(
                page,
                pageSize,
                sortField,
                sortDirection,
                filterField,
                filterOperator,
                filterValue,
                out var query,
                out var validationKey,
                out var validationMessage))
        {
            ModelState.AddModelError(validationKey, validationMessage);
            return ApiProblemDetailsFactory.CreateValidationProblem(ModelState);
        }

        var paged = await customerService.QueryAsync(query, cancellationToken);
        var response = new PagedCustomerResponse(
            paged.Items.Select(ToResponse).ToArray(),
            paged.TotalCount,
            paged.Page,
            paged.PageSize);
        return Ok(ApiResponse<object>.Success(response));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<CustomerResponse>>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var customer = await customerService.GetByIdAsync(id, cancellationToken);

        return customer is null
            ? Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Customer not found",
                detail: "The requested customer was not found.")
            : Ok(ApiResponse<CustomerResponse>.Success(ToResponse(customer)));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<CustomerResponse>>> Create(
        CustomerWriteRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryNormalizeCustomer(request, out var customer, out var validationError))
        {
            ModelState.AddModelError(validationError.Key, validationError.Value);
            return ApiProblemDetailsFactory.CreateValidationProblem(ModelState);
        }

        var createdCustomer =
            await customerService.CreateAsync(customer, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = createdCustomer.Id },
            ApiResponse<CustomerResponse>.Success(ToResponse(createdCustomer)));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        CustomerWriteRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryNormalizeCustomer(request, out var customer, out var validationError))
        {
            ModelState.AddModelError(validationError.Key, validationError.Value);
            return ApiProblemDetailsFactory.CreateValidationProblem(ModelState);
        }

        customer.Id = id;

        var updated = await customerService.UpdateAsync(
            customer,
            cancellationToken);

        return updated
            ? Ok(ApiResponse<object?>.Success(null))
            : Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Customer not found",
                detail: "The requested customer was not found.");
    }

    [HttpPost("bulk-delete")]
    public async Task<IActionResult> DeleteMany(
        BulkDeleteCustomersRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Ids is null || request.Ids.Count == 0)
        {
            ModelState.AddModelError(
                nameof(request.Ids),
                "At least one customer ID is required.");
            return ApiProblemDetailsFactory.CreateValidationProblem(ModelState);
        }

        var deleted = await customerService.DeleteManyAsync(
            request.Ids,
            cancellationToken);

        return deleted
            ? Ok(ApiResponse<object?>.Success(null))
            : Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Customer not found",
                detail: "No customers were deleted because one or more requested IDs do not exist.");
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var deleted = await customerService.DeleteAsync(
            id,
            cancellationToken);

        return deleted
            ? Ok(ApiResponse<object?>.Success(null))
            : Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Customer not found",
                detail: "The requested customer was not found.");
    }

    private static bool TryNormalizeCustomer(
        CustomerWriteRequest request,
        out Customer customer,
        out KeyValuePair<string, string> validationError)
    {
        customer = new Customer
        {
            Name = request.Name?.Trim() ?? string.Empty,
            Email = request.Email?.Trim() ?? string.Empty,
            Phone = NormalizeOptional(request.Phone),
            Company = NormalizeOptional(request.Company),
            JobTitle = NormalizeOptional(request.JobTitle),
            AddressLine = NormalizeOptional(request.AddressLine),
            City = NormalizeOptional(request.City),
            StateOrProvince = NormalizeOptional(request.StateOrProvince),
            PostalCode = NormalizeOptional(request.PostalCode),
            Country = NormalizeOptional(request.Country)
        };

        if (customer.Name.Length == 0)
        {
            validationError = new(
                nameof(customer.Name),
                "Name is required.");
            return false;
        }

        if (customer.Email.Length == 0 || !EmailRegex.IsMatch(customer.Email))
        {
            validationError = new(
                nameof(customer.Email),
                "A valid email address is required.");
            return false;
        }

        var optionalLimits = new[]
        {
            (nameof(customer.Phone), customer.Phone, 30),
            (nameof(customer.Company), customer.Company, 120),
            (nameof(customer.JobTitle), customer.JobTitle, 120),
            (nameof(customer.AddressLine), customer.AddressLine, 250),
            (nameof(customer.City), customer.City, 100),
            (nameof(customer.StateOrProvince), customer.StateOrProvince, 100),
            (nameof(customer.PostalCode), customer.PostalCode, 20),
            (nameof(customer.Country), customer.Country, 100)
        };

        foreach (var (key, value, limit) in optionalLimits)
        {
            if (value is not null && value.Length > limit)
            {
                validationError = new(
                    key,
                    $"{key} must not exceed {limit} characters.");
                return false;
            }
        }

        validationError = default;
        return true;
    }

    private static CustomerResponse ToResponse(Customer customer) =>
        new(
            customer.Id,
            customer.Name,
            customer.Email,
            customer.Phone,
            customer.Company,
            customer.JobTitle,
            customer.AddressLine,
            customer.City,
            customer.StateOrProvince,
            customer.PostalCode,
            customer.Country);

    private static string? NormalizeOptional(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static bool TryBuildGridQuery(
        int? page,
        int? pageSize,
        string? sortField,
        string? sortDirection,
        string[]? filterFields,
        string[]? filterOperators,
        string[]? filterValues,
        out CustomerGridQuery query,
        out string validationKey,
        out string validationMessage)
    {
        var effectivePage = page ?? 1;
        var effectivePageSize = pageSize ?? 10;

        if (effectivePage < 1)
        {
            query = default!;
            validationKey = "page";
            validationMessage = "Page must be an integer greater than or equal to 1.";
            return false;
        }

        if (effectivePageSize is not (10 or 25 or 50))
        {
            query = default!;
            validationKey = "pageSize";
            validationMessage = "Page size must be 10, 25, or 50.";
            return false;
        }

        CustomerFilterField? effectiveSortField = null;
        if (!string.IsNullOrWhiteSpace(sortField))
        {
            if (!TryParseFilterField(sortField, out var parsedSortField) ||
                parsedSortField is not
                (
                    CustomerFilterField.Name or
                    CustomerFilterField.Email or
                    CustomerFilterField.Phone or
                    CustomerFilterField.Company or
                    CustomerFilterField.JobTitle or
                    CustomerFilterField.AddressLine or
                    CustomerFilterField.City or
                    CustomerFilterField.StateOrProvince or
                    CustomerFilterField.PostalCode or
                    CustomerFilterField.Country
                ))
            {
                query = default!;
                validationKey = "sortField";
                validationMessage = "Sort field must be one of the customer grid fields.";
                return false;
            }

            effectiveSortField = parsedSortField;
        }

        var sortDescending = false;
        if (!string.IsNullOrWhiteSpace(sortDirection))
        {
            if (sortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase))
            {
                sortDescending = true;
            }
            else if (!sortDirection.Equals("asc", StringComparison.OrdinalIgnoreCase))
            {
                query = default!;
                validationKey = "sortDirection";
                validationMessage = "Sort direction must be asc or desc.";
                return false;
            }
        }

        filterFields ??= [];
        filterOperators ??= [];
        filterValues ??= [];
        if (filterFields.Length != filterOperators.Length ||
            filterFields.Length != filterValues.Length)
        {
            query = default!;
            validationKey = "filter";
            validationMessage = "Each filter must include a field, operator, and value.";
            return false;
        }

        var filters = new List<CustomerFilter>();
        for (var index = 0; index < filterFields.Length; index++)
        {
            if (!TryParseFilterField(filterFields[index], out var parsedField))
            {
                query = default!;
                validationKey = "filterField";
                validationMessage = $"Filter field '{filterFields[index]}' is not supported.";
                return false;
            }

            if (!TryParseFilterOperator(filterOperators[index], out var parsedOperator))
            {
                query = default!;
                validationKey = "filterOperator";
                validationMessage = $"Filter operator '{filterOperators[index]}' is not supported.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(filterValues[index]))
            {
                continue;
            }

            filters.Add(new CustomerFilter(
                parsedField,
                parsedOperator,
                filterValues[index].Trim()));
        }

        query = new CustomerGridQuery(
            effectivePage,
            effectivePageSize,
            effectiveSortField,
            sortDescending,
            filters);
        validationKey = string.Empty;
        validationMessage = string.Empty;
        return true;
    }

    private static bool TryParseFilterField(
        string value,
        out CustomerFilterField field)
    {
        field = value.ToLowerInvariant() switch
        {
            "name" => CustomerFilterField.Name,
            "email" => CustomerFilterField.Email,
            "phone" => CustomerFilterField.Phone,
            "company" => CustomerFilterField.Company,
            "jobtitle" => CustomerFilterField.JobTitle,
            "addressline" => CustomerFilterField.AddressLine,
            "city" => CustomerFilterField.City,
            "stateorprovince" => CustomerFilterField.StateOrProvince,
            "postalcode" => CustomerFilterField.PostalCode,
            "country" => CustomerFilterField.Country,
            _ => default
        };

        return value.Equals("name", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("email", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("phone", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("company", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("jobTitle", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("addressLine", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("city", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("stateOrProvince", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("postalCode", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("country", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryParseFilterOperator(
        string value,
        out CustomerFilterOperator filterOperator)
    {
        filterOperator = value.ToLowerInvariant() switch
        {
            "contains" => CustomerFilterOperator.Contains,
            "notcontains" => CustomerFilterOperator.NotContains,
            "equals" => CustomerFilterOperator.Equals,
            "notequals" => CustomerFilterOperator.NotEquals,
            "startswith" => CustomerFilterOperator.StartsWith,
            "endswith" => CustomerFilterOperator.EndsWith,
            _ => default
        };

        return value.Equals("contains", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("notContains", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("equals", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("notEquals", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("startsWith", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("endsWith", StringComparison.OrdinalIgnoreCase);
    }
}