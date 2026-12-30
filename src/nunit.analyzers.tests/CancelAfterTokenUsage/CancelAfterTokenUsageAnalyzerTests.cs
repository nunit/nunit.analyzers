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
        [TestCase("", "await PassOn(CancellationToken.None);")]
        [TestCase("", "await PassOn();")]
        [TestCase("CancellationToken token", "await PassOn();")]
        [TestCase("", "await Run(ct => Task.Delay(10, ct));")]
        [TestCase("", "while (!Finished) await Task.Yield();")]
        [TestCase("CancellationToken token", "await Task.Delay(nameof(token).Length);")]
        [TestCase("CancellationToken token", "token = default; await Task.Delay(10);")]
        [TestCase("", "_token = default; await Task.Delay(10);")]
        [TestCase("CancellationToken token", "Create(out token); await Task.Delay(10);")]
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

                    private CancellationToken _token;

                    private static bool Finished => false;

                    private static Task Helper() => Task.Delay(10);

                    private static Task PassOn(CancellationToken ct = default) => Task.Delay(10, ct);

                    private static Task Run(System.Func<CancellationToken, Task> action) => action(CancellationToken.None);

                    private static void Create(out CancellationToken ct) => ct = default;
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
        [TestCase("CancellationToken token", "await PassOn(token);")]
        [TestCase("CancellationToken token", "await Run(ct => Task.Delay(10, ct), token);")]
        [TestCase("CancellationToken token", "_token = token; await Task.Yield();")]
        [TestCase("", "while (!Cancelled) await Task.Yield();")]
        [TestCase("", "await Work;")]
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

                    private static bool Cancelled => TestContext.CurrentContext.CancellationToken.IsCancellationRequested;

                    private static Task Work { get { return Helper(); } }

                    private static Task PassOn(CancellationToken ct) => Task.Delay(10, ct);

                    private static Task Run(System.Func<CancellationToken, Task> action, CancellationToken ct) => action(ct);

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

        [TestCase("[ShortTimeout] public class Tests", "[Test]")]
        [TestCase("public class Tests", "[Test, ShortTimeout]")]
        public async Task AnalyzeWhenAttributeDerivesFromCancelAfter(string fixture, string attributes)
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing($$"""
                public sealed class ShortTimeoutAttribute : CancelAfterAttribute
                {
                    public ShortTimeoutAttribute() : base(100) { }
                }

                {{fixture}}
                {
                    {{attributes}}
                    public void {|#0:Test|}() { }
                }
            """, Usings);

            await Verify.VerifyAnalyzerAsync(testCode, expectedDiagnostic.WithLocation(0).WithArguments("Test"));
        }

        [TestCase("[Other.CancelAfter] public class Tests", "[Test]")]
        [TestCase("public class Tests", "[Test, Other.CancelAfter]")]
        public async Task AnalyzeWhenAttributeOnlySharesTheName(string fixture, string attributes)
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing($$"""
                public static class Other
                {
                    public sealed class CancelAfterAttribute : System.Attribute { }
                }

                {{fixture}}
                {
                    {{attributes}}
                    public void Test() { }
                }
            """, Usings);

            await Verify.VerifyAnalyzerAsync(testCode);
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
