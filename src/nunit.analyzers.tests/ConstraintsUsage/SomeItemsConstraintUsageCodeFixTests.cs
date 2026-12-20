using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Analyzers.Constants;
using NUnit.Analyzers.ConstraintUsage;
using NUnit.Framework;
using Verify = NUnit.Analyzers.Tests.Verifiers.NUnitCSharpCodeFixVerifier<NUnit.Analyzers.ConstraintUsage.SomeItemsConstraintUsageAnalyzer, NUnit.Analyzers.ConstraintUsage.SomeItemsConstraintUsageCodeFix>;

namespace NUnit.Analyzers.Tests.ConstraintsUsage
{
    public class SomeItemsConstraintUsageCodeFixTests
    {
        private static readonly DiagnosticResult doesContainDiagnostic = Verify.Diagnostic(AnalyzerIdentifiers.CollectionContainsConstraintUsage).WithMessage(string.Format(CultureInfo.InvariantCulture, SomeItemsConstraintUsageConstants.Message, "Does.Contain"));

        private static readonly DiagnosticResult doesNotContainDiagnostic = Verify.Diagnostic(AnalyzerIdentifiers.CollectionContainsConstraintUsage).WithMessage(string.Format(CultureInfo.InvariantCulture, SomeItemsConstraintUsageConstants.Message, "Does.Not.Contain"));

        [TestCase("new List<int> { 1, 2, 3 }.Contains(1)", "new List<int> { 1, 2, 3 }")]
        [TestCase("Enumerable.Range(1, 3).Contains(1)", "Enumerable.Range(1, 3)")]
        [TestCase("new[] { 1, 2, 3 }.Contains(1)", "new[] { 1, 2, 3 }")]
        [TestCase("Enumerable.Contains(new[] { 1, 2, 3 }, 1)", "new[] { 1, 2, 3 }")]
        [TestCase("Enumerable.Contains(value: 1, source: new[] { 1, 2, 3 })", "new[] { 1, 2, 3 }")]
#if !NETFRAMEWORK
        [TestCase("MemoryExtensions.Contains<int>(new[] { 1, 2, 3 }, 1)", "new[] { 1, 2, 3 }")]
#endif
        public async Task FixesContains(string condition, string actual)
        {
            const string usings = "using System.Collections.Generic; using System.Linq;";
            var testCode = TestUtility.WrapInTestMethod($$"""
                        Assert.That({|#0:{{condition}}|});
                        ClassicAssert.IsTrue({|#1:{{condition}}|});
                        ClassicAssert.IsFalse({|#2:{{condition}}|});
            """, additionalUsings: usings);

            var fixedCode = TestUtility.WrapInTestMethod($$"""
                        Assert.That({{actual}}, Does.Contain(1));
                        Assert.That({{actual}}, Does.Contain(1));
                        Assert.That({{actual}}, Does.Not.Contain(1));
            """, additionalUsings: usings);

            await Verify.VerifyCodeFixAsync(testCode,
                [doesContainDiagnostic.WithLocation(0), doesContainDiagnostic.WithLocation(1), doesNotContainDiagnostic.WithLocation(2)],
                fixedCode,
                fixTitle: null,
                configure: test => test.NumberOfFixAllIterations = 2);
        }

        [Test]
        public async Task CodeFixMaintainsReasonableTriviaWithEndOfLineClosingParen()
        {
            var testCode = TestUtility.WrapInTestMethod("""
                        ClassicAssert.IsFalse(
                            {|#0:Enumerable.Range(1, 3).Contains(1)|});
            """,
                additionalUsings: "using System.Linq;");

            var fixedCode = TestUtility.WrapInTestMethod("""
                        Assert.That(
                            Enumerable.Range(1, 3),
                            Does.Not.Contain(1));
            """,
                additionalUsings: "using System.Linq;");

            await Verify.VerifyCodeFixAsync(testCode, doesNotContainDiagnostic.WithLocation(0), fixedCode);
        }

        [Test]
        public async Task CodeFixMaintainsReasonableTriviaWithNewLineClosingParen()
        {
            var testCode = TestUtility.WrapInTestMethod("""
                        ClassicAssert.IsFalse(
                            {|#0:Enumerable.Range(1, 3).Contains(1)|}
                        );
            """,
                additionalUsings: "using System.Linq;");

            var fixedCode = TestUtility.WrapInTestMethod("""
                        Assert.That(
                            Enumerable.Range(1, 3),
                            Does.Not.Contain(1)
                        );
            """,
                additionalUsings: "using System.Linq;");

            await Verify.VerifyCodeFixAsync(testCode, doesNotContainDiagnostic.WithLocation(0), fixedCode);
        }

        [Test]
        public async Task CodeFixMaintainsReasonableTriviaWithAllArgumentsOnSameLine([Values] bool newlineBeforeClosingParen)
        {
            var optionalNewline = newlineBeforeClosingParen ? $"{Environment.NewLine}            " : string.Empty;
            var testCode = TestUtility.WrapInTestMethod($$"""
                        ClassicAssert.IsFalse(
                            {|#0:Enumerable.Range(1, 3).Contains(1)|}, "message"{{optionalNewline}});
            """,
                additionalUsings: "using System.Linq;");

            var fixedCode = TestUtility.WrapInTestMethod($$"""
                        Assert.That(
                            Enumerable.Range(1, 3), Does.Not.Contain(1), "message"{{optionalNewline}});
            """,
                additionalUsings: "using System.Linq;");

            await Verify.VerifyCodeFixAsync(testCode, doesNotContainDiagnostic.WithLocation(0), fixedCode);
        }

        [Test]
        public async Task CodeFixMaintainsReasonableTriviaWhenActualArgumentIsMultipleLines()
        {
            var testCode = TestUtility.WrapInTestMethod($$"""
                        ClassicAssert.IsFalse({|#0:Enumerable.Range(1, 3)
                                              .Contains(1)|}, "message");
            """,
                additionalUsings: "using System.Linq;");

            var fixedCode = TestUtility.WrapInTestMethod($$"""
                        Assert.That(Enumerable.Range(1, 3), Does.Not.Contain(1), "message");
            """,
                additionalUsings: "using System.Linq;");

            await Verify.VerifyCodeFixAsync(testCode, doesNotContainDiagnostic.WithLocation(0), fixedCode);
        }
    }
}
