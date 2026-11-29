using System.Linq.Expressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Poyraz.EntityFramework.Specifications;
using Poyraz.EntityFramework.Utilities;

namespace Poyraz.EntityFramework.Unit.Tests;

[TestClass]
public sealed class SpecificationTests
{
    [TestMethod]
    [TestCategory("TC-019")]
    public void ByIdSpecification_IdAndIncludes_FiltersOnlyRequestedIdentity()
    {
        Expression<Func<SampleEntity, object>> include = row => row.Category;
        var specification = new ByIdSpecification<SampleEntity>(2, include);

        var result = Rows().ApplySpecification(specification).ToArray();

        CollectionAssert.AreEqual(new long[] { 2 }, result.Select(row => row.Id).ToArray());
        Assert.HasCount(1, specification.Includes);
        Assert.AreSame(include, specification.Includes[0]);
        Assert.IsFalse(specification.Criteria.Compile()(new SampleEntity { Id = 1 }));
    }

    [TestMethod]
    [TestCategory("TC-019")]
    public void ByRowGuidSpecification_GuidAndIncludes_FiltersOnlyRequestedIdentity()
    {
        var requested = Guid.Parse("d6b6847c-2c37-4f30-9fa9-54d21282be07");
        Expression<Func<SampleEntity, object>> include = row => row.Category;
        var specification = new ByRowGuidSpecification<SampleEntity>(requested, include);

        Assert.IsTrue(specification.Criteria.Compile()(new SampleEntity { RowGuid = requested }));
        Assert.IsFalse(specification.Criteria.Compile()(new SampleEntity { RowGuid = Guid.Empty }));
        Assert.HasCount(1, specification.Includes);
        Assert.AreSame(include, specification.Includes[0]);
    }

    [TestMethod]
    [TestCategory("TC-019")]
    public void FindSpecification_PredicateAndNullCriteria_PreservesSelection()
    {
        Expression<Func<SampleEntity, bool>> predicate = row => row.Group == 1;
        var specification = new FindSpecification<SampleEntity>(predicate);

        Assert.AreSame(predicate, specification.Criteria);
        CollectionAssert.AreEqual(new long[] { 1, 3 }, Rows().ApplySpecification(specification).Select(row => row.Id).ToArray());
        CollectionAssert.AreEqual(new long[] { 1, 2, 3 }, Rows().ApplySpecification(new FindSpecification<SampleEntity>(null)).Select(row => row.Id).ToArray());
    }

    [TestMethod]
    [TestCategory("TC-016")]
    public void ApplySpecification_CriteriaOrderingAndPaging_AppliesInSequence()
    {
        var specification = new TestSpecification<SampleEntity>(row => row.Id > 1);
        specification.Descending(row => row.Id);
        specification.Page(skip: 1, take: 1);

        CollectionAssert.AreEqual(new long[] { 2 }, Rows().ApplySpecification(specification).Select(row => row.Id).ToArray());
        Assert.AreEqual(1, specification.Skip);
        Assert.AreEqual(1, specification.Take);
        Assert.IsTrue(specification.IsPagingEnabled);

        specification.UndoPaging();

        Assert.IsFalse(specification.IsPagingEnabled);
        CollectionAssert.AreEqual(new long[] { 3, 2 }, Rows().ApplySpecification(specification).Select(row => row.Id).ToArray());
    }

    [TestMethod]
    [TestCategory("TC-014")]
    public void ApplySpecification_BothOrderExpressions_PrefersAscending()
    {
        var specification = new TestSpecification<SampleEntity>();
        specification.Ascending(row => row.Id);
        specification.Descending(row => row.Id);

        CollectionAssert.AreEqual(new long[] { 1, 2, 3 }, Rows().ApplySpecification(specification).Select(row => row.Id).ToArray());
    }

    [TestMethod]
    [TestCategory("TC-014")]
    public void ApplySpecification_QueryStringOrder_OverridesExpressionOrder()
    {
        var specification = new TestSpecification<SampleEntity>();
        specification.Ascending(row => row.Id);
        specification.ApplyQueryStringParameters<NameDto>(new QueryStringParameters { OrderBy = "Label desc" });

        CollectionAssert.AreEqual(new[] { "zeta", "beta", "alpha" }, Rows().ApplySpecification(specification).Select(row => row.Name).ToArray());
    }

