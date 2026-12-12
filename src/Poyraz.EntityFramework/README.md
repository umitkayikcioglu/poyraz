# Poyraz.EntityFramework

Use `IUnitOfWork` to share an EF Core context across repositories. Specifications describe reusable queries. Query extensions add filtering, sorting and pagination.

## Upgrading to 11.x

Use .NET 11 and an EF Core 11 provider. The package declares the stable Primitives 11.x version used at build time as its minimum dependency. For .NET 10, stay on Poyraz 10.x and EF Core 10.

- **Split queries** can throw `DbQueryConcurrencyException` if a concurrent write leaves a related row without a matching parent between queries. EF Core 10 could return an incomplete collection in this case. Poyraz propagates the exception and leaves retry decisions to the caller.
- **SQL Server** defaults to compatibility level 160 in the [EF Core 11 provider](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/breaking-changes). Configure the provider to match the database if its level is lower.
- **Microsoft Entra authentication** with SqlClient 7 requires `Microsoft.Data.SqlClient.Extensions.Azure`.

## Register a context

The examples use the SQL Server provider. Call `AddStore` at startup with the application's service collection and connection string. `AddUnitOfWork` registers a scoped `IUnitOfWork`.

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Poyraz.EntityFramework;
using Poyraz.EntityFramework.Abstractions;
using Poyraz.EntityFramework.Attributes;
using Poyraz.EntityFramework.Specifications;
using Poyraz.EntityFramework.Utilities;
using Poyraz.Helpers.Primitives;

public static class StoreServices
{
    public static void AddStore(IServiceCollection services, string connectionString)
    {
        services.AddDbContext<StoreContext>(options => options.UseSqlServer(connectionString));
        services.AddUnitOfWork<StoreContext>();
    }
}

public sealed class StoreContext(DbContextOptions<StoreContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
}
```

## Define entities

`IEntity` requires a `long Id`. Use `IEntityWithExternalId` for `FindByRowGuidAsync` and `GetId<TEntity>`. Implement `ISimpleAuditable` to use `CreatedAt` for default sorting.

```csharp
public class Product : IEntityWithExternalId, ISimpleAuditable
{
    public long Id { get; set; }
    public Guid RowGuid { get; set; }
    public string Name { get; set; } = "";
    public string InternalCode { get; set; } = "";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public required Category Category { get; set; }
}

public class Category : IEntity
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
}
```

## Query and save

A specification combines a filter, ordering and includes. `Find` returns an `IQueryable<TEntity>`. You can also call `ApplySpecification` on an existing query.

```csharp
public sealed class ActiveProducts : Specification<Product>
{
    public ActiveProducts() : base(p => p.IsActive)
    {
        ApplyOrderBy(p => p.Name);
        AddInclude(p => p.Category);
    }
}

public sealed class ProductService(IUnitOfWork unitOfWork)
{
    private readonly IRepository<Product> products = unitOfWork.Repository<Product>();

    public Task<List<Product>> ListAsync(CancellationToken token) =>
        products.Find(new ActiveProducts()).ToListAsync(token);

    public async Task<Product?> GetAsync(Guid rowGuid, CancellationToken token) =>
        await products.FindByRowGuidAsync(rowGuid, token);

    public async Task CreateAsync(Product product, CancellationToken token)
    {
        products.Add(product);
        await unitOfWork.SaveChangesAsync(token);
    }
}
```

| Task | API |
|---|---|
| Look up a row | `FindByIdAsync` for the primary key, `FindAsync` for a predicate, `SingleAsync` for exactly one match |
| Change rows | `Add`, `AddRange`, `Update`, `Remove`, `RemoveRange`, then `SaveChangesAsync` |
| Order or group a specification | `ApplyOrderBy`, `ApplyOrderByDescending`, `ApplyGroupBy` |
| Load related rows | `AddInclude` accepts an expression or path. Set `IsSplitQuery = true` inside a specification to split the query. |
| Page a specification | `ApplyPaging(skip, take)` or `ApplyQueryStringParameters<TDto>`. Call `UndoPaging()` to clear paging. |
| Check matches | `Contains` or `Count`. `CountExcludePagingParameter` removes paging from the supplied specification. |

## Filter, sort and page

`ApplyRangeFilter` accepts inclusive bounds. Use `DateRange` for `DateOnly` or `DateTime` and `NumberRange` for `decimal`. Nullable selectors are supported. For `DateTime`, Poyraz converts the start and end of each Istanbul calendar day to UTC.

```csharp
public sealed class ProductDto
{
    public long Id { get; set; }
    public string Name { get; set; } = "";

    [SortEntityField<Category>(nameof(Category.Name))]
    public string CategoryName { get; set; } = "";

    [NonSearch]
    public string InternalCode { get; set; } = "";
}

public sealed class ProductSearch(IUnitOfWork unitOfWork)
{
    public Task<ResultList<ProductDto>> SearchAsync(
        DateRange dates, QueryStringParameters parameters, CancellationToken token) =>
        unitOfWork.Repository<Product>().AsQueryable()
            .ApplyRangeFilter(dates, p => p.CreatedAt)
            .ApplyQueryStringParametersAsync<Product, ProductDto>(
                parameters,
                p => new ProductDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    CategoryName = p.Category.Name,
                    InternalCode = p.InternalCode
                },
                cancellationToken: token);
}
```

- `PageNumber` starts at 1. The default page size is 20 and the default maximum is 100. `TotalResults` counts matches before paging.
- Pass DTO field names in `OrderBy`, for example `"categoryName asc,id desc"`. The attribute maps `CategoryName` to `Category.Name`. Direct dotted paths in `OrderBy` are rejected.
- `FullTextSearch` searches mapped string fields using SQL `LIKE`. `[NonSearch]` excludes a field. When both `FullTextSearch` and explicit `searchFields` are absent, `Search` supplies the term.

## Transactions

Use `ResilientTransaction.New(context).ExecuteAsync(action)` to run multiple operations in one explicit transaction. The EF execution strategy can retry the entire action. Keep its database operations on the same context and make the action safe to repeat.
