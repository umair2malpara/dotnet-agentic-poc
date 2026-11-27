using DotnetAgenticPoc.Infrastructure.Repositories;
using DotnetAgenticPoc.Domain.Models;
using Xunit;

namespace DotnetAgenticPoc.Api.Tests.Repositories;

public sealed class InMemoryRepositorySeedTests
{
    [Fact]
    public async Task CustomerRepository_StartsWithTwoHundredAndFiftyFictionalCustomers()
    {
        var repository = new InMemoryCustomerRepository();

        var customers = await repository.GetAllAsync(CancellationToken.None);

        Assert.Equal(250, customers.Count);
        Assert.All(customers, customer =>
        {
            Assert.False(string.IsNullOrWhiteSpace(customer.Name));
            Assert.EndsWith("@example.test", customer.Email);
        });
        Assert.Contains(customers, customer => customer.Name == "Alex Morgan");
        Assert.Contains(customers, customer => customer.Name == "Jamie Lee");
        Assert.Contains(customers, customer => customer.Name == "Taylor Rivera");
    }

    [Fact]
    public async Task CustomerRepository_QueriesFiltersSortsAndPages()
    {
        var repository = new InMemoryCustomerRepository();
        var result = await repository.QueryAsync(
            new CustomerGridQuery(
                Page: 1,
                PageSize: 10,
                SortField: CustomerFilterField.Name,
                SortDescending: false,
                Filters:
                [
                    new CustomerFilter(
                        CustomerFilterField.Country,
                        CustomerFilterOperator.Equals,
                        "United States")
                ]),
            CancellationToken.None);

        Assert.Equal(10, result.Items.Count);
        Assert.True(result.TotalCount > 0);
        Assert.True(
            result.Items
                .Zip(result.Items.Skip(1))
                .All(pair => string.Compare(
                    pair.First.Name,
                    pair.Second.Name,
                    StringComparison.OrdinalIgnoreCase) <= 0));
    }

    [Theory]
    [InlineData(CustomerFilterOperator.Contains, "alex", 1)]
    [InlineData(CustomerFilterOperator.Equals, "Alex Morgan", 1)]
    [InlineData(CustomerFilterOperator.StartsWith, "alex", 1)]
    [InlineData(CustomerFilterOperator.EndsWith, "morgan", 1)]
    public async Task CustomerRepository_AppliesTextOperators(
        CustomerFilterOperator operatorType,
        string value,
        int expectedMinimum)
    {
        var repository = new InMemoryCustomerRepository();
        var result = await repository.QueryAsync(
            new CustomerGridQuery(
                1,
                10,
                CustomerFilterField.Name,
                false,
                [new CustomerFilter(
                    CustomerFilterField.Name,
                    operatorType,
                    value)]),
            CancellationToken.None);

        Assert.True(result.TotalCount >= expectedMinimum);
    }

