# NUnit2060

## Replace null forgiveness operator (!) with Assert.That(value, Is.Not.Null)

| Topic    | Value
| :--      | :--
| Id       | NUnit2060
| Severity | Error
| Enabled  | True
| Category | Assertion
| Code     | [DoNotUseNullForgivenessOperatorAnalyzer](https://github.com/nunit/nunit.analyzers/blob/master/src/nunit.analyzers/DoNotUseNullForgivenessOperator/DoNotUseNullForgivenessOperatorAnalyzer.cs)

## Description

Never use the null forgiveness operator in Fixtures use Assert.That(value, Is.Not.Null) instead.

## Motivation

The null forgiveness operator shut up the compiler, but if the value is `null`, the code will throw an `NullReferenceException` instead.

## How to fix violations

```csharp
[TestCase("Hello NUnit!")]
[TestCase(null)]
public void TestMethod(string? value)
{
    Assert.That(value!.Length, Is.LessThanOrEqualTo(42));
}
```

Add an `Assert.That(value, Is.Not.Null);` statement before the _value_ is used, then remove the `!` operator.

```csharp
[TestCase("Hello NUnit!")]
[TestCase(null)]
public void TestMethod(string? value)
{
    Assert.That(value, Is.Not.Null);
    Assert.That(value!.Length, Is.LessThanOrEqualTo(42));
}
```

If that statement is already there, just remove the `!` operator.

The rule has an associated code fix which does this, from either of the two code examples above, it will convert to:

```csharp
[TestCase("Hello NUnit!")]
[TestCase(null)]
public void TestMethod(string? value)
{
    Assert.That(value, Is.Not.Null);
    Assert.That(value.Length, Is.LessThanOrEqualTo(42));
}
```

<!-- start generated config severity -->
## Configure severity

### Via ruleset file

Configure the severity per project, for more info see
[MSDN](https://learn.microsoft.com/en-us/visualstudio/code-quality/using-rule-sets-to-group-code-analysis-rules?view=vs-2022).

### Via .editorconfig file

```ini
# NUnit2060: Replace null forgiveness operator (!) with Assert.That(value, Is.Not.Null)
dotnet_diagnostic.NUnit2060.severity = chosenSeverity
```

where `chosenSeverity` can be one of `none`, `silent`, `suggestion`, `warning`, or `error`.

### Via #pragma directive

```csharp
#pragma warning disable NUnit2060 // Replace null forgiveness operator (!) with Assert.That(value, Is.Not.Null)
Code violating the rule here
#pragma warning restore NUnit2060 // Replace null forgiveness operator (!) with Assert.That(value, Is.Not.Null)
```

Or put this at the top of the file to disable all instances.

```csharp
#pragma warning disable NUnit2060 // Replace null forgiveness operator (!) with Assert.That(value, Is.Not.Null)
```

### Via attribute `[SuppressMessage]`

```csharp
[System.Diagnostics.CodeAnalysis.SuppressMessage("Assertion",
    "NUnit2060:Replace null forgiveness operator (!) with Assert.That(value, Is.Not.Null)",
    Justification = "Reason...")]
```
<!-- end generated config severity -->
