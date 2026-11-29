using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Poyraz.Helpers.Primitives.Unit.Tests;

[TestClass]
public sealed class ErrorSerializationTests
{
    [TestMethod]
    [TestCategory("TC-010")]
    public void Equals_SameAndDifferentCodes_UsesCodeIndependentlyOfValues()
    {
        Error first = new("E", new[] { "first" });
        Error sameCode = new("E", new[] { "second" });
        Error differentCode = new("F", new[] { "first" });

        Assert.IsTrue(first.Equals(sameCode));
        Assert.IsTrue(first == sameCode);
        Assert.IsFalse(first != sameCode);
        Assert.IsFalse(first.Equals(differentCode));
        Assert.IsFalse(first == differentCode);
        Assert.IsTrue(first != differentCode);
        string code = first;
        Assert.AreEqual("E", code);
    }

    [TestMethod]
    [TestCategory("TC-010")]
    public void Equals_NullOperands_OperatorsRemainNullSafe()
    {
        Error? missing = null;
        Error? alsoMissing = null;
        Error present = new("E");

        Assert.IsTrue(missing == alsoMissing);
        Assert.IsFalse(missing != alsoMissing);
        Assert.IsFalse(missing == present);
        Assert.IsFalse(present == missing);
        Assert.IsTrue(missing != present);
        Assert.IsTrue(present != missing);
    }

    [TestMethod]
    [TestCategory("TC-010")]
    public void Error_ObjectValues_ConvertsValuesAndPreservesAbsentValues()
    {
        Error converted = new("E", new object[] { "value", 42 });
        Error empty = new("E", Array.Empty<object>());

        CollectionAssert.AreEqual(new[] { "value", "42" }, converted.Values);
        Assert.IsNull(empty.Values);
        Assert.AreEqual("Error.NullValue", Error.NullValues.Code);
        CollectionAssert.AreEqual(new[] { "The specified result value is null" }, Error.NullValues.Values);
    }

    [TestMethod]
    [TestCategory("TC-010")]
    public void ErrorSerialize_CodeAndValues_PreservesWireContract()
    {
        Result result = Result.Failure(new[] { new Error("E", new[] { "42" }), new Error("F") });

        using JsonDocument serialized = JsonDocument.Parse(result.ErrorSerialize());
        JsonElement root = serialized.RootElement;

        Assert.AreEqual(JsonValueKind.Array, root.ValueKind);
        Assert.AreEqual(2, root.GetArrayLength());
        CollectionAssert.AreEquivalent(new[] { "Code", "Values" }, root[0].EnumerateObject().Select(p => p.Name).ToArray());
        Assert.AreEqual("E", root[0].GetProperty("Code").GetString());
        Assert.AreEqual("42", root[0].GetProperty("Values")[0].GetString());
        Assert.AreEqual("F", root[1].GetProperty("Code").GetString());
        Assert.AreEqual(JsonValueKind.Null, root[1].GetProperty("Values").ValueKind);
    }

    [TestMethod]
    [TestCategory("TC-010")]
    public void ErrorDeserialize_CaseInsensitiveFields_ReconstructsCodeAndValues()
    {
        Error[] errors = Result.ErrorDeserialize("[{\"code\":\"E\",\"values\":[\"42\"]}]");

        Assert.HasCount(1, errors);
        Assert.AreEqual("E", errors[0].Code);
        CollectionAssert.AreEqual(new[] { "42" }, errors[0].Values);
    }

    [TestMethod]
    [TestCategory("TC-010")]
    public void ErrorDeserialize_SerializedErrors_RoundTripsValuesAndMissingValues()
    {
        Error[] errors = [new("E", new[] { "42", "quoted \"value\"" }), new("F")];

        Error[] restored = Result.ErrorDeserialize(Result.Failure(errors).ErrorSerialize());

        CollectionAssert.AreEqual(errors.Select(error => error.Code).ToArray(), restored.Select(error => error.Code).ToArray());
        CollectionAssert.AreEqual(errors[0].Values, restored[0].Values);
        Assert.IsNull(restored[1].Values);
    }

    [TestMethod]
    [TestCategory("TC-ERR02")]
    [DataRow("plain error")]
    [DataRow("[")]
    [DataRow("null")]
    [DataRow("")]
    [DataRow(" [{\"Code\":\"E\",\"Values\":[\"42\"]}]")]
    [DataRow("{\"Code\":\"E\"}")]
    public void ErrorDeserialize_InvalidOrPrefixedInput_PreservesWholeInputAsCode(string input)
    {
        Error[] errors = Result.ErrorDeserialize(input);

        Assert.HasCount(1, errors);
        Assert.AreEqual(input, errors[0].Code);
        Assert.IsNull(errors[0].Values);
    }

    [TestMethod]
    [TestCategory("TC-ERR02")]
    public void ErrorDeserialize_EmptyArray_ReturnsNoErrors()
    {
        Assert.IsEmpty(Result.ErrorDeserialize("[]"));
    }
}
