using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Poyraz.EntityFramework.Abstractions;
using Poyraz.EntityFramework.Utilities;

namespace Poyraz.EntityFramework.Integration.Tests;

// Link this file and SqlServerFixture.cs into the isolated net8/EF8 baseline probe.
// TC-028 compares observable results, including existing failures, across EF8 and EF10.
[TestClass]
public sealed class BaselineCompatibilityTests : DatabaseTest
{
    [TestMethod, TestCategory("TC-028")]
    public async Task FindByIdAsync_SingleKeyEntity_PreservesLookupResult()
    {
        var commands = new CommandCounter();
        await using var context = Database.CreateContext(interceptor: commands);
        var services = new ServiceCollection();
        services.AddScoped(_ => context);
        services.AddUnitOfWork<TestDbContext>();
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = provider.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUnitOfWork>().Repository<Record>();
        var result = await repository.FindByIdAsync(2L);
        Assert.IsNotNull(result);
        Assert.AreEqual(2L, result.Id);
        RecordOutcome("B1", "id=" + result.Id, commands.Count);
        Assert.AreEqual(1, commands.Count);
    }

    [TestMethod, TestCategory("TC-028")]
    public async Task ApplySpecification_GroupBySelectMany_PreservesTranslationFailure()
    {
        var commands = new CommandCounter();
        await using var context = Database.CreateContext(interceptor: commands);
        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => context.Records.ApplySpecification(new TestSpecification().Group()).ToArrayAsync());
        RecordOutcome("B2", exception.GetType().FullName!, commands.Count);
        Assert.AreEqual(0, commands.Count);
    }

    [TestMethod, TestCategory("TC-028")]
    [DataRow("int")]
    [DataRow("long")]
    [DataRow("double")]
    public async Task ApplyRangeFilter_NonDecimalSelectors_PreservesExpressionTypeFailure(string numericType)
    {
        var commands = new CommandCounter();
        await using var context = Database.CreateContext(interceptor: commands);
        var query = context.Set<PlainRecord>();
        var range = new NumberRange { Start = 1, End = 2 };
        Func<Task> execute = numericType switch
        {
            "int" => () => query.ApplyRangeFilter(range, row => row.Integer).ToArrayAsync(),
            "long" => () => query.ApplyRangeFilter(range, row => row.Id).ToArrayAsync(),
            "double" => () => query.ApplyRangeFilter(range, row => row.Double).ToArrayAsync(),
            _ => throw new ArgumentOutOfRangeException(nameof(numericType))
        };
        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(execute);
        RecordOutcome("B3-" + numericType, exception.GetType().FullName!, commands.Count);
        Assert.AreEqual(0, commands.Count);
    }

    [TestMethod, TestCategory("TC-028")]
    public async Task ApplySort_UnknownFieldOnNonAuditableEntity_PreservesNullQuery()
    {
        var commands = new CommandCounter();
        await using var context = Database.CreateContext(interceptor: commands);
        var result = context.Set<PlainRecord>().ApplySort<PlainRecord, RecordDto>(new() { OrderBy = "UnknownField asc" });
        Assert.IsNull(result);
        RecordOutcome("B4", "null-query", commands.Count);
        Assert.AreEqual(0, commands.Count);
    }

    private void RecordOutcome(string behavior, string outcome, int commands) =>
        TestContext.WriteLine($"BASELINE {behavior}: {outcome}; SQL commands={commands}");
}

internal sealed class CommandCounter : DbCommandInterceptor
{
    private int _count;
    internal int Count => Volatile.Read(ref _count);
    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    { Interlocked.Increment(ref _count); return result; }
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    { Interlocked.Increment(ref _count); return ValueTask.FromResult(result); }
    public override InterceptionResult<object> ScalarExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    { Interlocked.Increment(ref _count); return result; }
    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
    { Interlocked.Increment(ref _count); return ValueTask.FromResult(result); }
    public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    { Interlocked.Increment(ref _count); return result; }
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    { Interlocked.Increment(ref _count); return ValueTask.FromResult(result); }
}
