# NUnit2023

## Invalid NullConstraint usage

| Topic    | Value                                                                                                                                                      |
| :------- | :--------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Id       | NUnit2023                                                                                                                                                  |
| Severity | Error                                                                                                                                                      |
| Enabled  | True                                                                                                                                                       |
| Category | Assertion                                                                                                                                                  |
| Code     | [NullConstraintUsageAnalyzer](https://github.com/nunit/nunit.analyzers/blob/master/src/nunit.analyzers/NullConstraintUsage/NullConstraintUsageAnalyzer.cs) |

## Description

NullConstraint is allowed for reference types, nullable value types and, from NUnit 5.1, union types.

## Motivation

For a non-nullable value type, `Is.Null` always fails and `Is.Not.Null` always passes.
Starting with NUnit 5.1, C# 15 unions are an exception. NUnit checks the value held by the union,
so a default union satisfies `Is.Null`.

## How to fix violations

Use suitable constraint.

<!-- start generated config severity -->
## Configure severity

### Via ruleset file

Configure the severity per project, for more info see
[MSDN](https://learn.microsoft.com/en-us/visualstudio/code-quality/using-rule-sets-to-group-code-analysis-rules?view=vs-2022).

### Via .editorconfig file

```ini
# NUnit2023: Invalid NullConstraint usage
dotnet_diagnostic.NUnit2023.severity = chosenSeverity
```

where `chosenSeverity` can be one of `none`, `silent`, `suggestion`, `warning`, or `error`.

### Via #pragma directive

```csharp
#pragma warning disable NUnit2023 // Invalid NullConstraint usage
Code violating the rule here
#pragma warning restore NUnit2023 // Invalid NullConstraint usage
```

Or put this at the top of the file to disable all instances.

```csharp
#pragma warning disable NUnit2023 // Invalid NullConstraint usage
```

### Via attribute `[SuppressMessage]`

```csharp
[System.Diagnostics.CodeAnalysis.SuppressMessage("Assertion",
    "NUnit2023:Invalid NullConstraint usage",
    Justification = "Reason...")]
```
<!-- end generated config severity -->
