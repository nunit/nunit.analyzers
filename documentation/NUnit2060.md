# NUnit2060

## Use Is.TypeOf for exact type comparisons

| Topic    | Value                                                                                                                                             |
| :------- | :------------------------------------------------------------------------------------------------------------------------------------------------ |
| Id       | NUnit2060                                                                                                                                         |
| Severity | Info                                                                                                                                              |
| Enabled  | True                                                                                                                                              |
| Category | Assertion                                                                                                                                         |
| Code     | [TypeOfConstraintAnalyzer](https://github.com/nunit/nunit.analyzers/blob/master/src/nunit.analyzers/TypeOfConstraint/TypeOfConstraintAnalyzer.cs) |

## Description

Use the `Is.TypeOf` constraint to check the exact runtime type of an object.

## Motivation

Comparing the result of `GetType()` with a `Type` makes the reader infer that the test
requires an exact type match. `Is.TypeOf` states that requirement directly, and can also
provide more descriptive failure messages. A derived type fails this check, even though
it would satisfy `Is.InstanceOf`.

```csharp
Assert.That(value.GetType(), Is.EqualTo(typeof(int)));
Assert.That(value.GetType(), Is.EqualTo(other.GetType()));
Assert.That(value.GetType(), Is.Not.EqualTo(typeof(string)));
```

## How to fix violations

The code fix passes the object directly to `Assert.That`. It uses `Is.TypeOf<T>()` for
`typeof(T)` when `T` is a valid generic type argument. Otherwise, it passes the original
type expression to `Is.TypeOf(expectedType)`. For example, when `T` has the
`allows ref struct` constraint, the fix uses `Is.TypeOf(typeof(T))`.

```csharp
Assert.That(value, Is.TypeOf<int>());
Assert.That(value, Is.TypeOf(other.GetType()));
Assert.That(value, Is.Not.Null.And.Not.TypeOf<string>());
```

Calling `GetType()` on null throws. The rewritten assertion fails on null instead.
For negated comparisons, the fix adds an explicit null check for reference types,
nullable value types and unconstrained type parameters because `Is.Not.TypeOf<T>()`
alone would pass on null.

If the declared type of `value` is an interface with unresolved static abstract or virtual
members, the analyzer skips the assertion. Using that interface as the type argument
to `Assert.That<T>` would cause compiler error CS8920.

With NUnit 5.1 or later, the analyzer skips known union values. `GetType()` returns the
type of the union itself, while `Is.TypeOf` checks the type of the value it contains.
Keep the original comparison if an `object` might hold a union and you need to check
the type of the union itself.

<!-- start generated config severity -->
## Configure severity

### Via ruleset file

Configure the severity per project, for more info see
[MSDN](https://learn.microsoft.com/en-us/visualstudio/code-quality/using-rule-sets-to-group-code-analysis-rules?view=vs-2022).

### Via .editorconfig file

```ini
# NUnit2060: Use Is.TypeOf for exact type comparisons
dotnet_diagnostic.NUnit2060.severity = chosenSeverity
```

where `chosenSeverity` can be one of `none`, `silent`, `suggestion`, `warning`, or `error`.

### Via #pragma directive

```csharp
#pragma warning disable NUnit2060 // Use Is.TypeOf for exact type comparisons
Code violating the rule here
#pragma warning restore NUnit2060 // Use Is.TypeOf for exact type comparisons
```

Or put this at the top of the file to disable all instances.

```csharp
#pragma warning disable NUnit2060 // Use Is.TypeOf for exact type comparisons
```

### Via attribute `[SuppressMessage]`

```csharp
[System.Diagnostics.CodeAnalysis.SuppressMessage("Assertion",
    "NUnit2060:Use Is.TypeOf for exact type comparisons",
    Justification = "Reason...")]
```
<!-- end generated config severity -->
