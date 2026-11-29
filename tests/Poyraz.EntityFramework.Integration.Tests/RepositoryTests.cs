using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Poyraz.EntityFramework.Abstractions;
using Poyraz.EntityFramework.Specifications;

namespace Poyraz.EntityFramework.Integration.Tests;

[TestClass]
public sealed class RepositoryTests : DatabaseTest
{
    [TestMethod, TestCategory("TC-020")]
    public async Task Repository_CrudOperations_PreservePersistedState()
    {
        Database.Repository.Add(TestDatabase.NewRecord(100));
        Database.Repository.AddRange([TestDatabase.NewRecord(101), TestDatabase.NewRecord(102)]);
        Assert.AreEqual(3, await Database.UnitOfWork.SaveChangesAsync());
        await using (var verification = Database.CreateContext())
            CollectionAssert.AreEqual(new long[] { 100, 101, 102 }, await verification.Records.Where(row => row.Id >= 100).OrderBy(row => row.Id).Select(row => row.Id).ToArrayAsync());

        using (var scope = Database.Services.CreateScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            unitOfWork.Repository<Record>().Update(TestDatabase.NewRecord(100, "Changed"));
            Assert.AreEqual(1, await unitOfWork.SaveChangesAsync());
        }
        await using (var verification = Database.CreateContext())
            Assert.AreEqual("Changed", (await verification.Records.SingleAsync(row => row.Id == 100)).Name);

        using (var scope = Database.Services.CreateScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var repository = unitOfWork.Repository<Record>();
            repository.Remove(TestDatabase.NewRecord(100));
            repository.RemoveRange([TestDatabase.NewRecord(101), TestDatabase.NewRecord(102)]);
            Assert.AreEqual(3, await unitOfWork.SaveChangesAsync());
        }
        await using (var verification = Database.CreateContext())
            CollectionAssert.AreEqual(new long[] { 1, 2, 3, 4 }, await verification.Records.OrderBy(row => row.Id).Select(row => row.Id).ToArrayAsync());
    }

    [TestMethod, TestCategory("TC-020")]
    public async Task Repository_PredicateAndExternalIdLookups_PreserveExistingContract()
    {
        var repository = Database.Repository;
        Assert.AreEqual(2L, (await repository.FindAsync(row => row.Id == 2)).Id);
        Assert.IsNull(await repository.FindAsync(row => row.Id == 99));
        Assert.AreEqual(2L, (await repository.SingleAsync(new ByIdSpecification<Record>(2))).Id);
        Assert.AreEqual(2L, (await repository.SingleAsync(new ByIdSpecification<Record>(2, row => row.Category!))).Id);
        var known = TestDatabase.NewRecord(2).RowGuid;
        var missing = TestDatabase.NewRecord(99).RowGuid;
        Assert.AreEqual(2L, (await repository.FindByRowGuidAsync(known)).Id);
        Assert.IsNull(await repository.FindByRowGuidAsync(missing));
        Assert.AreEqual(2L, (await repository.SingleAsync(new ByRowGuidSpecification<Record>(known))).Id);
        Assert.AreEqual("Eta", (await repository.SingleAsync(new ByRowGuidSpecification<Record>(known, row => row.Category!))).Category!.Name);
        Assert.IsTrue(repository.Contains(row => row.Id == 2));
        Assert.IsFalse(repository.Contains(row => row.Id == 99));
        Assert.IsTrue(repository.Contains(new ByIdSpecification<Record>(2)));
        Assert.IsFalse(repository.Contains(new ByIdSpecification<Record>(99)));
        Assert.AreEqual(3, repository.Count(row => row.Id <= 3));
        Assert.AreEqual(4, repository.Count());
        Assert.AreEqual(4, repository.CountExcludePagingParameter());
        Assert.AreEqual(4, await repository.Find().CountAsync());
        Assert.AreEqual(4, await repository.AsQueryable().CountAsync());
        Assert.AreEqual(1, await repository.AsQueryable(row => row.Id == 2).CountAsync());
        Assert.AreEqual(2L, Database.UnitOfWork.GetId<Record>(known));
        Assert.IsNull(Database.UnitOfWork.GetId<Record>(missing));
        Assert.IsNull(Database.UnitOfWork.GetId<Record>(null));
        Assert.IsNull(Database.UnitOfWork.GetId<Record>(Guid.Empty));
    }

    [TestMethod, TestCategory("TC-ERR05")]
    public async Task Repository_InvalidCardinalityOrEntityType_PropagatesContractError()
    {
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => Database.Repository.SingleAsync(new ByIdSpecification<Record>(99)));
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => Database.Repository.SingleAsync(new FindSpecification<Record>(row => row.Id <= 2)));
        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => Database.UnitOfWork.Repository<PlainRecord>().FindByRowGuidAsync(Guid.Empty));
        Assert.AreEqual("T must implement IEntityWithExternalId to use this method.", exception.Message);
    }
}
