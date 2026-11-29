using Microsoft.VisualStudio.TestTools.UnitTesting;
using Poyraz.EntityFramework.Utilities;

namespace Poyraz.EntityFramework.Unit.Tests;

[TestClass]
public sealed class QueryableHelpersTests
{
    [TestMethod]
    [TestCategory("TC-E02")]
    public void OptionalHelpers_NullParameters_ReturnOriginalQuery()
    {
        IQueryable<SampleEntity> query = new[] { new SampleEntity { Id = 1 } }.AsQueryable();

        Assert.AreSame(query, query.ApplyPagination(null!));
        Assert.AreSame(query, query.ApplySort<SampleEntity, NameDto>(null!));
        Assert.AreSame(query, query.ApplyRangeFilter(null!, row => row.Id));
    }

    [TestMethod]
    [TestCategory("TC-E02")]
    public void ApplyRangeFilter_EmptyRanges_ReturnOriginalQuery()
    {
        IQueryable<RangeRow> query = new[] { new RangeRow(1, null, null, null) }.AsQueryable();

        Assert.AreSame(query, query.ApplyRangeFilter(new DateRange(), row => row.Date));
        Assert.AreSame(query, query.ApplyRangeFilter(new DateRange(), row => row.Timestamp));
        Assert.AreSame(query, query.ApplyRangeFilter(new NumberRange(), row => row.Amount));
    }

    [TestMethod]
    [TestCategory("TC-ERR04")]
    public void ApplyRangeFilter_UnsupportedContract_ThrowsInvalidOperation()
    {
        IQueryable<SampleEntity> query = new[] { new SampleEntity { Id = 1 } }.AsQueryable();

        var invalidSelector = Assert.ThrowsExactly<InvalidOperationException>(() =>
            query.ApplyRangeFilter(new DateRange { Start = new DateOnly(2026, 1, 1) }, row => row.Name));
        var invalidRange = Assert.ThrowsExactly<InvalidOperationException>(() =>
            query.ApplyRangeFilter(new UnsupportedRange(), row => row.Id));

        Assert.AreEqual("Unsupported property type.", invalidSelector.Message);
        Assert.AreEqual("Unsupported property type.", invalidRange.Message);
    }

    [TestMethod]
    [DataRow(true, true, new int[] { 2, 3 })]
    [DataRow(true, false, new int[] { 2, 3, 4 })]
    [DataRow(false, true, new int[] { 1, 2, 3 })]
    [TestCategory("TC-017")]
    public void ApplyRangeFilter_DateOnlyBounds_FiltersNullableAndNonNullableValues(bool hasStart, bool hasEnd, int[] expected)
    {
        var day = new DateOnly(2026, 4, 5);
        var rows = new[]
        {
            new RangeRow(1, day.AddDays(-1), null, null),
            new RangeRow(2, day, null, null),
            new RangeRow(3, day.AddDays(1), null, null),
            new RangeRow(4, day.AddDays(2), null, null),
            new RangeRow(5, null, null, null)
        }.AsQueryable();
        var range = new DateRange { Start = hasStart ? day : null, End = hasEnd ? day.AddDays(1) : null };

        var nullable = rows.ApplyRangeFilter(range, row => row.Date).Select(row => row.Id).ToArray();
        var nonNullable = rows.Where(row => row.Date.HasValue)
            .ApplyRangeFilter(range, row => row.Date!.Value).Select(row => row.Id).ToArray();

        CollectionAssert.AreEqual(expected, nullable);
        CollectionAssert.AreEqual(expected, nonNullable);
    }

    [TestMethod]
    [DataRow(true, true, new int[] { 2, 3, 4 })]
    [DataRow(true, false, new int[] { 2, 3, 4, 5 })]
    [DataRow(false, true, new int[] { 1, 2, 3, 4 })]
    [TestCategory("TC-017")]
    public void ApplyRangeFilter_DateTimeBounds_UsesIstanbulDayIncludingLastTick(bool hasStart, bool hasEnd, int[] expected)
    {
        var day = new DateOnly(2026, 4, 5);
        var start = new DateTime(2026, 4, 4, 21, 0, 0, DateTimeKind.Utc);
        var end = start.AddDays(1).AddTicks(-1);
        var rows = new[]
        {
            new RangeRow(1, null, start.AddTicks(-1), null),
            new RangeRow(2, null, start, null),
            new RangeRow(3, null, start.AddHours(12), null),
            new RangeRow(4, null, end, null),
            new RangeRow(5, null, end.AddTicks(1), null),
            new RangeRow(6, null, null, null)
        }.AsQueryable();
        var range = new DateRange { Start = hasStart ? day : null, End = hasEnd ? day : null };

        var nullable = rows.ApplyRangeFilter(range, row => row.Timestamp).Select(row => row.Id).ToArray();
        var nonNullable = rows.Where(row => row.Timestamp.HasValue)
            .ApplyRangeFilter(range, row => row.Timestamp!.Value).Select(row => row.Id).ToArray();

        CollectionAssert.AreEqual(expected, nullable);
        CollectionAssert.AreEqual(expected, nonNullable);
    }

    [TestMethod]
    [DataRow(true, true, new int[] { 2, 3 })]
    [DataRow(true, false, new int[] { 2, 3, 4 })]
    [DataRow(false, true, new int[] { 1, 2, 3 })]
    [TestCategory("TC-018")]
    public void ApplyRangeFilter_DecimalBounds_FiltersNullableAndNonNullableValues(bool hasStart, bool hasEnd, int[] expected)
    {
        var rows = new[]
        {
            new RangeRow(1, null, null, 0.99m),
            new RangeRow(2, null, null, 1m),
            new RangeRow(3, null, null, 2m),
            new RangeRow(4, null, null, 2.01m),
            new RangeRow(5, null, null, null)
        }.AsQueryable();
        var range = new NumberRange { Start = hasStart ? 1m : null, End = hasEnd ? 2m : null };

        var nullable = rows.ApplyRangeFilter(range, row => row.Amount).Select(row => row.Id).ToArray();
        var nonNullable = rows.Where(row => row.Amount.HasValue)
            .ApplyRangeFilter(range, row => row.Amount!.Value).Select(row => row.Id).ToArray();

        CollectionAssert.AreEqual(expected, nullable);
        CollectionAssert.AreEqual(expected, nonNullable);
    }

    [TestMethod]
    [TestCategory("TC-016")]
    public void ToResultList_ProjectedRows_PreservesItemsAndCounts()
    {
        IQueryable<SampleEntity> query = new[]
        {
            new SampleEntity { Id = 1, Name = "first" },
            new SampleEntity { Id = 2, Name = "second" }
        }.AsQueryable();

        var result = query.ToResultList(row => new NameDto { Label = row.Name });
        var empty = query.Where(row => row.Id > 2).ToResultList(row => new NameDto { Label = row.Name });

        CollectionAssert.AreEqual(new[] { "first", "second" }, result.Items.Select(item => item.Label).ToArray());
        Assert.AreEqual(2, result.ResultsPerPage);
        Assert.AreEqual(2, result.TotalResults);
        Assert.HasCount(0, empty.Items);
        Assert.AreEqual(0, empty.ResultsPerPage);
        Assert.AreEqual(0, empty.TotalResults);
    }

    private sealed class UnsupportedRange : IRangeFilter;
    private sealed record RangeRow(int Id, DateOnly? Date, DateTime? Timestamp, decimal? Amount);
}
