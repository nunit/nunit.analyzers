using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Analyzers.Constants;
using NUnit.Analyzers.DoNotUseNullForgivenessOperator;
using NUnit.Framework;
using Verify = NUnit.Analyzers.Tests.Verifiers.NUnitCSharpCodeFixVerifier<NUnit.Analyzers.DoNotUseNullForgivenessOperator.DoNotUseNullForgivenessOperatorAnalyzer, NUnit.Analyzers.DoNotUseNullForgivenessOperator.DoNotUseNullForgivenessOperatorCodeFix>;

namespace NUnit.Analyzers.Tests.DoNotUseNullForgivenessOperator
{
    [TestFixture]
    public sealed class DoNotUseNullForgivenessOperatorCodeFixTests
    {
        private static readonly DiagnosticResult expectedDiagnostic =
            Verify.Diagnostic(AnalyzerIdentifiers.DoNotUseNullForgivenessOperator);

        [Test]
        public void VerifyGetFixableDiagnosticIds()
        {
            var fix = new DoNotUseNullForgivenessOperatorCodeFix();
            var ids = fix.FixableDiagnosticIds;

            Assert.That(ids, Is.EquivalentTo(new[] { AnalyzerIdentifiers.DoNotUseNullForgivenessOperator }));
        }

        [Test]
        public async Task VerifyRemoveNullForgivenessOperatorFix()
        {
            var code = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    [TestCase(null)]
                    public void TestMethod(string? value)
                    {
                        Assert.That(value, Is.Not.Null);
                        Assert.That({|#0:value!|}.Length, Is.LessThanOrEqualTo(42));
                    }
            """);
            var fixedCode = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    [TestCase(null)]
                    public void TestMethod(string? value)
                    {
                        Assert.That(value, Is.Not.Null);
                        Assert.That(value.Length, Is.LessThanOrEqualTo(42));
                    }
            """);

            await Verify.VerifyCodeFixAsync(code, expectedDiagnostic.WithLocation(0), fixedCode, DoNotUseNullForgivenessOperatorCodeFix.RemoveNullForgivenessOperator);
        }

        [Test]
        public async Task VerifyRemoveNullForgivenessOperatorAndPrefixWithAssertIsNotNullFix()
        {
            var code = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    [TestCase(null)]
                    public void TestMethod(string? value)
                    {
                        Assert.That({|#0:value!|}.Length, Is.LessThanOrEqualTo(42));
                    }
            """);
            var fixedCode = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    [TestCase(null)]
                    public void TestMethod(string? value)
                    {
                        Assert.That(value, Is.Not.Null);
                        Assert.That(value.Length, Is.LessThanOrEqualTo(42));
                    }
            """);

            await Verify.VerifyCodeFixAsync(code, expectedDiagnostic.WithLocation(0), fixedCode, DoNotUseNullForgivenessOperatorCodeFix.ReplaceNullForgivenessOperatorWithAssertIsNotNull);
        }
    }
}
