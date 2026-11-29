using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Poyraz.Helpers.Primitives.Unit.Tests;

[TestClass]
[TestCategory("TC-012")]
public sealed class ResultExtensionsTests
{
    [TestMethod]
    [DataRow(true, true)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    public void Ensure_StateAndPredicate_PreservesResultOrReportsNewError(bool success, bool accepted)
    {
        Result<int> source = CreateSource(success);
        Error error = new("predicate.failed");
        int calls = 0;

        Result<int> actual = source.Ensure(value =>
        {
            calls++;
            Assert.AreEqual(7, value);
            return accepted;
        }, error);

        Assert.AreEqual(success ? 1 : 0, calls);
        if (success && !accepted)
        {
            Assert.IsTrue(actual.IsFailure);
            Assert.AreSame(error, actual.Errors.Single());
        }
        else
        {
            Assert.AreSame(source, actual);
        }
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Map_EitherState_MapsOnlySuccessAndRetainsFailureErrors(bool success)
    {
        Result<int> source = CreateSource(success);
        int calls = 0;

        Result<string> actual = source.Map(value =>
        {
            calls++;
            Assert.AreEqual(7, value);
            return "mapped";
        });

        Assert.AreEqual(success ? 1 : 0, calls);
        Assert.AreEqual(success, actual.IsSuccess);
        if (success)
            Assert.AreEqual("mapped", actual.Data);
        else
            Assert.AreSame(source.Errors, actual.Errors);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OnSuccess_ResultFactory_UsesCallbackResultOnlyOnSuccess(bool success)
    {
        Result source = CreateSource(success);
        Result callbackResult = Result.Failure("callback.failed");
        int calls = 0;
        Func<Result> callback = () => { calls++; return callbackResult; };

        Result actual = source.OnSuccess(callback);

        Assert.AreEqual(success ? 1 : 0, calls);
        Assert.AreSame(success ? callbackResult : source, actual);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OnSuccess_Action_ExecutesOnlyOnSuccessAndReturnsExpectedState(bool success)
    {
        Result source = CreateSource(success);
        int calls = 0;
        Action callback = () => calls++;

        Result actual = source.OnSuccess(callback);

        Assert.AreEqual(success ? 1 : 0, calls);
        Assert.AreEqual(success, actual.IsSuccess);
        if (success)
            Assert.AreSame(Error.None, actual.Errors.Single());
        else
            Assert.AreSame(source, actual);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OnSuccess_DataAction_PassesDataOnlyOnSuccess(bool success)
    {
        Result<int> source = CreateSource(success);
        int calls = 0;
        Action<int> callback = value => { calls++; Assert.AreEqual(7, value); };

        Result actual = source.OnSuccess(callback);

        Assert.AreEqual(success ? 1 : 0, calls);
        Assert.AreEqual(success, actual.IsSuccess);
        if (success)
            Assert.AreSame(Error.None, actual.Errors.Single());
        else
            Assert.AreSame(source, actual);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OnSuccess_ValueFactory_WrapsValueOnlyOnSuccess(bool success)
    {
        Result source = CreateSource(success);
        int calls = 0;
        Func<string> callback = () => { calls++; return "new value"; };

        Result<string> actual = source.OnSuccess(callback);

        Assert.AreEqual(success ? 1 : 0, calls);
        Assert.AreEqual(success, actual.IsSuccess);
        if (success)
            Assert.AreEqual("new value", actual.Data);
        else
            Assert.AreSame(source.Errors, actual.Errors);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OnSuccess_DataToResult_PassesDataAndPreservesCallbackResult(bool success)
    {
        Result<int> source = CreateSource(success);
        Result callbackResult = Result.Failure("callback.failed");
        int calls = 0;
        Func<int, Result> callback = value =>
        {
            calls++;
            Assert.AreEqual(7, value);
            return callbackResult;
        };

        Result actual = source.OnSuccess(callback);

        Assert.AreEqual(success ? 1 : 0, calls);
        if (success)
            Assert.AreSame(callbackResult, actual);
        else
        {
            Assert.IsTrue(actual.IsFailure);
            Assert.AreSame(source.Errors, actual.Errors);
        }
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OnSuccess_GenericResultFactory_PreservesCallbackResultAndFailureErrors(bool success)
    {
        Result source = CreateSource(success);
        Result<string> callbackResult = Result.Success("new value");
        int calls = 0;
        Func<Result<string>> callback = () => { calls++; return callbackResult; };

        Result<string> actual = source.OnSuccess(callback);

        Assert.AreEqual(success ? 1 : 0, calls);
        if (success)
            Assert.AreSame(callbackResult, actual);
        else
        {
            Assert.IsTrue(actual.IsFailure);
            Assert.AreSame(source.Errors, actual.Errors);
        }
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OnSuccess_ResultInput_RewrapsDataForSuccessfulCallback(bool success)
    {
        Result<int> source = CreateSource(success);
        Result<string> callbackResult = Result.Success("new value");
        int calls = 0;
        Func<Result<int>, Result<string>> callback = value =>
        {
            calls++;
            Assert.AreNotSame(source, value);
            Assert.IsTrue(value.IsSuccess);
            Assert.AreEqual(7, value.Data);
            return callbackResult;
        };

        Result<string> actual = source.OnSuccess(callback);

        Assert.AreEqual(success ? 1 : 0, calls);
        if (success)
            Assert.AreSame(callbackResult, actual);
        else
        {
            Assert.IsTrue(actual.IsFailure);
            Assert.AreSame(source.Errors, actual.Errors);
        }
    }

    [TestMethod]
    public void OnSuccess_ResultInputWithExplicitNullSuccess_CallbackReceivesNullValueFailure()
    {
        Result<string?> source = Result.Success<string?>(null);
        int calls = 0;
        Func<Result<string?>, Result<int>> callback = value =>
        {
            calls++;
            Assert.IsTrue(value.IsFailure);
            Assert.AreSame(Error.NullValues, value.Errors.Single());
            return Result.Success(42);
        };

        Result<int> actual = source.OnSuccess(callback);

        Assert.AreEqual(1, calls);
        Assert.AreEqual(42, actual.Data);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OnFailure_EitherState_InvokesOnlyForFailureAndKeepsOriginal(bool success)
    {
        Result source = CreateSource(success);
        int calls = 0;

        Result actual = source.OnFailure(() => calls++);

        Assert.AreEqual(success ? 0 : 1, calls);
        Assert.AreSame(source, actual);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OnBoth_Action_AlwaysReceivesAndReturnsOriginal(bool success)
    {
        Result source = CreateSource(success);
        int calls = 0;
        Action<Result> callback = value => { calls++; Assert.AreSame(source, value); };

        Result actual = source.OnBoth(callback);

        Assert.AreEqual(1, calls);
        Assert.AreSame(source, actual);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OnBoth_ValueFactory_AlwaysReceivesOriginalAndReturnsValue(bool success)
    {
        Result source = CreateSource(success);
        int calls = 0;
        Func<Result, string> callback = value =>
        {
            calls++;
            Assert.AreSame(source, value);
            return "observed";
        };

        string actual = source.OnBoth(callback);

        Assert.AreEqual(1, calls);
        Assert.AreEqual("observed", actual);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OnBoth_GenericValueFactory_AlwaysReceivesOriginalAndReturnsValue(bool success)
    {
        Result<int> source = CreateSource(success);
        int calls = 0;
        Func<Result<int>, string> callback = value =>
        {
            calls++;
            Assert.AreSame(source, value);
            return "observed";
        };

        string actual = source.OnBoth(callback);

        Assert.AreEqual(1, calls);
        Assert.AreEqual("observed", actual);
    }

    [TestMethod]
    [TestCategory("TC-027")]
    [DataRow(true)]
    [DataRow(false)]
    public void OnBoth_GenericResultFactory_SkipsFailureCallbackAndPropagatesErrors(bool success)
    {
        Result<int> source = CreateSource(success);
        Result<string> callbackResult = Result.Failure<string>("callback.failed");
        int calls = 0;
        Func<Result<int>, Result<string>> callback = value =>
        {
            calls++;
            Assert.AreSame(source, value);
            return callbackResult;
        };

        Result<string> actual = source.OnBoth(callback);

        Assert.AreEqual(success ? 1 : 0, calls);
        if (success)
            Assert.AreSame(callbackResult, actual);
        else
        {
            Assert.IsTrue(actual.IsFailure);
            Assert.AreSame(source.Errors, actual.Errors);
        }
    }

    [TestMethod]
    [TestCategory("TC-ERR08")]
    public void Callbacks_InvokedCallbackThrows_PropagatesSameException()
    {
        InvalidOperationException sentinel = new("sentinel callback exception");
        Result<int> success = Result.Success(7);
        Action[] operations =
        [
            () => Result.Ensure(7, _ => throw sentinel, new Error("E")),
            () => success.Ensure(_ => throw sentinel, new Error("E")),
            () => success.Map<int, string>(_ => throw sentinel),
            () => success.OnSuccess((Action)(() => throw sentinel)),
            () => success.OnSuccess((Action<int>)(_ => throw sentinel)),
            () => success.OnSuccess((Func<Result>)(() => throw sentinel)),
            () => success.OnSuccess((Func<string>)(() => throw sentinel)),
            () => success.OnSuccess((Func<int, Result>)(_ => throw sentinel)),
            () => success.OnSuccess((Func<Result<string>>)(() => throw sentinel)),
            () => success.OnSuccess((Func<Result<int>, Result<string>>)(_ => throw sentinel)),
            () => Result.Failure("E").OnFailure(() => throw sentinel),
            () => success.OnBoth((Action<Result>)(_ => throw sentinel)),
            () => ((Result)success).OnBoth((Func<Result, string>)(_ => throw sentinel)),
            () => success.OnBoth((Func<Result<int>, string>)(_ => throw sentinel)),
            () => success.OnBoth((Func<Result<int>, Result<string>>)(_ => throw sentinel))
        ];

        foreach (Action operation in operations)
        {
            Assert.AreSame(sentinel, Assert.ThrowsExactly<InvalidOperationException>(operation));
        }
    }

    [TestMethod]
    [TestCategory("TC-ERR08")]
    public void Callbacks_ShortCircuitedState_DoesNotInvokeThrowingCallbacks()
    {
        InvalidOperationException sentinel = new("must not be invoked");
        Result<int> failure = Result.Failure<int>("E");
        Result[] outcomes =
        [
            failure.Ensure(_ => throw sentinel, new Error("F")),
            failure.Map<int, string>(_ => throw sentinel),
            failure.OnSuccess((Action)(() => throw sentinel)),
            failure.OnSuccess((Action<int>)(_ => throw sentinel)),
            failure.OnSuccess((Func<Result>)(() => throw sentinel)),
            failure.OnSuccess((Func<string>)(() => throw sentinel)),
            failure.OnSuccess((Func<int, Result>)(_ => throw sentinel)),
            failure.OnSuccess((Func<Result<string>>)(() => throw sentinel)),
            failure.OnSuccess((Func<Result<int>, Result<string>>)(_ => throw sentinel)),
            failure.OnBoth((Func<Result<int>, Result<string>>)(_ => throw sentinel))
        ];

        foreach (Result outcome in outcomes)
        {
            Assert.IsTrue(outcome.IsFailure);
            Assert.AreSame(failure.Errors, outcome.Errors);
        }

        Result success = Result.Success();
        Assert.AreSame(success, success.OnFailure(() => throw sentinel));
    }

    private static Result<int> CreateSource(bool success) =>
        success ? Result.Success(7) : Result.Failure<int>(new Error("source.failed"));
}
