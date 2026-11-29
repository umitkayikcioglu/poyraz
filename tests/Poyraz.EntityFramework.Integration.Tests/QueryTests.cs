using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Poyraz.EntityFramework.Utilities;

namespace Poyraz.EntityFramework.Integration.Tests;

[TestClass]
public sealed class QueryTests : DatabaseTest
{
    [TestMethod, TestCategory("TC-014")]
    public async Task ApplySort_OrderingMatrix_ReturnsExpectedIds()
    {
        var query = Database.Context.Records.AsNoTracking();
        CollectionAssert.AreEqual(new long[] { 2, 3, 1, 4 }, await query.ApplySort<Record, RecordDto>(new()).Select(row => row.Id).ToArrayAsync());
        foreach (var order in new[] { $"{nameof(Record.Detail)} asc,{nameof(Record.Id)} desc", "dEtAiL ASC,iD DESC" })
            CollectionAssert.AreEqual(new long[] { 2, 3, 4, 1 }, await query.ApplySort<Record, RecordDto>(new() { OrderBy = order }).Select(row => row.Id).ToArrayAsync());
        CollectionAssert.AreEqual(new long[] { 4, 2, 3, 1 }, await query.ApplySort<Record, MappedDto>(new() { OrderBy = $"{nameof(MappedDto.Label)} desc" }).Select(row => row.Id).ToArrayAsync());
        CollectionAssert.AreEqual(new long[] { 2, 3, 1 }, await query.Where(row => row.Category != null)
            .ApplySort<Record, MappedDto>(new() { OrderBy = $"{nameof(MappedDto.CategoryLabel)} asc,{nameof(MappedDto.Id)} asc" }).Select(row => row.Id).ToArrayAsync());
        CollectionAssert.AreEqual(new long[] { 1, 2, 3, 4 }, await Database.Context.Set<PlainRecord>()
            .ApplySort<PlainRecord, RecordDto>(new()).Select(row => row.Id).ToArrayAsync());
    }

    [TestMethod, TestCategory("TC-015")]
    public async Task ApplyQueryStringParameters_SearchMatrix_PreservesMatchSets()
    {
        var fullText = new QueryStringParameters { FullTextSearch = "Alpha", OrderBy = nameof(Record.Id) };
        var fallback = new QueryStringParameters { Search = "Alpha", OrderBy = nameof(Record.Id) };
        foreach (var parameters in new[] { fullText, fallback })
        {
            var result = await Database.Context.Records.ApplyQueryStringParametersAsync(parameters, RecordDto.Projection);
            CollectionAssert.AreEqual(new long[] { 1, 3 }, result.Items.Select(row => row.Id).ToArray());
            Assert.AreEqual(2, result.TotalResults);
        }
        Assert.AreEqual("Alpha", fallback.FullTextSearch);
        var combined = await Database.Context.Records.ApplyQueryStringParametersAsync(
            new() { Search = "red", FullTextSearch = "Alpha", OrderBy = nameof(Record.Id) },
            RecordDto.Projection, [row => row.Detail]);
        CollectionAssert.AreEqual(new long[] { 1, 3, 4 }, combined.Items.Select(row => row.Id).ToArray());
        Assert.AreEqual(3, combined.TotalResults);
    }

    [TestMethod, TestCategory("TC-016")]
    [DataRow(2, new long[] { 2, 4 })]
    [DataRow(3, new long[] { })]
    public async Task ApplyQueryStringParameters_Pagination_PreservesTotalsAndProjection(int page, long[] expected)
    {
        var result = await Database.Context.Records.ApplyQueryStringParametersAsync(
            new() { OrderBy = nameof(Record.Name), PageNumber = page, PageSize = 2 }, RecordDto.Projection);
        CollectionAssert.AreEqual(expected, result.Items.Select(row => row.Id).ToArray());
        Assert.AreEqual(4, result.TotalResults);
        Assert.AreEqual(expected.Length, result.ResultsPerPage);
        if (page == 2)
            CollectionAssert.AreEqual(new[] { "Beta", "Gamma" }, result.Items.Select(row => row.Name).ToArray());
    }

    [TestMethod, TestCategory("TC-016")]
    public async Task ToResultList_ProjectionAndExplicitTotal_PreservesValues()
    {
        var query = Database.Context.Records.Where(row => row.Id == 1 || row.Id == 3).OrderBy(row => row.Id);
        var results = new[] { query.ToResultList(RecordDto.Projection), await query.ToResultListAsync(RecordDto.Projection),
            await query.ToResultListAsync(RecordDto.Projection, 99) };
        for (var index = 0; index < results.Length; index++)
        {
            CollectionAssert.AreEqual(new long[] { 1, 3 }, results[index].Items.Select(row => row.Id).ToArray());
            CollectionAssert.AreEqual(new[] { "Alpha", "Alphabet" }, results[index].Items.Select(row => row.Name).ToArray());
            Assert.AreEqual(index == 2 ? 99 : 2, results[index].TotalResults);
            Assert.AreEqual(2, results[index].ResultsPerPage);
        }
    }

    [TestMethod, TestCategory("TC-E06")]
    [DataRow("%")]
    [DataRow("_")]
    public async Task ApplyQueryStringParameters_LikeWildcards_PreservesPatternSemantics(string search)
    {
        var result = await Database.Context.Records.ApplyQueryStringParametersAsync(
            new() { Search = search, OrderBy = nameof(Record.Id) }, RecordDto.Projection, [row => row.Name]);
        CollectionAssert.AreEqual(new long[] { 1, 2, 3, 4 }, result.Items.Select(row => row.Id).ToArray());
    }

    [TestMethod, TestCategory("TC-015")]
    public async Task ApplyQueryStringParameters_NestedSearchField_ExecutesServerSide()
    {
        var result = await Database.Context.Records.Where(row => row.Category != null).ApplyQueryStringParametersAsync(
            new() { Search = "Eta", OrderBy = nameof(Record.Id) }, RecordDto.Projection, [row => row.Category!.Name]);
        CollectionAssert.AreEqual(new long[] { 1, 2, 3 }, result.Items.Select(row => row.Id).ToArray());
    }
}
