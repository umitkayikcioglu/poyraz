# Poyraz.Helpers.Primitives

Use `Result` for operations that only report success or failure, `Result<T>` for a return value and `ResultList<TItem>` for paged data.

Version 11.x targets .NET 11. Use 10.x on .NET 10 and 8.x on .NET 8.

## Return and consume a result

```csharp
using System;
using Poyraz.Helpers.Primitives;

static Result<string> ValidateName(string? name) =>
    Result.Create(name)
        .Ensure(value => !string.IsNullOrWhiteSpace(value), new Error("Name.Empty"))
        .Map(value => value.Trim());

var result = ValidateName("  Ada  ");
if (result.IsSuccess)
    Console.WriteLine(result.Data);
else
    Console.WriteLine(result.ErrorSerialize());
```

Read `Data` only after checking `IsSuccess`. Accessing it on failure throws `InvalidOperationException`.

| Operation | Behavior |
|---|---|
| `Result.Success()` or `Result.Success(value)` | Return success with or without a value. |
| `Result.Failure(error)` or `Result.Failure<T>(errors)` | Return a failure with a message, an `Error` or an array of errors. |
| `Result.Create<T>(value)` or implicit conversion to `Result<T>` | A null value produces `Error.NullValues`. |
| `Result.Ensure(value, ...)` | Evaluate every supplied predicate and collect errors in order. |
| `Result.Combine(first, second)` | Return the first value on success or collect errors on failure. |

## Errors and JSON

`Error.Code` stores the first argument unchanged. It can be a message, a key your application resolves or a composite format string. Additional arguments populate `Values` as strings. The caller formats or translates the message.

```csharp
var error = new Error("User {0} was not found.", 42);
string template = error;                              // User {0} was not found.
string message = string.Format(template, error.Values); // User 42 was not found.

string json = Result.Failure(error).ErrorSerialize();
Error[] errors = Result.ErrorDeserialize(json);
```

`new Error("User.NotFound", "Missing user")` puts `"Missing user"` in `Values[0]`. A consumer displaying only `Code` sees `"User.NotFound"`. Equality compares codes. Plain text or malformed JSON passed to `ErrorDeserialize` becomes a single error containing the original input.

## Validation and callbacks

```csharp
var age = Result.Ensure(17,
    (value => value >= 18, new Error("Age.TooYoung")),
    (value => value <= 120, new Error("Age.TooHigh")));

var eligible = age.Map(value => value >= 18);
eligible.OnFailure(() => Console.WriteLine(eligible.ErrorSerialize()));
```

| Extension | When the callback runs |
|---|---|
| `Ensure` | On success. A failed predicate returns the supplied error. |
| `Map` | On success. The return value becomes the new payload. |
| `OnSuccess` | On success. Use it for a side effect or to chain an operation. |
| `OnFailure` | On failure. The method returns the original result. |
| `OnBoth` | On either outcome for actions and plain values. The overload returning `Result<TOut>` skips the callback on failure and preserves the errors. |

`GetResultWithoutData()` returns a `Result` whose runtime type is `Result<Result>`. A successful wrapper retains the original result as its payload.

## Pagination

```csharp
string[] pageItems = ["Ada", "Deniz"];
var page = new ResultList<string>(pageItems, totalResults: 500);
// Items contains two names, ResultsPerPage is 2 and TotalResults is 500.
```

Passing only an array, including through implicit conversion, sets both counts to its length. You can update `TotalResults` and `ResultsPerPage` after construction.
