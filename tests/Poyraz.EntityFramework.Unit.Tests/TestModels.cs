using System.Linq.Expressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Poyraz.EntityFramework.Abstractions;
using Poyraz.EntityFramework.Attributes;
using Poyraz.EntityFramework.Specifications;

[assembly: Parallelize(Workers = 0, Scope = ExecutionScope.MethodLevel)]

namespace Poyraz.EntityFramework.Unit.Tests;

internal sealed class SampleEntity : IEntityWithExternalId
{
    public long Id { get; init; }
    public Guid RowGuid { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Secret { get; init; } = string.Empty;
    public int Group { get; init; }
    public Category Category { get; init; } = new();
}

internal sealed class Category : IEntity
{
    public long Id { get; init; }
    public string Name { get; init; } = string.Empty;
}

internal sealed class ContainerEntity : IEntity
{
    public long Id { get; init; }
    public SampleEntity SampleEntity { get; init; } = new();
}

internal sealed class AuditedEntity : IEntity, ISimpleAuditable
{
    public long Id { get; init; }
    public DateTime CreatedAt { get; init; }
}

internal sealed class NameDto
{
    [SortEntityField<SampleEntity>(nameof(SampleEntity.Name))]
    public string Label { get; init; } = string.Empty;
}

internal sealed class TitleDto
{
    [SortEntityField<SampleEntity>(nameof(SampleEntity.Title))]
    public string Label { get; init; } = string.Empty;
}

internal sealed class CategoryDto
{
    [SortEntityField<Category>(nameof(Category.Name))]
    public string Label { get; init; } = string.Empty;
}

internal sealed class ConventionalDto
{
    public long Id { get; init; }
    public string Name { get; init; } = string.Empty;

    [NonSearch]
    public string Secret { get; init; } = string.Empty;
}

internal sealed class UnmappedDto
{
    public string Unmapped { get; init; } = string.Empty;
}

internal sealed class TestSpecification<TEntity>(Expression<Func<TEntity, bool>>? criteria = null)
    : Specification<TEntity>(criteria) where TEntity : IEntity
{
    public void Include(Expression<Func<TEntity, object>> expression) => AddInclude(expression);
    public void Include(string path) => AddInclude(path);
    public void Page(int skip, int take) => ApplyPaging(skip, take);
    public void Ascending(Expression<Func<TEntity, object>> expression) => ApplyOrderBy(expression);
    public void Descending(Expression<Func<TEntity, object>> expression) => ApplyOrderByDescending(expression);
    public void Group(Expression<Func<TEntity, object>> expression) => ApplyGroupBy(expression);
    public void Split() => IsSplitQuery = true;
}
