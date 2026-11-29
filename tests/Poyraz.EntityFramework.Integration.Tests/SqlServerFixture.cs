using System.Data;
using System.Linq.Expressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Poyraz.EntityFramework.Abstractions;
using Poyraz.EntityFramework.Attributes;
using Poyraz.EntityFramework.Specifications;
using Testcontainers.MsSql;

[assembly: DoNotParallelize]

namespace Poyraz.EntityFramework.Integration.Tests;

[TestClass]
public sealed class SqlServerAssembly
{
    internal static MsSqlContainer Container { get; } = CreateContainer();

    private static MsSqlContainer CreateContainer()
    {
        var builder = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
            .WithEnvironment("MSSQL_COLLATION", TestDatabase.Collation);
        // Explicit endpoint permits a deterministic unavailable-Docker check without stopping a developer's daemon.
        var endpoint = Environment.GetEnvironmentVariable("POYRAZ_TEST_DOCKER_ENDPOINT");
        if (!string.IsNullOrWhiteSpace(endpoint))
            builder = builder.WithDockerEndpoint(endpoint);
        return builder.Build();
    }

    [AssemblyInitialize]
    public static async Task StartAsync(TestContext context)
    {
        // Docker failures deliberately fail the suite; provider tests are mandatory.
        await Container.StartAsync(context.CancellationToken);
        context.WriteLine("SQL image: mcr.microsoft.com/mssql/server:2022-latest; compatibility 160; collation " + TestDatabase.Collation);
    }

    [AssemblyCleanup]
    public static async Task StopAsync() => await Container.DisposeAsync();
}

public abstract class DatabaseTest
{
    public TestContext TestContext { get; set; } = null!;
    protected TestDatabase Database { get; private set; } = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        Database = new TestDatabase(SqlServerAssembly.Container.GetConnectionString());
        await Database.InitializeAsync(TestContext.CancellationToken);
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        if (Database is not null)
            await Database.DisposeAsync();
    }
}

public sealed class TestDatabase : IAsyncDisposable
{
    internal const string Collation = "SQL_Latin1_General_CP1_CI_AS";
    private readonly string _connectionString;
    internal ServiceProvider Services { get; }
    internal IServiceScope Scope { get; }
    internal TestDbContext Context => Scope.ServiceProvider.GetRequiredService<TestDbContext>();
    internal IUnitOfWork UnitOfWork => Scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
    internal IRepository<Record> Repository => UnitOfWork.Repository<Record>();

    internal TestDatabase(string connectionString)
    {
        _connectionString = new SqlConnectionStringBuilder(connectionString)
        {
            InitialCatalog = "PoyrazTest_" + Guid.NewGuid().ToString("N")
        }.ConnectionString;
        var services = new ServiceCollection();
        services.AddDbContext<TestDbContext>(options => Configure(options));
        services.AddUnitOfWork<TestDbContext>();
        Services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        Scope = Services.CreateScope();
        _ = Context;
        _ = Repository;
        _ = UnitOfWork.Repository<PlainRecord>();
    }

    private void Configure(DbContextOptionsBuilder options, Action<SqlServerDbContextOptionsBuilder>? configureSql = null)
    {
        options.UseSqlServer(_connectionString, sql =>
        {
            sql.UseCompatibilityLevel(160);
            configureSql?.Invoke(sql);
        });
    }

    internal TestDbContext CreateContext(Action<SqlServerDbContextOptionsBuilder>? configureSql = null, IInterceptor? interceptor = null)
    {
        var options = new DbContextOptionsBuilder<TestDbContext>();
        Configure(options, configureSql);
        if (interceptor is not null)
            options.AddInterceptors(interceptor);
        return new TestDbContext(options.Options);
    }

