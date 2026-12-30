#if NUNIT4
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Analyzers.Constants;
using NUnit.Framework;
using Verify = NUnit.Analyzers.Tests.Verifiers.NUnitCSharpAnalyzerVerifier<NUnit.Analyzers.CancelAfterTokenUsage.CancelAfterTokenUsageAnalyzer>;

namespace NUnit.Analyzers.Tests.CancelAfterTokenUsage
{
    public class CancelAfterTokenUsageAnalyzerTests
    {
        private const string Usings = "using System.Threading;using System.Threading.Tasks;";

        private static readonly DiagnosticResult expectedDiagnostic =
            Verify.Diagnostic(AnalyzerIdentifiers.CancelAfterTokenUsage);

        // The token is unused
        [TestCase("", "await Task.Delay(10);")]
        [TestCase("CancellationToken token", "await Task.Delay(10);")]
        [TestCase("", "await Task.Delay(10, CancellationToken.None);")]
        [TestCase("", "await Task.Delay(10, default);")]
        [TestCase("", "using var cts = new CancellationTokenSource(); await Task.Delay(10, cts.Token);")]
        [TestCase("", "await Helper();")]
        public async Task AnalyzeWhenTokenIsNotUsed(string parameters, string body)
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing($$"""
                public class Tests
                {
                    [Test, CancelAfter(100)]
                    public async Task {|#0:Test|}({{parameters}})
                    {
                        {{body}}
                    }

                    private static Task Helper() => Task.Delay(10);
                }
            """, Usings);

            await Verify.VerifyAnalyzerAsync(testCode, expectedDiagnostic.WithLocation(0).WithArguments("Test"));
        }

        [TestCase("CancellationToken token", "await Task.Delay(10, token);")]
        [TestCase("CancellationToken token", "while (!token.IsCancellationRequested) await Task.Yield();")]
        [TestCase("CancellationToken token", "token.ThrowIfCancellationRequested(); await Task.Yield();")]
        [TestCase("CancellationToken token", "using var cts = CancellationTokenSource.CreateLinkedTokenSource(token); await Task.Delay(10, cts.Token);")]
        [TestCase("CancellationToken token", "await Task.Run(() => Task.Delay(10, token));")]
        [TestCase("", "await Task.Delay(10, TestContext.CurrentContext.CancellationToken);")]
        [TestCase("", "var token = TestContext.CurrentContext.CancellationToken; await Task.Delay(10, token);")]
        [TestCase("", "await Task.Delay(10, _token);")]
        [TestCase("", "await Indirect();")]
        [TestCase("", "await Task.Run(Helper);")]
        public async Task AnalyzeWhenTokenIsUsed(string parameters, string body)
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing($$"""
                public class Tests
                {
                    private CancellationToken _token;

                    [SetUp]
                    public void SetUp() => _token = TestContext.CurrentContext.CancellationToken;

                    [Test, CancelAfter(100)]
                    public async Task Test({{parameters}})
                    {
                        {{body}}
                    }

                    private static Task Indirect() => Helper();

                    private static Task Helper() => Task.Delay(10, TestContext.CurrentContext.CancellationToken);
                }
            """, Usings);

            await Verify.VerifyAnalyzerAsync(testCode);
        }

        [TestCase("[Test]", "")]
        [TestCase("[TestCase(1)]", "int value")]
        [TestCase("[TestCase(1)]", "int value, CancellationToken token")]
        public async Task AnalyzeWhenAttributeIsOnFixture(string attribute, string parameters)
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing($$"""
                [CancelAfter(100)]
                public class Tests
                {
                    {{attribute}}
                    public void {|#0:Test|}({{parameters}}) { }

                    [Test]
                    public void Used(CancellationToken token) => token.ThrowIfCancellationRequested();

                    [SetUp]
                    public void SetUp() { }

                    public void NotATest() { }
                }
            """, Usings);

            await Verify.VerifyAnalyzerAsync(testCode, expectedDiagnostic.WithLocation(0).WithArguments("Test"));
        }

        [Test]
        public async Task AnalyzeWhenAttributeIsOnBaseFixture()
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing("""
                [CancelAfter(100)]
                public abstract class BaseTests { }

                public class Tests : BaseTests
                {
                    [Test]
                    public void {|#0:Test|}() { }
                }
            """, Usings);

            await Verify.VerifyAnalyzerAsync(testCode, expectedDiagnostic.WithLocation(0).WithArguments("Test"));
        }

        [Test]
        public async Task AnalyzeWhenAttributesAreOnOverriddenMethod()
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing("""
                public abstract class BaseTests
                {
                    [Test, CancelAfter(100)]
                    public abstract void Test();
                }

                public class Tests : BaseTests
                {
                    public override void {|#0:Test|}() { }
                }
            """, Usings);

            await Verify.VerifyAnalyzerAsync(testCode, expectedDiagnostic.WithLocation(0).WithArguments("Test"));
        }

        [Test]
        public async Task AnalyzeWhenTestCallsBaseClass()
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing("""
                public abstract class BaseTests
                {
                    protected static Task Helper() => Task.Delay(10, TestContext.CurrentContext.CancellationToken);
                }

                public class Tests : BaseTests
                {
                    [Test, CancelAfter(100)]
                    public Task Test() => Helper();
                }
            """, Usings);

            await Verify.VerifyAnalyzerAsync(testCode);
        }

        [Test]
        public async Task AnalyzeWhenHelpersCallEachOther()
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing("""
                public class Tests
                {
                    [Test, CancelAfter(100)]
                    public void {|#0:Test|}() => First(3);

                    private static void First(int count) { if (count > 0) Second(count - 1); }

                    private static void Second(int count) => First(count);
                }
            """, Usings);

            await Verify.VerifyAnalyzerAsync(testCode, expectedDiagnostic.WithLocation(0).WithArguments("Test"));
        }

        [Test]
        public async Task AnalyzeNestedFixtureOnlyOnce()
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing("""
                public class Outer
                {
                    [CancelAfter(100)]
                    public class Inner
                    {
                        [Test]
                        public void {|#0:InnerTest|}() { }
                    }

                    [Test]
                    public void OuterTest() { }
                }
            """, Usings);

            await Verify.VerifyAnalyzerAsync(testCode, expectedDiagnostic.WithLocation(0).WithArguments("InnerTest"));
        }

        [Test]
        public async Task AnalyzeWhenThereIsNoCancelAfter()
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing("""
                public class Tests
                {
                    [Test]
                    public Task Test() => Task.Delay(10);
                }
            """, Usings);

            await Verify.VerifyAnalyzerAsync(testCode);
        }
    }
}
#endif
