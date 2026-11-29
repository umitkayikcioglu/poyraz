using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Poyraz.EntityFramework.Specifications;
using Poyraz.EntityFramework.Utilities;

namespace Poyraz.EntityFramework.Integration.Tests;

[TestClass]
public sealed class CancellationTests : DatabaseTest
{
    [TestMethod, TestCategory("TC-022")]
    [DataRow("single")]
    [DataRow("predicate")]
    [DataRow("rowGuid")]
    [DataRow("query")]
    [DataRow("projection")]
    [DataRow("save")]
    public async Task ExistingAsyncApis_PreCancelledToken_PropagateCancellation(string operation)
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        var token = source.Token;
        Database.Repository.Add(TestDatabase.NewRecord(9000));
        Func<Task> action = operation switch
        {
            "single" => () => Database.Repository.SingleAsync(new ByIdSpecification<Record>(2), token),
            "predicate" => () => Database.Repository.FindAsync(row => row.Id == 2, token),
            "rowGuid" => () => Database.Repository.FindByRowGuidAsync(TestDatabase.NewRecord(2).RowGuid, token),
            "query" => () => Database.Context.Records.ApplyQueryStringParametersAsync(new(), RecordDto.Projection, cancellationToken: token),
            "projection" => () => Database.Context.Records.ToResultListAsync(RecordDto.Projection, cancellationToken: token),
            "save" => () => Database.UnitOfWork.SaveChangesAsync(token),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };
        await Assert.ThrowsAsync<OperationCanceledException>(action);
        await using var verification = Database.CreateContext();
        Assert.IsFalse(await verification.Records.AnyAsync(row => row.Id == 9000));
    }
}
