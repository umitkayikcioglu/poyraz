using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Poyraz.EntityFramework.Integration.Tests;

[TestClass]
public sealed class TransactionTests : DatabaseTest
{
    [TestMethod, TestCategory("TC-023")]
    public async Task ExecuteAsync_Success_CommitsExactlyOnce()
    {
        var attempts = 0;
        await ResilientTransaction.New(Database.Context).ExecuteAsync(async () =>
        {
            attempts++;
            Database.Context.Add(TestDatabase.NewRecord(9000));
            await Database.Context.SaveChangesAsync();
        });
        await using var verification = Database.CreateContext();
        Assert.AreEqual(1, attempts);
        Assert.AreEqual(1, await verification.Records.CountAsync(row => row.Id == 9000));
    }

    [TestMethod, TestCategory("TC-023")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task ExecuteAsync_ActionFailure_RollsBackAndPropagatesOriginalException(bool cancellation)
    {
        Exception original = cancellation ? new OperationCanceledException("Action cancelled.") : new InvalidOperationException("Non-transient test failure.");
        var observed = await Assert.ThrowsAsync<Exception>(() => ResilientTransaction.New(Database.Context).ExecuteAsync(async () =>
        {
            Database.Context.Add(TestDatabase.NewRecord(9001));
            await Database.Context.SaveChangesAsync();
            throw original;
        }));
        Assert.AreSame(original, observed);
        await using var verification = Database.CreateContext();
        Assert.IsFalse(await verification.Records.AnyAsync(row => row.Id == 9001));
    }

    [TestMethod, TestCategory("TC-023")]
    public async Task ExecuteAsync_TransientSentinel_RetriesOnceWithIndependentTransactions()
    {
        await using var context = Database.CreateContext(sql => sql.ExecutionStrategy(dependencies => new SentinelStrategy(dependencies)));
        var attempts = 0;
        await ResilientTransaction.New(context).ExecuteAsync(async () =>
        {
            attempts++;
            context.Add(TestDatabase.NewRecord(9010 + attempts));
            await context.SaveChangesAsync();
            if (attempts == 1)
                throw new TransientSentinelException();
        });
        await using var verification = Database.CreateContext();
        Assert.AreEqual(2, attempts);
        CollectionAssert.AreEqual(new long[] { 9012 }, await verification.Records.Where(row => row.Id >= 9011).Select(row => row.Id).ToArrayAsync());
    }

    private sealed class TransientSentinelException : Exception;
    private sealed class SentinelStrategy(ExecutionStrategyDependencies dependencies) : ExecutionStrategy(dependencies, 1, TimeSpan.Zero)
    {
        protected override bool ShouldRetryOn(Exception exception) => exception is TransientSentinelException;
    }
}
