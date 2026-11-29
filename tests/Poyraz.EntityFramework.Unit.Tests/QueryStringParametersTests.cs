using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Poyraz.EntityFramework.Utilities;

namespace Poyraz.EntityFramework.Unit.Tests;

[TestClass]
public sealed class QueryStringParametersTests
{
    [TestMethod]
    [TestCategory("TC-E01")]
    public void PageSize_DefaultAndAssignedBounds_PreservesExistingLimits()
    {
        var parameters = new QueryStringParameters();

        Assert.AreEqual(1, parameters.PageNumber);
        Assert.AreEqual(20, parameters.PageSize);
        parameters.PageSize = 101;
        Assert.AreEqual(100, parameters.PageSize);
        parameters.PageSize = 0;
        Assert.AreEqual(0, parameters.PageSize);
        parameters.PageSize = -1;
        Assert.AreEqual(-1, parameters.PageSize);
    }

    [TestMethod]
    [DataRow(-1, new long[] { 1, 2 })]
    [DataRow(0, new long[] { 1, 2 })]
    [DataRow(1, new long[] { 1, 2 })]
    [DataRow(2, new long[] { 3, 4 })]
    [DataRow(3, new long[] { })]
    [TestCategory("TC-E01")]
    public void ApplyPagination_PageBoundaries_ReturnsExpectedRows(int pageNumber, long[] expected)
    {
        IQueryable<SampleEntity> query = Enumerable.Range(1, 4)
            .Select(id => new SampleEntity { Id = id }).AsQueryable();

        var actual = query.ApplyPagination(new QueryStringParameters { PageNumber = pageNumber, PageSize = 2 });

        CollectionAssert.AreEqual(expected, actual.Select(row => row.Id).ToArray());
    }

    [TestMethod]
    [TestCategory("TC-E01")]
    public void ApplyPagination_ZeroPageSize_ReturnsEmptyPage()
    {
        IQueryable<SampleEntity> query = new[] { new SampleEntity { Id = 1 } }.AsQueryable();

        Assert.AreEqual(0, query.ApplyPagination(new QueryStringParameters { PageSize = 0 }).Count());
    }

    [TestMethod]
    [TestCategory("TC-E04")]
    public async Task ApplyQueryStringParameters_DistinctDtoAndEntityMappings_IsolatesCache()
    {
        VerifyMappings(reverse: false);
        VerifyMappings(reverse: true);

        await Task.WhenAll(Enumerable.Range(0, 24).Select(index => Task.Run(() => VerifyMappings(index % 2 == 0))));
    }

    [TestMethod]
    [TestCategory("TC-ERR03")]
    public void ApplyQueryStringParameters_DottedOrderBy_ThrowsInvalidCast()
    {
        var specification = new TestSpecification<SampleEntity>();
        var parameters = new QueryStringParameters { OrderBy = $"{nameof(SampleEntity.Category)}.{nameof(Category.Name)} asc" };

        var error = Assert.ThrowsExactly<InvalidCastException>(() => specification.ApplyQueryStringParameters<CategoryDto>(parameters));

        Assert.AreEqual("Nested properties are not supported in OrderBy.", error.Message);
    }

    [TestMethod]
    [TestCategory("TC-E04")]
    public void ApplyQueryStringParameters_ConventionalDto_ExcludesNonSearchAndNumericFields()
    {
        var specification = new TestSpecification<SampleEntity>();

        specification.ApplyQueryStringParameters<ConventionalDto>(new QueryStringParameters
        {
            OrderBy = $"{nameof(ConventionalDto.Name).ToLowerInvariant()} desc, {nameof(ConventionalDto.Id)}",
            FullTextSearch = "term"
        });

        Assert.AreEqual($"{nameof(SampleEntity.Name)} desc,{nameof(SampleEntity.Id)} asc", specification.OrderByWithQueryString);
        Assert.HasCount(1, specification.SearchFields);
        Assert.AreEqual("term", specification.SearchFields[nameof(SampleEntity.Name)]);
    }

