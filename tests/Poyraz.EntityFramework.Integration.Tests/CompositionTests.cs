using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Poyraz.EntityFramework.Abstractions;

namespace Poyraz.EntityFramework.Integration.Tests;

[TestClass]
public sealed class CompositionTests : DatabaseTest
{
    [TestMethod, TestCategory("TC-021")]
    public void AddUnitOfWork_ScopedResolution_PreservesServiceLifetimes()
    {
        var same = Database.Scope.ServiceProvider;
        using var otherScope = Database.Services.CreateScope();
        var other = otherScope.ServiceProvider;
        Assert.AreSame(Database.Context, same.GetRequiredService<TestDbContext>());
        Assert.AreSame(Database.UnitOfWork, same.GetRequiredService<IUnitOfWork>());
        Assert.AreSame(Database.Repository, Database.UnitOfWork.Repository<Record>());
        Assert.AreNotSame(Database.Context, other.GetRequiredService<TestDbContext>());
        Assert.AreNotSame(Database.UnitOfWork, other.GetRequiredService<IUnitOfWork>());
        Assert.AreNotSame(Database.Repository, other.GetRequiredService<IUnitOfWork>().Repository<Record>());
    }
}
