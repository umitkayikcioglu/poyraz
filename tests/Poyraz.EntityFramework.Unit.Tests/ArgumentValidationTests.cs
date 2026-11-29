using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Poyraz.EntityFramework.Abstractions;

namespace Poyraz.EntityFramework.Unit.Tests;

[TestClass]
public sealed class ArgumentValidationTests
{
    [TestMethod]
    [TestCategory("TC-ERR08")]
    public void AddUnitOfWork_NullServices_ThrowsArgumentNull()
    {
        IServiceCollection services = null!;

        var error = Assert.ThrowsExactly<ArgumentNullException>(() => services.AddUnitOfWork<DbContext>());

        Assert.AreEqual("serviceCollection", error.ParamName);
    }

    [TestMethod]
    [TestCategory("TC-ERR08")]
    public void New_NullContext_ThrowsArgumentNull()
    {
        var error = Assert.ThrowsExactly<ArgumentNullException>(() => ResilientTransaction.New(null!));

        Assert.AreEqual("dbContext", error.ParamName);
    }

    [TestMethod]
    [TestCategory("TC-021")]
    public void AddUnitOfWork_ValidServices_RegistersScopedUnitOfWork()
    {
        IServiceCollection services = new ServiceCollection();

        var result = services.AddUnitOfWork<DbContext>();

        Assert.AreSame(services, result);
        var descriptor = services.Single(item => item.ServiceType == typeof(IUnitOfWork));
        Assert.AreEqual(ServiceLifetime.Scoped, descriptor.Lifetime);
        Assert.IsNotNull(descriptor.ImplementationType);
        CollectionAssert.AreEqual(new[] { typeof(DbContext) }, descriptor.ImplementationType.GenericTypeArguments);
    }
}
