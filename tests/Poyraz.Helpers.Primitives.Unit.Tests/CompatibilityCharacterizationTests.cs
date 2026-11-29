using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Poyraz.Helpers.Primitives.Unit.Tests;

[TestClass]
public sealed class CompatibilityCharacterizationTests
{
    [TestMethod]
    [TestCategory("TC-027")]
    [DataRow(true)]
    [DataRow(false)]
    public void GetResultWithoutData_EitherState_PreservesGenericWrapper(bool success)
    {
        Result<int> source = success ? Result.Success(42) : Result.Failure<int>("E");

        Result wrapper = source.GetResultWithoutData();

        Assert.IsInstanceOfType<Result<Result>>(wrapper);
        Assert.AreEqual(success, wrapper.IsSuccess);
        Assert.IsInstanceOfType<IResultWithData>(wrapper);
        if (success)
        {
            Assert.AreSame(source, ((IResultWithData)wrapper).GetData());
        }
        else
        {
            Assert.AreSame(source.Errors, wrapper.Errors);
            Assert.IsNull(((IResultWithData)wrapper).GetData());
        }
    }

    [TestMethod]
    [TestCategory("TC-E05")]
    public void Failure_EmptyOrNoneErrorArray_PreservesFailureDespiteSingleErrorInvariant()
    {
        foreach (Error[] errors in new[] { Array.Empty<Error>(), new[] { Error.None } })
        {
            Result result = Result.Failure(errors);
            Result<int> generic = Result.Failure<int>(errors);

            Assert.IsTrue(result.IsFailure);
            Assert.IsTrue(generic.IsFailure);
            Assert.AreSame(errors, result.Errors);
            Assert.AreSame(errors, generic.Errors);
        }
    }

    [TestMethod]
    [TestCategory("TC-E05")]
    public void Combine_EmptyInputs_ThrowsIndexOutOfRange()
    {
        Assert.ThrowsExactly<IndexOutOfRangeException>(() => Result.Combine<int>());
    }

    [TestMethod]
    [TestCategory("TC-E05")]
    public void Ensure_EmptyPredicateArray_ThrowsIndexOutOfRange()
    {
        (Func<int, bool> predicate, Error error)[] predicates = [];

        Assert.ThrowsExactly<IndexOutOfRangeException>(() => Result.Ensure(5, predicates));
    }

    [TestMethod]
    [TestCategory("TC-E05")]
    public void ResultList_NullItems_ThrowsNullReference()
    {
        Assert.ThrowsExactly<NullReferenceException>(() => new ResultList<int>(null!));
        Assert.ThrowsExactly<NullReferenceException>(() => new ResultList<int>(null!, 10));
    }

    [TestMethod]
    [TestCategory("TC-E05")]
    public void Equals_TypedNull_ThrowsNullReference()
    {
        Assert.ThrowsExactly<NullReferenceException>(() => new Error("E").Equals((Error)null!));
    }
}
