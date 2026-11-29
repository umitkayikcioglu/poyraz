using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Poyraz.Helpers.Primitives.Unit.Tests;

[TestClass]
public sealed class ResultTests
{
    [TestMethod]
    [TestCategory("TC-009")]
    public void Success_WithoutAndWithData_PreservesFlagsAndEmptyError()
    {
        Result result = Result.Success();
        Result<int> dataResult = Result.Success(42);

        Assert.IsTrue(result.IsSuccess);
        Assert.IsFalse(result.IsFailure);
        Assert.HasCount(1, result.Errors);
        Assert.AreSame(Error.None, result.Errors[0]);
        Assert.IsTrue(dataResult.IsSuccess);
        Assert.IsFalse(dataResult.IsFailure);
        Assert.AreEqual(42, dataResult.Data);
        Assert.AreEqual(42, ((IResultWithData)dataResult).GetData());
        Assert.AreSame(Error.None, dataResult.Errors.Single());
    }

    [TestMethod]
    [TestCategory("TC-009")]
    public void Failure_ErrorAndArrayOverloads_PreserveErrorsAndGuardData()
    {
        Error error = new("E");
        Error[] errors = [error, new("F")];
        Result[] failures =
        [
            Result.Failure(error), Result.Failure(errors),
            Result.Failure<int>(error), Result.Failure<int>(errors)
        ];

        foreach (Result failure in failures)
        {
            Assert.IsFalse(failure.IsSuccess);
            Assert.IsTrue(failure.IsFailure);
            Assert.AreSame(error, failure.Errors[0]);
        }

        Assert.AreSame(errors, failures[1].Errors);
        Assert.AreSame(errors, failures[3].Errors);
        Result<int> integerFailure = (Result<int>)failures[2];
        Assert.ThrowsExactly<InvalidOperationException>(() => integerFailure.Data);
        Assert.AreEqual(0, ((IResultWithData)integerFailure).GetData());
        Result<string> referenceFailure = Result.Failure<string>(error);
        Assert.ThrowsExactly<InvalidOperationException>(() => referenceFailure.Data);
        Assert.IsNull(((IResultWithData)referenceFailure).GetData());
    }

    [TestMethod]
    [TestCategory("TC-009")]
    public void Failure_StringOverloads_PreserveCodeAndFailureState()
    {
        Result result = Result.Failure("E");
        Result<int> generic = Result.Failure<int>("F");

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("E", result.Errors.Single().Code);
        Assert.IsNull(result.Errors[0].Values);
        Assert.IsTrue(generic.IsFailure);
        Assert.AreEqual("F", generic.Errors.Single().Code);
        Assert.ThrowsExactly<InvalidOperationException>(() => generic.Data);
    }

    [TestMethod]
    [TestCategory("TC-009")]
    public void Create_NullAndNonNullData_PreservesConversionContract()
    {
        Result<string?> explicitNullSuccess = Result.Success<string?>(null);
        Result<string?> nullCreated = Result.Create<string?>(null);
        Result<string?> implicitNull = (string?)null;
        Result<int> implicitInteger = 42;

        Assert.IsTrue(explicitNullSuccess.IsSuccess);
        Assert.IsNull(explicitNullSuccess.Data);
        Assert.IsNull(explicitNullSuccess.GetData());
        Assert.IsTrue(nullCreated.IsFailure);
        Assert.AreSame(Error.NullValues, nullCreated.Errors.Single());
        Assert.IsTrue(implicitNull.IsFailure);
        Assert.AreSame(Error.NullValues, implicitNull.Errors.Single());
        Assert.AreEqual(42, implicitInteger.Data);
        Assert.AreEqual("value", Result.Create("value").Data);
    }

    [TestMethod]
    [TestCategory("TC-011")]
    [DataRow(true)]
    [DataRow(false)]
    public void Ensure_SinglePredicate_PreservesValueOrSuppliedErrors(bool accepted)
    {
        int calls = 0;
        Error[] errors = [new("E1"), new("E2")];

        Result<int> result = Result.Ensure(5, value =>
        {
            calls++;
            Assert.AreEqual(5, value);
            return accepted;
        }, errors);

        Assert.AreEqual(1, calls);
        Assert.AreEqual(accepted, result.IsSuccess);
        if (accepted)
        {
            Assert.AreEqual(5, result.Data);
            Assert.AreSame(Error.None, result.Errors.Single());
        }
        else
        {
            Assert.AreSame(errors, result.Errors);
        }
    }

    [TestMethod]
    [TestCategory("TC-011")]
    public void Ensure_MultiplePredicates_EvaluatesAllInOrderAndAggregatesFailures()
    {
        List<int> order = [];
        Error first = new("E1");
        Error third = new("E3");

        Result<int> result = Result.Ensure(5,
            (value => { order.Add(1); Assert.AreEqual(5, value); return false; }, first),
            (value => { order.Add(2); Assert.AreEqual(5, value); return true; }, new Error("E2")),
            (value => { order.Add(3); Assert.AreEqual(5, value); return false; }, third));

        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, order);
        Assert.IsTrue(result.IsFailure);
        CollectionAssert.AreEqual(new[] { first, third }, result.Errors);
    }

    [TestMethod]
    [TestCategory("TC-011")]
    public void Combine_AllSuccess_KeepsFirstData()
    {
        Result<int> result = Result.Combine(Result.Success(10), Result.Success(20));

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(10, result.Data);
        Assert.AreSame(Error.None, result.Errors.Single());
    }

    [TestMethod]
    [TestCategory("TC-011")]
    public void Combine_MixedResults_PreservesErrorOrderAndDeduplicatesSameInstance()
    {
        Error first = new("E1");
        Error second = new("E2");

        Result<int> result = Result.Combine(
            Result.Success(10),
            Result.Failure<int>(new[] { first, Error.None }),
            Result.Failure<int>(second),
            Result.Failure<int>(first));

        Assert.IsTrue(result.IsFailure);
        CollectionAssert.AreEqual(new[] { first, second }, result.Errors);
    }

    [TestMethod]
    [TestCategory("TC-ERR01")]
    public void Failure_SingleEmptyCodeError_ThrowsInvalidOperation()
    {
        foreach (Error error in new[] { Error.None, new Error(string.Empty) })
        {
            Assert.ThrowsExactly<InvalidOperationException>(() => Result.Failure(error));
            Assert.ThrowsExactly<InvalidOperationException>(() => Result.Failure<int>(error));
        }

        Assert.ThrowsExactly<InvalidOperationException>(() => Result.Failure(string.Empty));
        Assert.ThrowsExactly<InvalidOperationException>(() => Result.Failure<int>(string.Empty));
    }
}
