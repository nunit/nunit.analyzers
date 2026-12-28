# How to contribute

Try [NUnit.Analyzers](https://www.nuget.org/packages/NUnit.Analyzers/) in your NUnit test projects, report a bug,
suggest an improvement or contribute a pull request.

## Reporting bugs and suggesting improvements

Search the [existing issues](https://github.com/nunit/nunit.analyzers/issues) before opening a new one.
Choose a short, descriptive title and include the diagnostic ID (for example, `NUnit1039`) if applicable.

For a bug report, include the following details.

* The versions of NUnit.Analyzers and NUnit you use.
* Your IDE and its version or the output of `dotnet --version` if you see the problem on the command line.
* A small code sample and the steps to reproduce the problem.
* What you expected to happen and what actually happened.

For a feature request, describe the problem you want to solve and how the proposed change would help.
Show when an analyzer should report a diagnostic or give a before-and-after example for a code fix.

## Working on an issue

If you're new to the project, look for issues labelled [help wanted] or [Good First Issue].
Before you start, comment on the issue so others know you're working on it.
If you stop working on it, leave another comment so someone else can pick it up.

Follow the coding conventions in [.editorconfig](.editorconfig) and the surrounding code.
Include tests for your changes where possible.

## Building and running tests

Install the .NET 8 SDK as specified in [global.json](global.json). Run the following commands from the repository root
to build the solution and run the tests on .NET 8.

```sh
dotnet build src/nunit.analyzers.sln
dotnet test src/nunit.analyzers.tests -f net8.0
```

The [test project](src/nunit.analyzers.tests/nunit.analyzers.tests.csproj) targets .NET 8 and .NET Framework 4.7.2.
On Windows, omit `-f net8.0` to run the tests on both target frameworks.

Tests use NUnit 5 by default. To test against NUnit 3 or 4, set the `NUnitVersion` property.

```sh
dotnet test src/nunit.analyzers.tests -f net8.0 -p:NUnitVersion=3
dotnet test src/nunit.analyzers.tests -f net8.0 -p:NUnitVersion=4
```

To debug an analyzer or code fix in Visual Studio, open [the solution](src/nunit.analyzers.sln) and find or write
a test that reproduces the problem. Set a breakpoint in the analyzer or code fix and debug the test from Test Explorer.

## Adding or changing an analyzer

1. Implement the change in [nunit.analyzers](src/nunit.analyzers). For a new diagnostic, add its ID to
   [AnalyzerIdentifiers.cs](src/nunit.analyzers/Constants/AnalyzerIdentifiers.cs).
2. If the problem can be fixed automatically, add or update the code fix in
   [nunit.analyzers.codefixes](src/nunit.analyzers.codefixes).
3. Add tests in [nunit.analyzers.tests](src/nunit.analyzers.tests) for code that should trigger the diagnostic
   and code that should pass. Test the resulting code if you provide a fix.
4. Add or update the rule's page in `documentation/` (for example, [NUnit1039.md](documentation/NUnit1039.md))
   and its entry in the [index](documentation/index.md).

Run the [documentation tests](src/nunit.analyzers.tests/DocumentationTests.cs) to check the rule pages and index.

```sh
dotnet test src/nunit.analyzers.tests -f net8.0 --filter FullyQualifiedName~DocumentationTests
```

If a rule page is missing, the tests fail and write a `.md.generated` file in `documentation/`.
Remove the `.generated` suffix and use the file as a starting point for the new page.

To run the same Markdown and spelling checks as [CI](.github/workflows/ci.yml), install `markdownlint-cli2`
and `cspell` with npm and run the following commands.

```sh
markdownlint-cli2 --config ".github/linters/.markdownlint.yml" "documentation/*.md"
cspell --config ./cSpell.json "documentation/*.md" --no-progress
```

## Building and packaging with Cake

Run `.\build.ps1` in PowerShell or `./build.sh` in Bash to restore dependencies, build the projects and run tests.
Use `--configuration=Release` for a Release build.

To create a NuGet package that you can try in another project, run `.\build.ps1 --target=Pack` or
`./build.sh --target=Pack`. The package is written to `package/Debug/netstandard2.0/` by default or
`package/Release/netstandard2.0/` for a Release build.

## Contribution terms

By contributing to NUnit.Analyzers, you make the following declarations.

* The contribution is your own original work.
* You have the right to assign the copyright for the work (it is not owned by your employer, or you have been given
  copyright assignment in writing).
* You [license](license.txt) the contribution under the terms applied to the rest of the NUnit.Analyzers project.
* You agree to follow the [code of conduct](CODE_OF_CONDUCT.md).

[help wanted]: https://github.com/nunit/nunit.analyzers/issues?q=is:issue+is:open+label:%22help+wanted%22
[Good First Issue]: https://github.com/nunit/nunit.analyzers/issues?q=is:issue+is:open+label:%22Good+First+Issue%22
