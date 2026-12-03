using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Analyzers.Constants;
using NUnit.Framework;
using Verify = NUnit.Analyzers.Tests.Verifiers.NUnitCSharpAnalyzerVerifier<NUnit.Analyzers.DoNotUseNullForgivenessOperator.DoNotUseNullForgivenessOperatorAnalyzer>;

namespace NUnit.Analyzers.Tests.DoNotUseNullForgivenessOperator
{
    public class DoNotUseNullForgivenessOperatorAnalyzerTests
    {
        private static readonly DiagnosticResult expectedDiagnostic =
            Verify.Diagnostic(AnalyzerIdentifiers.DoNotUseNullForgivenessOperator);

        [Test]
        public async Task IgnoresNullForgivenessOperatorWhenNotInTestFixture()
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing("""
                public class NoneTestClass
                {
                    public int GetStringLength(string? value)
                    {
                        return value!.Length;
                    }
                }
            """);

            await Verify.VerifyAnalyzerAsync(testCode);
        }

        [Test]
        public async Task AllowsNullForgivenessOperatorAfterNullLiteralInAssert()
        {
            var testCode = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    public void TestMethod()
                    {
                        Assert.That((() => GetStringLength(null!)), Throws.ArgumentNullException);
                    }

                    private int GetStringLength(string value)
                        => value?.Length ?? throw new ArgumentNullException(nameof(value));
            """);

            await Verify.VerifyAnalyzerAsync(testCode);
        }

        [Test]
        public async Task AllowsNullForgivenessOperatorAfterNullLiteralInAttribute()
        {
            var testCode = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    [TestCase(null!)]
                    public void TestMethod(string value)
                    {
                        Assert.That((() => GetStringLength(value)), Throws.ArgumentNullException);
                    }

                    private int GetStringLength(string value)
                        => value?.Length ?? throw new ArgumentNullException(nameof(value));
            """);

            await Verify.VerifyAnalyzerAsync(testCode);
        }

        [Test]
        public async Task AllowsNullForgivenessOperatorAfterDefaultExpression()
        {
            var testCode = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    public void TestMethod()
                    {
                        Assert.That((() => GetStringLength(default(string)!)), Throws.ArgumentNullException);
                    }

                    private int GetStringLength(string value)
                        => value?.Length ?? throw new ArgumentNullException(nameof(value));
            """);

            await Verify.VerifyAnalyzerAsync(testCode);
        }

        [Test]
        public async Task AnalyzeWhenInTestMethod()
        {
            var testCode = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    [TestCase(null)]
                    public void TestMethod(string? value)
                    {
                        Assert.That({|#0:value!|}.Length, Is.LessThanOrEqualTo(42));
                    }
            """);

            await Verify.VerifyAnalyzerAsync(testCode, expectedDiagnostic.WithLocation(0));
        }

        [Test]
        public async Task AnalyzeWhenInTestMethodWithAssertIsNotNull()
        {
            var testCode = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    [TestCase(null)]
                    public void TestMethod(string? value)
                    {
                        Assert.That(value, Is.Not.Null);
                        Assert.That({|#0:value!|}.Length, Is.LessThanOrEqualTo(42));
                    }
            """);

            await Verify.VerifyAnalyzerAsync(testCode, expectedDiagnostic.WithLocation(0));
        }

        [Test]
        public async Task AnalyzeWhenInTestHelperMethod()
        {
            var testCode = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    public void AssertAppropriateLength(string? value)
                    {
                        Assert.That({|#0:value!|}.Length, Is.LessThanOrEqualTo(42));
                    }
            """);

            await Verify.VerifyAnalyzerAsync(testCode, expectedDiagnostic.WithLocation(0));
        }
    }
}
