using DotnetAgenticPoc.Application.Abstractions.Repositories;
using DotnetAgenticPoc.Domain.Models;

namespace DotnetAgenticPoc.Infrastructure.Repositories;

public sealed class InMemoryCustomerRepository : ICustomerRepository
{
    private readonly object syncRoot = new();
    private readonly Dictionary<Guid, Customer> customers = CreateSeedCustomers()
        .ToDictionary(customer => customer.Id);

    public Task<IReadOnlyCollection<Customer>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (syncRoot)
        {
            IReadOnlyCollection<Customer> result = customers.Values.ToList();
            return Task.FromResult(result);
        }
    }

    public Task<PagedCustomerResult> QueryAsync(
        CustomerGridQuery query,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (syncRoot)
        {
            IEnumerable<Customer> matches = customers.Values;

            foreach (var filter in query.Filters)
            {
                matches = matches.Where(customer =>
                    Matches(customer, filter));
            }

            var ordered = query.SortField switch
            {
                CustomerFilterField.Email => query.SortDescending
                    ? matches.OrderByDescending(customer => customer.Email, StringComparer.OrdinalIgnoreCase)
                    : matches.OrderBy(customer => customer.Email, StringComparer.OrdinalIgnoreCase),
                CustomerFilterField.Name => query.SortDescending
                    ? matches.OrderByDescending(customer => customer.Name, StringComparer.OrdinalIgnoreCase)
                    : matches.OrderBy(customer => customer.Name, StringComparer.OrdinalIgnoreCase),
                CustomerFilterField.Phone => query.SortDescending
                    ? matches.OrderByDescending(customer => customer.Phone)
                    : matches.OrderBy(customer => customer.Phone),
                CustomerFilterField.Company => query.SortDescending
                    ? matches.OrderByDescending(customer => customer.Company)
                    : matches.OrderBy(customer => customer.Company),
                CustomerFilterField.JobTitle => query.SortDescending
                    ? matches.OrderByDescending(customer => customer.JobTitle)
                    : matches.OrderBy(customer => customer.JobTitle),
                CustomerFilterField.AddressLine => query.SortDescending
                    ? matches.OrderByDescending(customer => customer.AddressLine)
                    : matches.OrderBy(customer => customer.AddressLine),
                CustomerFilterField.City => query.SortDescending
                    ? matches.OrderByDescending(customer => customer.City)
                    : matches.OrderBy(customer => customer.City),
                CustomerFilterField.StateOrProvince => query.SortDescending
                    ? matches.OrderByDescending(customer => customer.StateOrProvince)
                    : matches.OrderBy(customer => customer.StateOrProvince),
                CustomerFilterField.PostalCode => query.SortDescending
                    ? matches.OrderByDescending(customer => customer.PostalCode)
                    : matches.OrderBy(customer => customer.PostalCode),
                CustomerFilterField.Country => query.SortDescending
                    ? matches.OrderByDescending(customer => customer.Country)
                    : matches.OrderBy(customer => customer.Country),
                _ => matches.OrderBy(customer => customer.Name, StringComparer.OrdinalIgnoreCase)
            };

            var matching = ordered.ToList();
            var totalCount = matching.Count;
            var lastPage = Math.Max(1, (int)Math.Ceiling(totalCount / (double)query.PageSize));
            var effectivePage = Math.Min(query.Page, lastPage);
            var items = matching
                .Skip((effectivePage - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToList();

            return Task.FromResult(new PagedCustomerResult(
                items,
                totalCount,
                effectivePage,
                query.PageSize));
        }
    }

    public Task<Customer?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (syncRoot)
        {
            customers.TryGetValue(id, out var customer);
            return Task.FromResult(customer);
        }
    }

    public Task<Customer> AddAsync(
        Customer customer,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (syncRoot)
        {
            customers[customer.Id] = customer;
            return Task.FromResult(customer);
        }
    }

    public Task<bool> UpdateAsync(
        Customer customer,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (syncRoot)
        {
            if (!customers.ContainsKey(customer.Id))
            {
                return Task.FromResult(false);
            }

            customers[customer.Id] = customer;
            return Task.FromResult(true);
        }
    }

    public Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (syncRoot)
        {
            return Task.FromResult(customers.Remove(id));
        }
    }

    public Task<bool> DeleteManyAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var uniqueIds = ids.Distinct().ToArray();
        if (uniqueIds.Length == 0)
        {
            return Task.FromResult(false);
        }

        lock (syncRoot)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (uniqueIds.Any(id => !customers.ContainsKey(id)))
            {
                return Task.FromResult(false);
            }

            foreach (var id in uniqueIds)
            {
                customers.Remove(id);
            }

            return Task.FromResult(true);
        }
    }

    private static IEnumerable<Customer> CreateSeedCustomers()
    {
        yield return new Customer
        {
            Id = Guid.Parse("11111111-1111-4111-8111-111111111111"),
            Name = "Alex Morgan",
            Email = "alex.morgan@example.test",
            Phone = "+1-555-0100",
            Company = "Example Labs",
            JobTitle = "Product Analyst",
            AddressLine = "100 Fictional Avenue",
            City = "Austin",
            StateOrProvince = "Texas",
            PostalCode = "78701",
            Country = "United States"
        };
        yield return new Customer
        {
            Id = Guid.Parse("22222222-2222-4222-8222-222222222222"),
            Name = "Jamie Lee",
            Email = "jamie.lee@example.test",
            Phone = "+1-555-0101",
            Company = "Northwind Demo",
            JobTitle = "Operations Manager",
            AddressLine = "200 Example Street",
            City = "Seattle",
            StateOrProvince = "Washington",
            PostalCode = "98101",
            Country = "United States"
        };
        yield return new Customer
        {
            Id = Guid.Parse("33333333-3333-4333-8333-333333333333"),
            Name = "Taylor Rivera",
            Email = "taylor.rivera@example.test",
            Phone = "+1-555-0102",
            Company = "Contoso Fiction",
            JobTitle = "Customer Success Lead",
            AddressLine = "300 Sample Road",
            City = "Denver",
            StateOrProvince = "Colorado",
            PostalCode = "80202",
            Country = "United States"
        };

        var firstNames = new[] { "Avery", "Jordan", "Morgan", "Riley", "Casey", "Quinn", "Drew", "Cameron", "Skyler", "Reese", "Parker", "Rowan", "Finley", "Harper", "Emerson", "Sage", "Blake", "Taylor", "River", "Dakota" };
        var lastNames = new[] { "Chen", "Patel", "Brooks", "Thompson", "Nguyen", "Foster", "Bennett", "Diaz", "James", "Wallace", "Ellis", "Kim", "Clark", "Singh", "Reed", "Turner", "Cooper", "Morgan", "Rivera", "Lee" };
        var companies = new[] { "Example Labs", "Northwind Demo", "Contoso Fiction", "Fabrikam Sample", "Adventure Works", "Proseware" };
        var jobTitles = new[] { "Analyst", "Manager", "Consultant", "Developer", "Coordinator", "Specialist" };
        var cities = new[] { "Austin", "Seattle", "Denver", "Boston", "Chicago", "Phoenix" };
        var states = new[] { "Texas", "Washington", "Colorado", "Massachusetts", "Illinois", "Arizona" };
        var countries = new[] { "United States", "Canada", "United Kingdom", "Australia" };

        for (var index = 1; index <= 247; index++)
        {
            var firstName = firstNames[(index - 1) % firstNames.Length];
            var lastName = lastNames[(index - 1) / firstNames.Length % lastNames.Length];
            var cityIndex = (index - 1) % cities.Length;
            var suffix = index.ToString("000");

            yield return new Customer
            {
                Id = Guid.Parse($"44444444-4444-4444-8444-{index:000000000000}"),
                Name = $"{firstName} {lastName}",
                Email = $"{firstName.ToLowerInvariant()}.{lastName.ToLowerInvariant()}.{suffix}@example.test",
                Phone = $"+1-555-{suffix}",
                Company = companies[(index - 1) % companies.Length],
                JobTitle = jobTitles[(index - 1) % jobTitles.Length],
                AddressLine = $"{100 + index} Fictional Avenue",
                City = cities[cityIndex],
                StateOrProvince = states[cityIndex],
                PostalCode = $"1{index:0000}",
                Country = countries[(index - 1) % countries.Length]
            };
        }
    }

    private static bool Matches(Customer customer, CustomerFilter filter)
    {
        var value = GetFilterValue(customer, filter.Field);
        if (string.IsNullOrWhiteSpace(filter.Value))
        {
            return true;
        }

        if (value is null)
        {
            return false;
        }

        var actual = value.Trim();
        var query = filter.Value.Trim();
        return filter.Operator switch
        {
            CustomerFilterOperator.Contains =>
                actual.Contains(query, StringComparison.OrdinalIgnoreCase),
            CustomerFilterOperator.NotContains =>
                !actual.Contains(query, StringComparison.OrdinalIgnoreCase),
            CustomerFilterOperator.Equals =>
                actual.Equals(query, StringComparison.OrdinalIgnoreCase),
            CustomerFilterOperator.NotEquals =>
                !actual.Equals(query, StringComparison.OrdinalIgnoreCase),
            CustomerFilterOperator.StartsWith =>
                actual.StartsWith(query, StringComparison.OrdinalIgnoreCase),
            CustomerFilterOperator.EndsWith =>
                actual.EndsWith(query, StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }

    private static string? GetFilterValue(Customer customer, CustomerFilterField field) =>
        field switch
        {
            CustomerFilterField.Name => customer.Name,
            CustomerFilterField.Email => customer.Email,
            CustomerFilterField.Phone => customer.Phone,
            CustomerFilterField.Company => customer.Company,
            CustomerFilterField.JobTitle => customer.JobTitle,
            CustomerFilterField.AddressLine => customer.AddressLine,
            CustomerFilterField.City => customer.City,
            CustomerFilterField.StateOrProvince => customer.StateOrProvince,
            CustomerFilterField.PostalCode => customer.PostalCode,
            CustomerFilterField.Country => customer.Country,
            _ => null
        };
}
