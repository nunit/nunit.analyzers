# NUnit1007

## The method has non-void return type, but no result is expected in ExpectedResult

| Topic    | Value                                                                                                                                          |
| :------- | :--------------------------------------------------------------------------------------------------------------------------------------------- |
| Id       | NUnit1007                                                                                                                                      |
| Severity | Error                                                                                                                                          |
| Enabled  | True                                                                                                                                           |
| Category | Structure                                                                                                                                      |
| Code     | [TestMethodUsageAnalyzer](https://github.com/nunit/nunit.analyzers/blob/master/src/nunit.analyzers/TestMethodUsage/TestMethodUsageAnalyzer.cs) |

## Description

The method has non-void return type, but no result is expected in ExpectedResult.

## Motivation

To prevent tests that will fail at runtime due to improper construction.

## How to fix violations

### Example Violation

```csharp
[TestCase(1)]
public string NUnit1007SampleTest(int inputValue)
{
    return "";
}
```

### Explanation

No `ExpectedResult` was defined, but the return type of the method in our sample is of type `string`, meaning it does
indeed return a result and we should use the `ExpectedResult` syntax in order to capture it.

### Fix

Either modify the `TestCase` to add an `ExpectedResult`:

```csharp
[TestCase(1, ExpectedResult = "")]
public string NUnit1007SampleTest(int inputValue)
{
    return "";
}
```

Or modify the return type of the test method to be `void`:

```csharp
[TestCase(1)]
public void NUnit1007SampleTest(int inputValue)
{
    Assert.That(inputValue, Is.EqualTo(1));
}
```

## Configure accepted return types

Starting with NUnit 5.1, a test host can register return types it runs itself through `TestHost.ReturnTypes`.
For example, the Unity Test Framework runs tests that return `IEnumerator` as coroutines.

```csharp
using System.Collections;
using NUnit.Framework;

public class PlayerTests
{
    [Test]
    public IEnumerator PlayerMoves()
    {
        yield return null;
    }
}
```

The analyzer cannot see which types the host registers at runtime. To allow the example above without
an `ExpectedResult`, add the following to `.editorconfig`.

```ini
[*.cs]
dotnet_diagnostic.NUnit1007.accepted_return_types = System.Collections.IEnumerator
```

Use fully qualified, case-sensitive type names. Separate multiple names with `|`, for example
`System.Collections.IEnumerator | MyHost.TestSequence`. Only exact matches are accepted.
By default, the list is empty.

For generic types, include the fully qualified name of each type argument. For example,
`System.Collections.Generic.IEnumerator<System.Object>` accepts `IEnumerator<object>` only.
A method returning `IEnumerator<string>` still triggers NUnit1007.

This setting only affects NUnit1007. It does not configure the test host or change how the analyzer
checks awaitable return types or explicit `ExpectedResult` values.

<!-- start generated config severity -->
## Configure severity

### Via ruleset file

Configure the severity per project, for more info see
[MSDN](https://learn.microsoft.com/en-us/visualstudio/code-quality/using-rule-sets-to-group-code-analysis-rules?view=vs-2022).

### Via .editorconfig file

```ini
# NUnit1007: The method has non-void return type, but no result is expected in ExpectedResult
dotnet_diagnostic.NUnit1007.severity = chosenSeverity
```

where `chosenSeverity` can be one of `none`, `silent`, `suggestion`, `warning`, or `error`.

### Via #pragma directive

```csharp
#pragma warning disable NUnit1007 // The method has non-void return type, but no result is expected in ExpectedResult
Code violating the rule here
#pragma warning restore NUnit1007 // The method has non-void return type, but no result is expected in ExpectedResult
```

Or put this at the top of the file to disable all instances.

```csharp
#pragma warning disable NUnit1007 // The method has non-void return type, but no result is expected in ExpectedResult
```

### Via attribute `[SuppressMessage]`

```csharp
[System.Diagnostics.CodeAnalysis.SuppressMessage("Structure",
    "NUnit1007:The method has non-void return type, but no result is expected in ExpectedResult",
    Justification = "Reason...")]
```
<!-- end generated config severity -->
