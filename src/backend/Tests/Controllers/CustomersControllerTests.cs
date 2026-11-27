using DotnetAgenticPoc.Api.Contracts;
using DotnetAgenticPoc.Api.Contracts.Customers;
using DotnetAgenticPoc.Api.Controllers;
using DotnetAgenticPoc.Application.Services;
using DotnetAgenticPoc.Infrastructure.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DotnetAgenticPoc.Api.Tests.Controllers;

public sealed class CustomersControllerTests
{
    [Fact]
    public async Task Create_TrimsCustomerFieldsBeforeSaving()
    {
        var repository = new InMemoryCustomerRepository();
        var controller = new CustomersController(new CustomerService(repository));
        var customer = new CustomerWriteRequest
        {
            Name = "  New Customer  ",
            Email = "  new.customer@example.test  "
        };

        var result = await controller.Create(customer, CancellationToken.None);
        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var savedCustomer = Assert.IsType<ApiResponse<CustomerResponse>>(created.Value).Data!;

        Assert.Equal("New Customer", savedCustomer.Name);
        Assert.Equal("new.customer@example.test", savedCustomer.Email);
    }

    [Fact]
    public async Task GetAll_ReturnsCustomersInSuccessEnvelope()
    {
        var controller = new CustomersController(
            new CustomerService(new InMemoryCustomerRepository()));

        var result = await controller.GetAll(CancellationToken.None);
        var success = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<object>>(success.Value);
        var customers = Assert.IsAssignableFrom<IReadOnlyCollection<CustomerResponse>>(response.Data);

        Assert.NotEmpty(customers);
    }

    [Fact]
    public async Task GetAll_WhenGridParametersAreSupplied_ReturnsPagedResponse()
    {
        var controller = new CustomersController(
            new CustomerService(new InMemoryCustomerRepository()));

        var result = await controller.GetAll(
            CancellationToken.None,
            page: 1,
            pageSize: 10,
            sortField: "name",
            sortDirection: "asc");
        var success = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<object>>(success.Value);
        var paged = Assert.IsType<PagedCustomerResponse>(response.Data);

        Assert.Equal(10, paged.Items.Count);
        Assert.Equal(250, paged.TotalCount);
        Assert.Equal(1, paged.Page);
    }

    [Theory]
    [InlineData("notContains", "alex")]
    [InlineData("notEquals", "Alex")]
    public async Task GetAll_AcceptsNegativeTextFilterOperators(
        string filterOperator,
        string filterValue)
    {
        var controller = new CustomersController(
            new CustomerService(new InMemoryCustomerRepository()));

        var result = await controller.GetAll(
            CancellationToken.None,
            page: 1,
            pageSize: 50,
            filterField: ["name"],
            filterOperator: [filterOperator],
            filterValue: [filterValue]);
        var success = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<object>>(success.Value);
        var paged = Assert.IsType<PagedCustomerResponse>(response.Data);

        if (filterOperator == "notContains")
        {
            Assert.DoesNotContain(
                paged.Items,
                customer => customer.Name.Contains(
                    filterValue,
                    StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            Assert.Contains(paged.Items, customer => customer.Name == "Alex Morgan");
        }
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 15)]
    public async Task GetAll_WhenGridPaginationIsInvalid_ReturnsValidationProblem(
        int page,
        int pageSize)
    {
        var controller = new CustomersController(
            new CustomerService(new InMemoryCustomerRepository()));

        var result = await controller.GetAll(
            CancellationToken.None,
            page,
            pageSize);

        var validationProblem = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, validationProblem.StatusCode);
        Assert.IsType<ValidationProblemDetails>(validationProblem.Value);
    }