    internal async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await Context.Database.EnsureCreatedAsync(cancellationToken);
        await VerifyConfigurationAsync(cancellationToken);
        var eta = new Category { Id = 1, Name = "Eta" };
        var zeta = new Category { Id = 2, Name = "Zeta" };
        Context.AddRange(
            NewRecord(1, "Alpha", "red", 3, zeta),
            NewRecord(2, "Beta", "blue", 1, eta, "Alpha"),
            NewRecord(3, "Alphabet", "green", 2, eta),
            NewRecord(4, "Gamma", "red", 4));
        Context.AddRange(new Child { Id = 11, RecordId = 1 }, new Child { Id = 21, RecordId = 2 },
            new Child { Id = 22, RecordId = 2 }, new Child { Id = 31, RecordId = 3 });
        Context.AddRange(Enumerable.Range(1, 4).Select(id => new PlainRecord { Id = id }));
        Context.Add(new DateRecord { Id = 0 });
        Context.AddRange(Enumerable.Range(1, 4).Select(id => new DateRecord
        {
            Id = id, Date = new DateOnly(2024, 1, 13 + id), RequiredDate = new DateOnly(2024, 1, 13 + id)
        }));
        var times = new[]
        {
            new DateTime(2024, 1, 14, 21, 0, 0, DateTimeKind.Utc).AddTicks(-1),
            new DateTime(2024, 1, 14, 21, 0, 0, DateTimeKind.Utc),
            new DateTime(2024, 1, 15, 12, 0, 0, DateTimeKind.Utc),
            new DateTime(2024, 1, 15, 21, 0, 0, DateTimeKind.Utc).AddTicks(-1),
            new DateTime(2024, 1, 15, 21, 0, 0, DateTimeKind.Utc)
        };
        Context.Add(new TimeRecord { Id = 0 });
        Context.AddRange(times.Select((value, index) => new TimeRecord { Id = index + 1, Time = value, RequiredTime = value }));
        Context.Add(new NumberRecord { Id = 0 });
        Context.AddRange(new[] { 9.99m, 10m, 15m, 20m, 20.01m }.Select((value, index) => new NumberRecord
        {
            Id = index + 1, Number = value, RequiredNumber = value
        }));
        await Context.SaveChangesAsync(cancellationToken);
        Context.ChangeTracker.Clear();
    }

    private async Task VerifyConfigurationAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var assembly = typeof(TestDatabase).Assembly;
        var resource = assembly.GetManifestResourceNames().Single(name => name.EndsWith(".ReadDatabaseConfiguration.sql", StringComparison.Ordinal));
        await using var stream = assembly.GetManifestResourceStream(resource)!;
        using var reader = new StreamReader(stream);
        command.CommandText = await reader.ReadToEndAsync(cancellationToken);
        command.Parameters.Add(new SqlParameter("@p0", SqlDbType.Bit) { Value = false });
        await using var result = await command.ExecuteReaderAsync(cancellationToken);
        Assert.IsTrue(await result.ReadAsync(cancellationToken));
        Assert.AreEqual((byte)160, result.GetByte(0));
        Assert.AreEqual(Collation, result.GetString(1));
        Assert.AreEqual(16, result.GetInt32(2), "The contract requires SQL Server 2022.");
    }

    internal static Record NewRecord(long id, string name = "New", string detail = "new", int day = 1,
        Category? category = null, string privateText = "hidden") => new()
        {
            Id = id, Name = name, Detail = detail, PrivateText = privateText,
            RowGuid = Guid.Parse($"00000000-0000-0000-0000-{id:000000000000}"),
            CreatedAt = new DateTime(2024, 1, day, 0, 0, 0, DateTimeKind.Utc), Category = category
        };

    public async ValueTask DisposeAsync()
    {
        Scope.Dispose();
        try
        {
            await using var context = CreateContext();
            await context.Database.EnsureDeletedAsync();
        }
        finally
        {
            await Services.DisposeAsync();
        }
    }
}

public sealed class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options)
{
    public DbSet<Record> Records => Set<Record>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.UseCollation(TestDatabase.Collation);
        model.Entity<Record>().HasOne(row => row.Category).WithMany().HasForeignKey(row => row.CategoryId);
        model.Entity<Record>().HasMany(row => row.Children).WithOne().HasForeignKey(child => child.RecordId);
        model.Entity<PlainRecord>();
        model.Entity<DateRecord>();
        model.Entity<TimeRecord>().Property(row => row.Time).HasColumnType("datetime2(7)");
        model.Entity<TimeRecord>().Property(row => row.RequiredTime).HasColumnType("datetime2(7)");
        model.Entity<NumberRecord>().Property(row => row.Number).HasPrecision(18, 2);
        model.Entity<NumberRecord>().Property(row => row.RequiredNumber).HasPrecision(18, 2);
        foreach (var entity in model.Model.GetEntityTypes())
            model.Entity(entity.ClrType).Property(nameof(IEntity.Id)).ValueGeneratedNever();
    }
}

public sealed class Record : IEntityWithExternalId, ISimpleAuditable
{
    public long Id { get; set; }
    public Guid RowGuid { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Name { get; set; } = "";
    public string Detail { get; set; } = "";
    public string PrivateText { get; set; } = "";
    public long? CategoryId { get; set; }
    public Category? Category { get; set; }
    public List<Child> Children { get; set; } = [];
}

public sealed class Category : IEntity { public long Id { get; set; } public string Name { get; set; } = ""; }
public sealed class Child : IEntity { public long Id { get; set; } public long RecordId { get; set; } }
public sealed class PlainRecord : IEntity { public long Id { get; set; } public int Integer { get; set; } public double Double { get; set; } }
public sealed class DateRecord : IEntity { public long Id { get; set; } public DateOnly? Date { get; set; } public DateOnly RequiredDate { get; set; } }
public sealed class TimeRecord : IEntity { public long Id { get; set; } public DateTime? Time { get; set; } public DateTime RequiredTime { get; set; } }
public sealed class NumberRecord : IEntity { public long Id { get; set; } public decimal? Number { get; set; } public decimal RequiredNumber { get; set; } }

public sealed class RecordDto
{
    public long Id { get; init; }
    public string Name { get; init; } = "";
    public string Detail { get; init; } = "";
    [NonSearch] public string PrivateText { get; init; } = "";
    internal static Expression<Func<Record, RecordDto>> Projection => row => new RecordDto
    {
        Id = row.Id, Name = row.Name, Detail = row.Detail, PrivateText = row.PrivateText
    };
}

public sealed class MappedDto
{
    public long Id { get; init; }
    [SortEntityField<Record>(nameof(Record.Name))] public string Label { get; init; } = "";
    [SortEntityField<Category>(nameof(Category.Name))] public string CategoryLabel { get; init; } = "";
}

internal sealed class TestSpecification(Expression<Func<Record, bool>>? criteria = null) : Specification<Record>(criteria)
{
    internal TestSpecification IncludeCategory(bool asString)
    {
        if (asString) AddInclude(nameof(Record.Category));
        else AddInclude(row => row.Category!);
        return this;
    }
    internal TestSpecification IncludeChildren() { AddInclude(row => row.Children); IsSplitQuery = true; return this; }
    internal TestSpecification Ascending() { ApplyOrderBy(row => row.Id); return this; }
    internal TestSpecification Descending() { ApplyOrderByDescending(row => row.Id); return this; }
    internal TestSpecification Page(int skip, int take) { ApplyPaging(skip, take); return this; }
    internal TestSpecification Group() { ApplyGroupBy(row => row.Detail); return this; }
}