    [TestMethod]
    [TestCategory("TC-E01")]
    public void ApplyQueryStringParameters_PageZeroAndLaterPage_ComputesSpecificationOffset()
    {
        var first = new TestSpecification<SampleEntity>();
        first.ApplyQueryStringParameters<NameDto>(new QueryStringParameters { PageNumber = 0, PageSize = 2 });
        var second = new TestSpecification<SampleEntity>();
        second.ApplyQueryStringParameters<NameDto>(new QueryStringParameters { PageNumber = 2, PageSize = 2 });

        Assert.AreEqual(0, first.Skip);
        Assert.AreEqual(2, second.Skip);
        Assert.AreEqual(2, second.Take);
        CollectionAssert.AreEqual(new long[] { 1, 2 }, Rows().ApplySpecification(first).Select(row => row.Id).ToArray());
        CollectionAssert.AreEqual(new long[] { 3 }, Rows().ApplySpecification(second).Select(row => row.Id).ToArray());
    }

    [TestMethod]
    [TestCategory("TC-019")]
    public void ApplySpecification_IncludesGroupingAndSplit_PreservesPureQueryRows()
    {
        var specification = new TestSpecification<SampleEntity>();
        Expression<Func<SampleEntity, object>> include = row => row.Category;
        specification.Include(include);
        specification.Include(nameof(SampleEntity.Category));
        specification.Group(row => row.Group);
        specification.Split();

        Assert.AreSame(include, specification.Includes.Single());
        Assert.AreEqual(nameof(SampleEntity.Category), specification.IncludeStrings.Single());
        Assert.IsTrue(specification.IsSplitQuery);
        Assert.AreEqual(1, specification.GroupBy.Compile()(new SampleEntity { Group = 1 }));
        CollectionAssert.AreEqual(new long[] { 1, 3, 2 }, Rows().ApplySpecification(specification).Select(row => row.Id).ToArray());
    }

    [TestMethod]
    [TestCategory("TC-014")]
    public void ApplySort_DefaultAuditableOrder_UsesCreatedAt()
    {
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var rows = new[]
        {
            new AuditedEntity { Id = 1, CreatedAt = start.AddDays(1) },
            new AuditedEntity { Id = 2, CreatedAt = start }
        }.AsQueryable();

        var result = rows.ApplySort<AuditedEntity, UnmappedDto>(new QueryStringParameters());

        CollectionAssert.AreEqual(new long[] { 2, 1 }, result.Select(row => row.Id).ToArray());
    }

    [TestMethod]
    [DataRow("Name asc, Id desc", new long[] { 3, 2, 1 })]
    [DataRow("Name desc, Id asc", new long[] { 1, 2, 3 })]
    [DataRow("Name asc, , Id asc", new long[] { 2, 3, 1 })]
    [TestCategory("TC-014")]
    public void ApplySort_MultipleDirections_UsesMappedThenByOrder(string order, long[] expected)
    {
        var rows = new[]
        {
            new SampleEntity { Id = 1, Name = "zeta" },
            new SampleEntity { Id = 2, Name = "alpha" },
            new SampleEntity { Id = 3, Name = "alpha" }
        }.AsQueryable();

        var result = rows.ApplySort<SampleEntity, ConventionalDto>(new QueryStringParameters { OrderBy = order });

        CollectionAssert.AreEqual(expected, result.Select(row => row.Id).ToArray());
    }

    [TestMethod]
    [TestCategory("TC-014")]
    public void ApplySort_NestedAttributeMapping_OrdersNavigationProperty()
    {
        var result = Rows().ApplySort<SampleEntity, CategoryDto>(new QueryStringParameters { OrderBy = "Label asc" });

        CollectionAssert.AreEqual(new[] { "first", "second", "third" }, result.Select(row => row.Category.Name).ToArray());
    }

    private static IQueryable<SampleEntity> Rows() => new[]
    {
        new SampleEntity { Id = 3, Name = "beta", Group = 1, Category = new Category { Name = "second" } },
        new SampleEntity { Id = 1, Name = "zeta", Group = 1, Category = new Category { Name = "third" } },
        new SampleEntity { Id = 2, Name = "alpha", Group = 2, Category = new Category { Name = "first" } }
    }.AsQueryable();
}
