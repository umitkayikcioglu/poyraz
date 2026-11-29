using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Poyraz.EntityFramework.Utilities;

namespace Poyraz.EntityFramework.Integration.Tests;

[TestClass]
public sealed class RangeFilterTests : DatabaseTest
{
    [TestMethod, TestCategory("TC-017")]
    [DataRow(true, true, new long[] { 2, 3 })]
    [DataRow(true, false, new long[] { 2, 3, 4 })]
    [DataRow(false, true, new long[] { 1, 2, 3 })]
    public async Task ApplyRangeFilter_DateOnlyBounds_ReturnsInclusiveValues(bool start, bool end, long[] expected)
    {
        var range = new DateRange { Start = start ? new DateOnly(2024, 1, 15) : null, End = end ? new DateOnly(2024, 1, 16) : null };
        var nullable = Database.Context.Set<DateRecord>().ApplyRangeFilter(range, row => row.Date);
        var required = Database.Context.Set<DateRecord>().Where(row => row.Id > 0).ApplyRangeFilter(range, row => row.RequiredDate);
        CollectionAssert.AreEqual(expected, await nullable.OrderBy(row => row.Id).Select(row => row.Id).ToArrayAsync());
        CollectionAssert.AreEqual(expected, await required.OrderBy(row => row.Id).Select(row => row.Id).ToArrayAsync());
    }

    [TestMethod, TestCategory("TC-017")]
    [DataRow(true, true, new long[] { 2, 3, 4 })]
    [DataRow(true, false, new long[] { 2, 3, 4, 5 })]
    [DataRow(false, true, new long[] { 1, 2, 3, 4 })]
    public async Task ApplyRangeFilter_IstanbulDateTimeBounds_PreservesInclusiveUtcWindow(bool start, bool end, long[] expected)
    {
        var range = new DateRange { Start = start ? new DateOnly(2024, 1, 15) : null, End = end ? new DateOnly(2024, 1, 15) : null };
        var nullable = Database.Context.Set<TimeRecord>().ApplyRangeFilter(range, row => row.Time);
        var required = Database.Context.Set<TimeRecord>().Where(row => row.Id > 0).ApplyRangeFilter(range, row => row.RequiredTime);
        CollectionAssert.AreEqual(expected, await nullable.OrderBy(row => row.Id).Select(row => row.Id).ToArrayAsync());
        CollectionAssert.AreEqual(expected, await required.OrderBy(row => row.Id).Select(row => row.Id).ToArrayAsync());
    }

    [TestMethod, TestCategory("TC-018")]
    [DataRow(true, true, new long[] { 2, 3, 4 })]
    [DataRow(true, false, new long[] { 2, 3, 4, 5 })]
    [DataRow(false, true, new long[] { 1, 2, 3, 4 })]
    public async Task ApplyRangeFilter_DecimalBounds_ReturnsInclusiveValues(bool start, bool end, long[] expected)
    {
        var range = new NumberRange { Start = start ? 10 : null, End = end ? 20 : null };
        var nullable = Database.Context.Set<NumberRecord>().ApplyRangeFilter(range, row => row.Number);
        var required = Database.Context.Set<NumberRecord>().Where(row => row.Id > 0).ApplyRangeFilter(range, row => row.RequiredNumber);
        CollectionAssert.AreEqual(expected, await nullable.OrderBy(row => row.Id).Select(row => row.Id).ToArrayAsync());
        CollectionAssert.AreEqual(expected, await required.OrderBy(row => row.Id).Select(row => row.Id).ToArrayAsync());
    }

    [TestMethod, TestCategory("TC-E03")]
    public async Task ApplyRangeFilter_EmptyOrReversedBounds_PreservesMatchSet()
    {
        Assert.AreEqual(5, await Database.Context.Set<DateRecord>().ApplyRangeFilter(new DateRange(), row => row.Date).CountAsync());
        Assert.AreEqual(6, await Database.Context.Set<TimeRecord>().ApplyRangeFilter(new DateRange(), row => row.Time).CountAsync());
        Assert.AreEqual(6, await Database.Context.Set<NumberRecord>().ApplyRangeFilter(new NumberRange(), row => row.Number).CountAsync());
        var reversedDate = new DateRange { Start = new(2024, 1, 16), End = new(2024, 1, 15) };
        Assert.AreEqual(0, await Database.Context.Set<DateRecord>().ApplyRangeFilter(reversedDate, row => row.Date).CountAsync());
        Assert.AreEqual(0, await Database.Context.Set<TimeRecord>().ApplyRangeFilter(reversedDate, row => row.Time).CountAsync());
        Assert.AreEqual(0, await Database.Context.Set<NumberRecord>().ApplyRangeFilter(new NumberRange { Start = 20, End = 10 }, row => row.Number).CountAsync());
    }
}