    [TestMethod]
    [TestCategory("TC-E04")]
    public void ApplyQueryStringParameters_SearchFallback_UsesSearchUnlessDisabled()
    {
        var fallback = new TestSpecification<SampleEntity>();
        var fallbackParameters = new QueryStringParameters { Search = "fallback" };
        fallback.ApplyQueryStringParameters<NameDto>(fallbackParameters);

        Assert.AreEqual("fallback", fallbackParameters.FullTextSearch);
        Assert.AreEqual("fallback", fallback.SearchFields[nameof(SampleEntity.Name)]);

        var explicitSearch = new TestSpecification<SampleEntity>();
        explicitSearch.ApplyQueryStringParameters<NameDto>(new QueryStringParameters { Search = "fallback", FullTextSearch = "explicit" });
        Assert.AreEqual("explicit", explicitSearch.SearchFields[nameof(SampleEntity.Name)]);

        var disabled = new TestSpecification<SampleEntity>();
        disabled.ApplyQueryStringParameters<NameDto>(new QueryStringParameters { Search = "fallback" }, useSearchAsFallback: false);
        Assert.IsNull(disabled.SearchFields);
    }

    [TestMethod]
    [TestCategory("TC-E04")]
    public void ApplyQueryStringParameters_UnmappedDto_LeavesSearchAndOrderUnset()
    {
        var specification = new TestSpecification<SampleEntity>();

        specification.ApplyQueryStringParameters<UnmappedDto>(new QueryStringParameters { OrderBy = "Unmapped asc", FullTextSearch = "term" });

        Assert.IsNull(specification.SearchFields);
        Assert.IsNull(specification.OrderByWithQueryString);
        Assert.IsTrue(specification.IsPagingEnabled);
    }

    [TestMethod]
    [TestCategory("TC-E01")]
    public void Serialize_ParametersAndRanges_PreservesPublicJsonValues()
    {
        const string parameterJson = "{\"PageNumber\":3,\"PageSize\":2,\"OrderBy\":\"Name desc\",\"Search\":\"one\",\"FullTextSearch\":\"two\"}";
        var parameters = JsonSerializer.Deserialize<QueryStringParameters>(parameterJson)!;
        Assert.AreEqual(parameterJson, JsonSerializer.Serialize(parameters));

        const string dateJson = "{\"Start\":\"2026-01-02\",\"End\":null}";
        var dates = JsonSerializer.Deserialize<DateRange>(dateJson)!;
        Assert.AreEqual(new DateOnly(2026, 1, 2), dates.Start);
        Assert.AreEqual(dateJson, JsonSerializer.Serialize(dates));

        const string numberJson = "{\"Start\":null,\"End\":12.5}";
        var numbers = JsonSerializer.Deserialize<NumberRange>(numberJson)!;
        Assert.AreEqual(12.5m, numbers.End);
        Assert.AreEqual(numberJson, JsonSerializer.Serialize(numbers));
    }

    private static void VerifyMappings(bool reverse)
    {
        Action[] checks =
        [
            () => VerifyMapping<SampleEntity, NameDto>(nameof(SampleEntity.Name)),
            () => VerifyMapping<SampleEntity, TitleDto>(nameof(SampleEntity.Title)),
            () => VerifyMapping<ContainerEntity, NameDto>($"{nameof(ContainerEntity.SampleEntity)}.{nameof(SampleEntity.Name)}")
        ];

        foreach (var check in reverse ? checks.Reverse() : checks)
        {
            check();
        }
    }

    private static void VerifyMapping<TEntity, TDto>(string expectedField)
        where TEntity : Poyraz.EntityFramework.Abstractions.IEntity
        where TDto : class
    {
        var specification = new TestSpecification<TEntity>();
        specification.ApplyQueryStringParameters<TDto>(new QueryStringParameters { OrderBy = "Label asc", FullTextSearch = "value" });

        Assert.AreEqual($"{expectedField} asc", specification.OrderByWithQueryString);
        Assert.HasCount(1, specification.SearchFields);
        Assert.AreEqual("value", specification.SearchFields[expectedField]);
    }
}
