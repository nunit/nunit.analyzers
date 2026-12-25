using System.Globalization;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Analyzers.Constants;
using NUnit.Analyzers.ConstraintUsage;
using NUnit.Framework;
using Verify = NUnit.Analyzers.Tests.Verifiers.NUnitCSharpAnalyzerVerifier<NUnit.Analyzers.ConstraintUsage.SomeItemsConstraintUsageAnalyzer>;

namespace NUnit.Analyzers.Tests.ConstraintsUsage
{
    public class SomeItemsConstraintUsageAnalyzerTests
    {
        private static readonly DiagnosticResult doesContainDiagnostic = Verify.Diagnostic(AnalyzerIdentifiers.CollectionContainsConstraintUsage).WithMessage(string.Format(CultureInfo.InvariantCulture, SomeItemsConstraintUsageConstants.Message, "Does.Contain"));

        private static readonly DiagnosticResult doesNotContainDiagnostic = Verify.Diagnostic(AnalyzerIdentifiers.CollectionContainsConstraintUsage).WithMessage(string.Format(CultureInfo.InvariantCulture, SomeItemsConstraintUsageConstants.Message, "Does.Not.Contain"));

        [TestCase("new List<int> { 1, 2, 3 }.Contains(1)")]
        [TestCase("Enumerable.Range(1, 3).Contains(1)")]
        [TestCase("new[] { 1, 2, 3 }.Contains(1)")]
#if !NETFRAMEWORK
        // Explicitly select MemoryExtensions even when the test compiler predates C# 14.
        [TestCase("MemoryExtensions.Contains<int>(new[] { 1, 2, 3 }, 1)")]
#endif
        public async Task AnalyzeWhenContainsUsed(string condition)
        {
            var testCode = TestUtility.WrapInTestMethod($$"""
                        Assert.That({|#0:{{condition}}|});
                        ClassicAssert.IsTrue({|#1:{{condition}}|});
                        ClassicAssert.IsFalse({|#2:{{condition}}|});
            """,
                additionalUsings: "using System.Collections.Generic; using System.Linq;");

            await Verify.VerifyAnalyzerAsync(testCode,
                doesContainDiagnostic.WithLocation(0),
                doesContainDiagnostic.WithLocation(1),
                doesNotContainDiagnostic.WithLocation(2));
        }

#if !NETFRAMEWORK
        [Test]
        public async Task NoDiagnosticWhenActualIsSpan()
        {
            var testCode = TestUtility.WrapInTestMethod("""
                        Span<int> span = new[] { 1, 2, 3 };
                        ReadOnlySpan<int> readOnlySpan = span;
                        Assert.That(span.Contains(1));
                        Assert.That(readOnlySpan.Contains(1));
            """);

            await Verify.VerifyAnalyzerAsync(testCode);
        }
#endif

        [Test]
        public async Task NoDiagnosticWhenContainsUsesComparer()
        {
            var testCode = TestUtility.WrapInTestMethod("""
                        Assert.That(new[] { "a" }.Contains("A", StringComparer.OrdinalIgnoreCase));
            """,
                additionalUsings: "using System.Linq;");

            await Verify.VerifyAnalyzerAsync(testCode);
        }

        [Test]
        public async Task NoDiagnosticWhenListOtherMethodsUsed()
        {
            var testCode = TestUtility.WrapInTestMethod("""
                        Assert.That(new List<int> { 1, 2, 3 }.Remove(1));
            """,
                additionalUsings: "using System.Collections.Generic;");

            await Verify.VerifyAnalyzerAsync(testCode);
        }

        [Test]
        public async Task NoDiagnosticWhenOtherTypesUsed()
        {
            var testCode = TestUtility.WrapInTestMethod("""
                        Assert.That("1, 2, 3".Contains("1"));
            """);

            await Verify.VerifyAnalyzerAsync(testCode);
        }
    }
}
