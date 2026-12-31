using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Analyzers.Constants;
using NUnit.Framework;
using Verify = NUnit.Analyzers.Tests.Verifiers.NUnitCSharpCodeFixVerifier<NUnit.Analyzers.TypeOfConstraint.TypeOfConstraintAnalyzer, NUnit.Analyzers.TypeOfConstraint.TypeOfConstraintCodeFix>;

namespace NUnit.Analyzers.Tests.TypeOfConstraint
{
    public class TypeOfConstraintCodeFixTests
    {
        private static readonly DiagnosticResult expectedDiagnostic = Verify.Diagnostic(AnalyzerIdentifiers.TypeOfConstraint);

        [Test]
        public async Task FixBothTypeComparisons()
        {
            var code = TestUtility.WrapInTestMethod("""
                        Assert.That({|#0:0.GetType()|}, Is.EqualTo(typeof(int)));
                        Assert.That({|#1:0.GetType()|}, Is.EqualTo(1.GetType()));
            """);
            var fixedCode = TestUtility.WrapInTestMethod("""
                        Assert.That(0, Is.TypeOf<int>());
                        Assert.That(0, Is.TypeOf(1.GetType()));
            """);

            await Verify.VerifyCodeFixAsync(code,
                [expectedDiagnostic.WithLocation(0), expectedDiagnostic.WithLocation(1)],
                fixedCode);
        }

        [TestCase("IDisposable")]
        [TestCase("System.Collections.Generic.IEnumerable<int>")]
        public async Task UseGenericConstraintForOrdinaryInterfaces(string interfaceType)
        {
            var code = TestUtility.WrapMethodInClassNamespaceAndAddUsings($$"""
                    public void Check({{interfaceType}} value)
                    {
                        Assert.That({|#0:value.GetType()|}, Is.EqualTo(typeof({{interfaceType}})));
                    }
            """);
            var fixedCode = TestUtility.WrapMethodInClassNamespaceAndAddUsings($$"""
                    public void Check({{interfaceType}} value)
                    {
                        Assert.That(value, Is.TypeOf<{{interfaceType}}>());
                    }
            """);

            await Verify.VerifyCodeFixAsync(code, expectedDiagnostic.WithLocation(0), fixedCode);
        }

#if !NETFRAMEWORK
        [Test]
        public async Task UseNonGenericConstraintWhenTypeParameterAllowsRefStruct()
        {
            var code = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    public void Check<T, U>(object value) where T : allows ref struct
                    {
                        Assert.That({|#0:value.GetType()|}, Is.EqualTo(typeof(T)));
                        Assert.That({|#1:value.GetType()|}, Is.EqualTo(typeof(U)));
                    }
            """);
            var fixedCode = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    public void Check<T, U>(object value) where T : allows ref struct
                    {
                        Assert.That(value, Is.TypeOf(typeof(T)));
                        Assert.That(value, Is.TypeOf<U>());
                    }
            """);

            await Verify.VerifyCodeFixAsync(code,
                [expectedDiagnostic.WithLocation(0), expectedDiagnostic.WithLocation(1)],
                fixedCode);
        }

        [Test]
        public async Task UseNonGenericConstraintForUnresolvedStaticProperty()
        {
            var code = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    public interface IBase
                    {
                        static abstract int Value { get; }
                    }

                    public interface IDerived : IBase { }

                    public void Check(object value)
                    {
                        Assert.That({|#0:value.GetType()|}, Is.EqualTo(typeof(IDerived)));
                    }
            """);
            var fixedCode = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    public interface IBase
                    {
                        static abstract int Value { get; }
                    }

                    public interface IDerived : IBase { }

                    public void Check(object value)
                    {
                        Assert.That(value, Is.TypeOf(typeof(IDerived)));
                    }
            """);

            await Verify.VerifyCodeFixAsync(code, expectedDiagnostic.WithLocation(0), fixedCode);
        }
#endif

        [TestCase("object?")]
        [TestCase("int?")]
        public async Task NegatedTypeCheckStillFailsForNull(string type)
        {
            var code = TestUtility.WrapInTestMethod($$"""
                        {{type}} value = null;
                        Assert.That({|#0:value!.GetType()|}, NUnit.Framework.Is.Not.EqualTo(typeof(string)));
            """);
            var fixedCode = TestUtility.WrapInTestMethod($$"""
                        {{type}} value = null;
                        Assert.That(value, NUnit.Framework.Is.Not.Null.And.Not.TypeOf<string>());
            """);

            await Verify.VerifyCodeFixAsync(code, expectedDiagnostic.WithLocation(0), fixedCode, fixTitle: null,
                configure: test => test.CompilerDiagnostics = CompilerDiagnostics.Warnings);
        }

        [Test]
        public async Task RemoveOnlyNullForgivingOperatorOnGetTypeReceiver()
        {
            var code = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    public void Check(object?[]? values)
                    {
                        Assert.That({|#0:values![0]!.GetType()|}, Is.EqualTo(typeof(string)));
                    }
            """);
            var fixedCode = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    public void Check(object?[]? values)
                    {
                        Assert.That(values![0], Is.TypeOf<string>());
                    }
            """);

            await Verify.VerifyCodeFixAsync(code, expectedDiagnostic.WithLocation(0), fixedCode, fixTitle: null,
                configure: test => test.CompilerDiagnostics = CompilerDiagnostics.Warnings);
        }

        [TestCase("value", "Is.EqualTo(typeof(int))", "Is.TypeOf<int>()")]
        [TestCase("value", "Is.EqualTo(expected)", "Is.TypeOf(expected)")]
        [TestCase("value", "Is.Not.EqualTo(typeof(Task<int>))", "Is.Not.Null.And.Not.TypeOf<Task<int>>()")]
        [TestCase("value", "Is.Not.EqualTo(expected)", "Is.Not.Null.And.Not.TypeOf(expected)")]
        [TestCase("0", "Is.Not.EqualTo(typeof(string))", "Is.Not.TypeOf<string>()")]
        [TestCase("(value ?? new object())", "NUnit.Framework.Is.EqualTo(typeof(string))", "NUnit.Framework.Is.TypeOf<string>()")]
        [TestCase("value", "Is.EqualTo(typeof(Task<>))", "Is.TypeOf(typeof(Task<>))")]
        [TestCase("value", "Is.EqualTo(typeof(void))", "Is.TypeOf(typeof(void))")]
        public async Task UseExactTypeConstraint(string actual, string original, string replacement)
        {
            var code = TestUtility.WrapInTestMethod($$"""
                        object value = 0;
                        Type expected = typeof(int);
                        Assert.That({|#0:{{actual}}.GetType()|}, {{original}}, "message");
            """);
            var fixedCode = TestUtility.WrapInTestMethod($$"""
                        object value = 0;
                        Type expected = typeof(int);
                        Assert.That({{actual}}, {{replacement}}, "message");
            """);

            await Verify.VerifyCodeFixAsync(code, expectedDiagnostic.WithLocation(0), fixedCode);
        }
    }
}
