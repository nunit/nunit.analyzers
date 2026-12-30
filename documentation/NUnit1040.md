# NUnit1040

## A test with CancelAfter must use its CancellationToken

| Topic    | Value                                                                                                                                                            |
| :------- | :--------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Id       | NUnit1040                                                                                                                                                        |
| Severity | Warning                                                                                                                                                          |
| Enabled  | True                                                                                                                                                             |
| Category | Structure                                                                                                                                                        |
| Code     | [CancelAfterTokenUsageAnalyzer](https://github.com/nunit/nunit.analyzers/blob/master/src/nunit.analyzers/CancelAfterTokenUsage/CancelAfterTokenUsageAnalyzer.cs) |

## Description

CancelAfter only cancels a CancellationToken. A test that never uses the token isn't stopped.

## Motivation

Unlike `[Timeout]`, `[CancelAfter]` doesn't stop a test. When the time is up, NUnit cancels a `CancellationToken`,
and the test has to respond to it:

```csharp
[Test]
[CancelAfter(1000)]
public async Task LongRunningTest() // NUnit1040: this runs for a minute
{
    await Task.Delay(60_000);
}
```

The rule applies to every test in a fixture if the fixture, or one of its base classes, has `[CancelAfter]`.

A test is assumed to use the token if it does so itself, through another method of the same fixture,
or by using a method or property of a base class. If the token is used only by a method of another class,
pass the token to that method or suppress the diagnostic.

## How to fix violations

Add a `CancellationToken` parameter, and check it or pass it on:

```csharp
[Test]
[CancelAfter(1000)]
public async Task LongRunningTest(CancellationToken cancellationToken)
{
    await Task.Delay(60_000, cancellationToken);
}
```

You can also use `TestContext.CurrentContext.CancellationToken`, without adding a parameter.

<!-- start generated config severity -->
## Configure severity

### Via ruleset file

Configure the severity per project, for more info see
[MSDN](https://learn.microsoft.com/en-us/visualstudio/code-quality/using-rule-sets-to-group-code-analysis-rules?view=vs-2022).

### Via .editorconfig file

```ini
# NUnit1040: A test with CancelAfter must use its CancellationToken
dotnet_diagnostic.NUnit1040.severity = chosenSeverity
```

where `chosenSeverity` can be one of `none`, `silent`, `suggestion`, `warning`, or `error`.

### Via #pragma directive

```csharp
#pragma warning disable NUnit1040 // A test with CancelAfter must use its CancellationToken
Code violating the rule here
#pragma warning restore NUnit1040 // A test with CancelAfter must use its CancellationToken
```

Or put this at the top of the file to disable all instances.

```csharp
#pragma warning disable NUnit1040 // A test with CancelAfter must use its CancellationToken
```

### Via attribute `[SuppressMessage]`

```csharp
[System.Diagnostics.CodeAnalysis.SuppressMessage("Structure",
    "NUnit1040:A test with CancelAfter must use its CancellationToken",
    Justification = "Reason...")]
```
<!-- end generated config severity -->