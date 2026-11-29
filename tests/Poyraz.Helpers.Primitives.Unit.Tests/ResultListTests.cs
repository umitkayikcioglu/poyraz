using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Poyraz.Helpers.Primitives.Unit.Tests;

[TestClass]
[TestCategory("TC-013")]
public sealed class ResultListTests
{
    [TestMethod]
    public void ResultList_ExplicitAndImplicitConstruction_PreservesItemsAndMetadata()
    {
        int[] items = [4, 5];
        ResultList<int> explicitTotal = new(items, totalResults: 100);
        ResultList<int> inferredTotal = new(items);
        ResultList<int> implicitList = items;

        foreach (ResultList<int> list in new[] { explicitTotal, inferredTotal, implicitList })
        {
            Assert.AreSame(items, list.Items);
            Assert.AreEqual(2, list.ResultsPerPage);
        }

        Assert.AreEqual(100, explicitTotal.TotalResults);
        Assert.AreEqual(2, inferredTotal.TotalResults);
        Assert.AreEqual(2, implicitList.TotalResults);
        explicitTotal.TotalResults = 200;
        explicitTotal.ResultsPerPage = 25;
        Assert.AreEqual(200, explicitTotal.TotalResults);
        Assert.AreEqual(25, explicitTotal.ResultsPerPage);
    }

    [TestMethod]
    public void ResultList_EmptyItems_PreservesZeroCounts()
    {
        ResultList<int> list = Array.Empty<int>();

        Assert.IsEmpty(list.Items);
        Assert.AreEqual(0, list.TotalResults);
        Assert.AreEqual(0, list.ResultsPerPage);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ResultList_SerializedPopulatedOrEmpty_PreservesWireFields(bool empty)
    {
        int[] items = empty ? [] : [4, 5];
        ResultList<int> list = new(items);

        using JsonDocument serialized = JsonDocument.Parse(JsonSerializer.Serialize(list));
        JsonElement root = serialized.RootElement;

        CollectionAssert.AreEquivalent(new[] { "Items", "TotalResults", "ResultsPerPage" }, root.EnumerateObject().Select(p => p.Name).ToArray());
        CollectionAssert.AreEqual(items, root.GetProperty("Items").EnumerateArray().Select(item => item.GetInt32()).ToArray());
        Assert.AreEqual(items.Length, root.GetProperty("TotalResults").GetInt32());
        Assert.AreEqual(items.Length, root.GetProperty("ResultsPerPage").GetInt32());
    }
}