    [Fact]
    public async Task GetAll_WhenFilterFieldIsNumeric_ReturnsValidationProblem()
    {
        var controller = new CustomersController(
            new CustomerService(new InMemoryCustomerRepository()));

        var result = await controller.GetAll(
            CancellationToken.None,
            page: 1,
            pageSize: 10,
            filterField: ["7"],
            filterOperator: ["contains"],
            filterValue: [""]);

        var validationProblem = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, validationProblem.StatusCode);
    }

    [Theory]
    [InlineData("unsupported")]
    [InlineData("7")]
    public async Task GetAll_WhenFilterFieldIsInvalid_ReturnsValidationProblem(
        string field)
    {
        var controller = new CustomersController(
            new CustomerService(new InMemoryCustomerRepository()));

        var result = await controller.GetAll(
            CancellationToken.None,
            page: 1,
            pageSize: 10,
            filterField: [field],
            filterOperator: ["contains"],
            filterValue: [""]);

        var validationProblem = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, validationProblem.StatusCode);
    }

    [Fact]
    public async Task GetAll_WhenFilterOperatorIsInvalid_ReturnsValidationProblem()
    {
        var controller = new CustomersController(
            new CustomerService(new InMemoryCustomerRepository()));

        var result = await controller.GetAll(
            CancellationToken.None,
            page: 1,
            pageSize: 10,
            filterField: ["name"],
            filterOperator: ["unsupported"],
            filterValue: [""]);

        var validationProblem = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, validationProblem.StatusCode);
    }

    [Theory]
    [InlineData("Phone", 31)]
    [InlineData("Company", 121)]
    [InlineData("JobTitle", 121)]
    [InlineData("AddressLine", 251)]
    [InlineData("City", 101)]
    [InlineData("StateOrProvince", 101)]
    [InlineData("PostalCode", 21)]
    [InlineData("Country", 101)]
    public async Task Create_WhenOptionalFieldExceedsLimit_ReturnsValidationProblem(
        string field,
        int length)
    {
        var controller = new CustomersController(
            new CustomerService(new InMemoryCustomerRepository()));
        var customer = new CustomerWriteRequest
        {
            Name = "Valid Customer",
            Email = "valid@example.test"
        };

        typeof(CustomerWriteRequest).GetProperty(field)?.SetValue(
            customer,
            new string('x', length));

        var result = await controller.Create(customer, CancellationToken.None);
        var validationProblem = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, validationProblem.StatusCode);
    }

    [Fact]
    public async Task Create_WhenOptionalFieldsAreBlank_NormalizesThemToNull()
    {
        var repository = new InMemoryCustomerRepository();
        var controller = new CustomersController(new CustomerService(repository));
        var customer = new CustomerWriteRequest
        {
            Name = "Valid Customer",
            Email = "valid@example.test",
            Phone = " ",
            Company = "\t",
            Country = ""
        };

        var result = await controller.Create(customer, CancellationToken.None);
        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var saved = Assert.IsType<ApiResponse<CustomerResponse>>(created.Value).Data!;

        Assert.Null(saved.Phone);
        Assert.Null(saved.Company);
        Assert.Null(saved.Country);
    }

    [Fact]
    public async Task Update_WhenCustomerExists_ReturnsNullDataSuccessEnvelope()
    {
        var repository = new InMemoryCustomerRepository();
        var existing = (await repository.GetAllAsync(CancellationToken.None)).First();
        var controller = new CustomersController(new CustomerService(repository));

        var result = await controller.Update(
            existing.Id,
            new CustomerWriteRequest
            {
                Name = "Updated Customer",
                Email = "updated@example.test"
            },
            CancellationToken.None);
        var success = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(new ApiResponse<object?>(null), success.Value);
    }

    [Fact]
    public async Task Delete_WhenCustomerExists_ReturnsNullDataSuccessEnvelope()
    {
        var repository = new InMemoryCustomerRepository();
        var existing = (await repository.GetAllAsync(CancellationToken.None)).First();
        var controller = new CustomersController(new CustomerService(repository));

        var result = await controller.Delete(existing.Id, CancellationToken.None);
        var success = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(new ApiResponse<object?>(null), success.Value);
    }

    [Fact]
    public async Task GetById_WhenCustomerDoesNotExist_ReturnsProblemDetails()
    {
        var controller = new CustomersController(
            new CustomerService(new InMemoryCustomerRepository()));

        var result = await controller.GetById(Guid.NewGuid(), CancellationToken.None);
        var problem = Assert.IsType<ObjectResult>(result.Result);

        Assert.Equal(StatusCodes.Status404NotFound, problem.StatusCode);
        Assert.IsType<ProblemDetails>(problem.Value);
    }

    [Fact]
    public async Task Create_AllowsDuplicateEmailAddresses()
    {
        var repository = new InMemoryCustomerRepository();
        var controller = new CustomersController(new CustomerService(repository));
        var customer = new CustomerWriteRequest
        {
            Name = "Another Customer",
            Email = "alex.morgan@example.test"
        };

        var result = await controller.Create(customer, CancellationToken.None);

        Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Contains(
            await repository.GetAllAsync(CancellationToken.None),
            saved => saved.Name == "Another Customer" &&
                saved.Email == "alex.morgan@example.test");
    }

    [Theory]
    [InlineData("  ", "user@example.test")]
    [InlineData("Name", "not-an-email")]
    [InlineData("Name", "User <user@example.test>")]
    [InlineData("Name", "a..b@example.test")]
    [InlineData("Name", ".a@example.test")]
    [InlineData("Name", "a.@example.test")]
    [InlineData("Name", "a@localhost")]
    [InlineData("Name", "\"person\"@example.test")]
    [InlineData("Name", "person@example.aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task Create_WhenFieldsAreInvalid_ReturnsValidationProblem(
        string name,
        string email)
    {
        var controller = new CustomersController(
            new CustomerService(new InMemoryCustomerRepository()));

        var result = await controller.Create(
            new CustomerWriteRequest { Name = name, Email = email },
            CancellationToken.None);

        var validationProblem = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, validationProblem.StatusCode);
        Assert.IsType<ValidationProblemDetails>(validationProblem.Value);
    }

    [Theory]
    [InlineData("person@example.test")]
    [InlineData("person+tag@mail.example.test")]
    [InlineData("first.last@example.co")]
    public async Task Create_AcceptsEmailAddressesSupportedByCustomerForm(string email)
    {
        var controller = new CustomersController(
            new CustomerService(new InMemoryCustomerRepository()));

        var result = await controller.Create(
            new CustomerWriteRequest { Name = "Valid Customer", Email = email },
            CancellationToken.None);

        Assert.IsType<CreatedAtActionResult>(result.Result);
    }

    [Fact]
    public async Task Update_WhenEmailIsInvalid_ReturnsValidationProblemWithoutUpdating()
    {
        var repository = new InMemoryCustomerRepository();
        var existing = (await repository.GetAllAsync(CancellationToken.None)).First();
        var controller = new CustomersController(new CustomerService(repository));

        var result = await controller.Update(
            existing.Id,
            new CustomerWriteRequest { Name = "Changed", Email = "invalid" },
            CancellationToken.None);
        var validationProblem = Assert.IsType<ObjectResult>(result);

        Assert.Equal(StatusCodes.Status400BadRequest, validationProblem.StatusCode);
        Assert.Equal(
            "Alex Morgan",
            (await repository.GetByIdAsync(existing.Id, CancellationToken.None))?.Name);
    }

    [Fact]
    public async Task DeleteMany_WhenAllIdsExist_ReturnsSuccessEnvelope()
    {
        var repository = new InMemoryCustomerRepository();
        var ids = (await repository.GetAllAsync(CancellationToken.None))
            .Take(2)
            .Select(customer => customer.Id)
            .ToArray();
        var controller = new CustomersController(new CustomerService(repository));

        var result = await controller.DeleteMany(
            new BulkDeleteCustomersRequest { Ids = ids },
            CancellationToken.None);

        var success = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(StatusCodes.Status200OK, success.StatusCode);
        Assert.Equal(new ApiResponse<object?>(null), success.Value);
    }

    [Fact]
    public async Task DeleteMany_WhenAnyIdIsMissing_ReturnsNotFoundWithoutDeleting()
    {
        var repository = new InMemoryCustomerRepository();
        var existing = (await repository.GetAllAsync(CancellationToken.None)).First();
        var controller = new CustomersController(new CustomerService(repository));

        var result = await controller.DeleteMany(
            new BulkDeleteCustomersRequest
            {
                Ids = [existing.Id, Guid.NewGuid()]
            },
            CancellationToken.None);
        var problem = Assert.IsType<ObjectResult>(result);

        Assert.Equal(StatusCodes.Status404NotFound, problem.StatusCode);
        Assert.IsType<ProblemDetails>(problem.Value);
        Assert.NotNull(await repository.GetByIdAsync(existing.Id, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteMany_WhenRequestIsEmpty_ReturnsValidationProblem()
    {
        var controller = new CustomersController(
            new CustomerService(new InMemoryCustomerRepository()));

        var result = await controller.DeleteMany(
            new BulkDeleteCustomersRequest { Ids = [] },
            CancellationToken.None);

        var problem = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.StatusCode);
        Assert.IsType<ValidationProblemDetails>(problem.Value);
    }
}
