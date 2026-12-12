using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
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

    [TestMethod, TestCategory("TC-ERR11")]
    public async Task ApplySpecification_SplitQueryParentsChange_PropagatesConcurrencyException()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        var token = timeout.Token;
        var specification = new TestSpecification(row => row.Detail == "blue").Ascending().IncludeChildren();

        var commands = new CommandCounter();
        await using var control = Database.CreateContext(interceptor: commands);
        var unchanged = await control.Records.ApplySpecification(specification).ToArrayAsync(token);
        Assert.AreEqual(2, commands.Count);
        Assert.HasCount(1, unchanged);
        Assert.AreEqual(2L, unchanged[0].Id);
        CollectionAssert.AreEquivalent(new long[] { 21, 22 }, unchanged[0].Children.Select(child => child.Id).ToArray());

        var change = new ChangeParentBeforeChildQuery(Database);
        await using var reader = Database.CreateContext(interceptor: change);
        await Assert.ThrowsExactlyAsync<DbQueryConcurrencyException>(() =>
            reader.Records.ApplySpecification(specification).ToArrayAsync(token));

        Assert.AreEqual(2, change.ReaderCount);
        var parents = await Database.Context.Records.Where(row => row.Detail == "blue")
            .OrderBy(row => row.Id).Select(row => row.Id).ToArrayAsync(token);
        CollectionAssert.AreEqual(new long[] { 1, 2 }, parents);
    }

    private sealed class ChangeParentBeforeChildQuery(TestDatabase database) : DbCommandInterceptor
    {
        internal int ReaderCount { get; private set; }

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (++ReaderCount == 2)
            {
                // The reader already has parent 2. The repeated filter will now return child 11 first.
                Assert.AreEqual(2L, eventData.Context!.ChangeTracker.Entries<Record>().Single().Entity.Id);
                await using var writer = database.CreateContext();
                var updated = await writer.Records.Where(row => row.Id == 1 && row.Detail == "red")
                    .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.Detail, "blue"), cancellationToken);
                Assert.AreEqual(1, updated);
            }

            return result;
        }
    }
}