    [Theory]
    [InlineData(CustomerFilterOperator.NotContains, "alex")]
    [InlineData(CustomerFilterOperator.NotEquals, "Alex Morgan")]
    public async Task CustomerRepository_AppliesNegativeTextOperators(
        CustomerFilterOperator operatorType,
        string value)
    {
        var repository = new InMemoryCustomerRepository();
        var result = await repository.QueryAsync(
            new CustomerGridQuery(
                1,
                250,
                CustomerFilterField.Name,
                false,
                [new CustomerFilter(
                    CustomerFilterField.Name,
                    operatorType,
                    value)]),
            CancellationToken.None);

        Assert.DoesNotContain(
            result.Items,
            customer => operatorType == CustomerFilterOperator.NotContains
                ? customer.Name.Contains(value, StringComparison.OrdinalIgnoreCase)
                : customer.Name.Equals(value, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task CustomerRepository_NotEqualsKeepsPartialNameMatches()
    {
        var repository = new InMemoryCustomerRepository();
        var result = await repository.QueryAsync(
            new CustomerGridQuery(
                1,
                250,
                CustomerFilterField.Name,
                false,
                [new CustomerFilter(
                    CustomerFilterField.Name,
                    CustomerFilterOperator.NotEquals,
                    "Alex")]),
            CancellationToken.None);

        Assert.Contains(result.Items, customer => customer.Name == "Alex Morgan");
    }

    [Theory]
    [InlineData(CustomerFilterOperator.Contains)]
    [InlineData(CustomerFilterOperator.NotContains)]
    [InlineData(CustomerFilterOperator.Equals)]
    [InlineData(CustomerFilterOperator.NotEquals)]
    [InlineData(CustomerFilterOperator.StartsWith)]
    [InlineData(CustomerFilterOperator.EndsWith)]
    public async Task CustomerRepository_NullOptionalValuesDoNotMatchNonEmptyFilters(
        CustomerFilterOperator operatorType)
    {
        var repository = new InMemoryCustomerRepository();
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            Name = "Null phone customer",
            Email = "null.phone@example.test",
            Phone = null
        };
        await repository.AddAsync(customer, CancellationToken.None);

        var result = await repository.QueryAsync(
            new CustomerGridQuery(
                1,
                250,
                CustomerFilterField.Phone,
                false,
                [new CustomerFilter(
                    CustomerFilterField.Phone,
                    operatorType,
                    "555")]),
            CancellationToken.None);

        Assert.DoesNotContain(result.Items, item => item.Id == customer.Id);
    }

    [Fact]
    public async Task CustomerRepository_CombinesFiltersWithAnd()
    {
        var repository = new InMemoryCustomerRepository();
        var result = await repository.QueryAsync(
            new CustomerGridQuery(
                1,
                10,
                CustomerFilterField.Name,
                false,
                [
                    new CustomerFilter(
                        CustomerFilterField.Country,
                        CustomerFilterOperator.Equals,
                        "United States"),
                    new CustomerFilter(
                        CustomerFilterField.City,
                        CustomerFilterOperator.Equals,
                        "Austin")
                ]),
            CancellationToken.None);

        Assert.All(
            result.Items,
            customer => Assert.Equal("United States", customer.Country));
        Assert.All(
            result.Items,
            customer => Assert.Equal("Austin", customer.City));
    }

    [Fact]
    public async Task CustomerRepository_ClampsPageAboveLastPage()
    {
        var repository = new InMemoryCustomerRepository();
        var result = await repository.QueryAsync(
            new CustomerGridQuery(
                999,
                10,
                CustomerFilterField.Name,
                false,
                []),
            CancellationToken.None);

        Assert.Equal(25, result.Page);
        Assert.Equal(10, result.Items.Count);
        Assert.Equal(250, result.TotalCount);
    }

    [Theory]
    [InlineData(CustomerFilterField.Name)]
    [InlineData(CustomerFilterField.Email)]
    [InlineData(CustomerFilterField.Phone)]
    [InlineData(CustomerFilterField.Company)]
    [InlineData(CustomerFilterField.JobTitle)]
    [InlineData(CustomerFilterField.AddressLine)]
    [InlineData(CustomerFilterField.City)]
    [InlineData(CustomerFilterField.StateOrProvince)]
    [InlineData(CustomerFilterField.PostalCode)]
    [InlineData(CustomerFilterField.Country)]
    public async Task CustomerRepository_SortsEveryCustomerColumn(
        CustomerFilterField field)
    {
        var repository = new InMemoryCustomerRepository();
        var ascending = await repository.QueryAsync(
            new CustomerGridQuery(1, 10, field, false, []),
            CancellationToken.None);
        var descending = await repository.QueryAsync(
            new CustomerGridQuery(1, 10, field, true, []),
            CancellationToken.None);

        Assert.Equal(10, ascending.Items.Count);
        Assert.Equal(10, descending.Items.Count);
        Assert.Equal(250, ascending.TotalCount);
        Assert.Equal(250, descending.TotalCount);
    }

    [Fact]
    public async Task ProductRepository_StartsWithThreeSampleProducts()
    {
        var repository = new InMemoryProductRepository();

        var products = await repository.GetAllAsync(CancellationToken.None);

        Assert.Equal(3, products.Count);
        Assert.All(products, product =>
        {
            Assert.False(string.IsNullOrWhiteSpace(product.Name));
            Assert.True(product.Price >= 0);
        });
    }
}
