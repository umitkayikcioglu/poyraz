using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Poyraz.EntityFramework.Utilities;

namespace Poyraz.EntityFramework.Integration.Tests;

[TestClass]
public sealed class SpecificationTests : DatabaseTest
{
    [TestMethod, TestCategory("TC-019")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Specification_ComposedQuery_PreservesIncludesAndPaging(bool stringInclude)
    {
        var specification = new TestSpecification(row => row.Id <= 3).Descending().IncludeCategory(stringInclude).IncludeChildren().Page(1, 1);
        var records = await Database.Repository.Find(specification).ToArrayAsync();
        Assert.AreEqual(1, records.Length);
        Assert.AreEqual(2L, records[0].Id);
        Assert.AreEqual("Eta", records[0].Category!.Name);
        CollectionAssert.AreEquivalent(new long[] { 21, 22 }, records[0].Children.Select(child => child.Id).ToArray());
    }

    [TestMethod, TestCategory("TC-019")]
    public async Task Specification_ConflictingOrders_PreservesExistingPrecedence()
    {
        var specification = new TestSpecification().Descending().Ascending();
        CollectionAssert.AreEqual(new long[] { 1, 2, 3, 4 }, await Database.Repository.Find(specification).Select(row => row.Id).ToArrayAsync());
        specification.ApplyQueryStringParameters<RecordDto>(new() { OrderBy = $"{nameof(Record.Id)} desc" });
        CollectionAssert.AreEqual(new long[] { 4, 3, 2, 1 }, await Database.Context.Records.ApplySpecification(specification).Select(row => row.Id).ToArrayAsync());
    }

    [TestMethod, TestCategory("TC-019")]
    public async Task CountExcludePagingParameter_ReusedSpecification_DisablesPagingForLaterQueries()
    {
        var specification = new TestSpecification().Ascending().Page(1, 2);
        Assert.AreEqual(2, Database.Repository.Count(specification));
        Assert.AreEqual(4, Database.Repository.CountExcludePagingParameter(specification));
        Assert.IsFalse(specification.IsPagingEnabled);
        CollectionAssert.AreEqual(new long[] { 1, 2, 3, 4 }, await Database.Repository.Find(specification).Select(row => row.Id).ToArrayAsync());
    }

    [TestMethod, TestCategory("TC-019")]
    public async Task Specification_QueryStringSearch_ReturnsMatchingRows()
    {
        var specification = new TestSpecification();
        specification.ApplyQueryStringParameters<RecordDto>(new() { Search = "Alpha", OrderBy = nameof(Record.Id) });
        CollectionAssert.AreEqual(new long[] { 1, 3 }, await Database.Repository.Find(specification).Select(row => row.Id).ToArrayAsync());
    }
}
