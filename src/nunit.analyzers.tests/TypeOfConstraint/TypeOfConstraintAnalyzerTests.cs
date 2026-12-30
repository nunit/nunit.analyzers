using System.Threading.Tasks;
using NUnit.Analyzers.Constants;
using NUnit.Framework;
using Verify = NUnit.Analyzers.Tests.Verifiers.NUnitCSharpAnalyzerVerifier<NUnit.Analyzers.TypeOfConstraint.TypeOfConstraintAnalyzer>;

namespace NUnit.Analyzers.Tests.TypeOfConstraint
{
    public class TypeOfConstraintAnalyzerTests
    {
        [TestCase("Is.EqualTo(typeof(int))")]
        [TestCase("Is.EqualTo(1.GetType())")]
        [TestCase("Is.Not.EqualTo(typeof(string))")]
        public async Task ReportDiagnosticOnActualGetTypeCall(string constraint)
        {
            var code = TestUtility.WrapInTestMethod($$"""
                        Assert.That({|#0:0.GetType()|}, {{constraint}});
            """);

            await Verify.VerifyAnalyzerAsync(code, Verify.Diagnostic(AnalyzerIdentifiers.TypeOfConstraint).WithLocation(0));
        }

        [TestCase("Assert.That(value, Is.EqualTo(typeof(int)))")]
        [TestCase("Assert.That(value.GetType(), Is.SameAs(typeof(int)))")]
        [TestCase("Assert.That(value.GetType(), Is.EqualTo(42))")]
        [TestCase("Assert.That(value.GetType(), Is.EqualTo((object)typeof(int)))")]
        [TestCase("Assert.That(value.GetType(), Is.EqualTo(default(Type)))")]
        [TestCase("Assert.That(base.GetType(), Is.EqualTo(typeof(object)))")]
        [TestCase("Assert.That(value.GetType(), Is.EqualTo(typeof(int)).Or.EqualTo(typeof(string)))")]
        [TestCase("Assert.That(value.GetType(), Is.EqualTo(typeof(int)) & Is.Not.Null)")]
        [TestCase("Assert.That(value.GetType(), Has.Property(\"BaseType\").EqualTo(typeof(object)))")]
        [TestCase("Assert.That(value.GetType(), Is.EqualTo(typeof(int)).Using<Type>(System.Collections.Generic.EqualityComparer<Type>.Default))")]
        [TestCase("Assert.That(value?.GetType(), Is.EqualTo(typeof(int)))")]
        [TestCase("Assert.That<Type>(value.GetType(), Is.EqualTo(typeof(int)))")]
        public async Task IgnoreOtherAssertions(string assertion)
        {
            var code = TestUtility.WrapInTestMethod($$"""
                        object value = 0;
                        {{assertion}};
            """);

            await Verify.VerifyAnalyzerAsync(code);
        }

        [Test]
        public async Task IgnoreGetTypeOnDelegate()
        {
            var code = TestUtility.WrapInTestMethod("""
                        Func<int> callback = () => 1;
                        Assert.That(callback.GetType(), Is.EqualTo(typeof(Func<int>)));
            """);

            await Verify.VerifyAnalyzerAsync(code);
        }

#if !NETFRAMEWORK
        [TestCase("TestUnion", "value", "Is.EqualTo(typeof(int))")]
        [TestCase("TestUnion", "value", "Is.Not.EqualTo(typeof(TestUnion))")]
        [TestCase("TestUnion?", "value", "Is.EqualTo(42.GetType())")]
        [TestCase("TestUnion", "((object)value)", "Is.EqualTo(typeof(int))")]
        [TestCase("object", "value", "Is.EqualTo(typeof(int))")]
        public async Task AnalyzeGetTypeOnUnion(string declaredType, string receiver, string constraint)
        {
            // Roslyn 4.14 cannot parse C# 15 union declarations, so use the equivalent attributed struct.
            var code = TestUtility.WrapMethodInClassNamespaceAndAddUsings($$"""
                    [System.Runtime.CompilerServices.Union]
                    public readonly struct TestUnion
                    {
                        public TestUnion(string value) => Value = value;
                        public TestUnion(int value) => Value = value;
                        public object? Value { get; }
                    }

                    [Test]
                    public void TestMethod()
                    {
                        {{declaredType}} value = new TestUnion(42);
                        Assert.That({|#0:{{receiver}}.GetType()|}, {{constraint}});
                    }
            """);

#if NUNIT5
            await Verify.VerifyAnalyzerAsync(code);
#else
            await Verify.VerifyAnalyzerAsync(code, Verify.Diagnostic(AnalyzerIdentifiers.TypeOfConstraint).WithLocation(0));
#endif
        }

        [TestCase("IBase")]
        [TestCase("IDerived")]
        [TestCase("IParsable<int>")]
        public async Task IgnoreActualWithUnresolvedStaticMembers(string actualType)
        {
            var code = TestUtility.WrapMethodInClassNamespaceAndAddUsings($$"""
                    public interface IBase
                    {
                        static abstract int GetValue();
                    }

                    public interface IDerived : IBase { }

                    public void Check({{actualType}} value)
                    {
                        Assert.That(value.GetType(), Is.EqualTo(typeof(int)));
                    }
            """);

            await Verify.VerifyAnalyzerAsync(code);
        }
#endif

        [Test]
        public async Task IgnoreHiddenGetTypeMethod()
        {
            var code = TestUtility.WrapMethodInClassNamespaceAndAddUsings("""
                    public new Type GetType() => typeof(int);

                    [Test]
                    public void TestMethod()
                    {
                        Assert.That(this.GetType(), Is.EqualTo(typeof(int)));
                    }
            """);

            await Verify.VerifyAnalyzerAsync(code);
        }
    }
}
