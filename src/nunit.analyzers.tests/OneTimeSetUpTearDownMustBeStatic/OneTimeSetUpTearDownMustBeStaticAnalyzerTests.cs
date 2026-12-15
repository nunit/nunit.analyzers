using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Analyzers.Constants;
using NUnit.Framework;
using Verify = NUnit.Analyzers.Tests.Verifiers.NUnitCSharpAnalyzerVerifier<NUnit.Analyzers.OneTimeSetUpTearDownMustBeStatic.OneTimeSetUpTearDownMustBeStaticAnalyzer>;

namespace NUnit.Analyzers.Tests.OneTimeSetUpTearDownMustBeStatic
{
    public class OneTimeSetUpTearDownMustBeStaticAnalyzerTests
    {
        private static readonly DiagnosticResult expectedDiagnostic =
            Verify.Diagnostic(AnalyzerIdentifiers.OneTimeSetUpTearDownMustBeStatic);

        [TestCase("OneTimeSetUp")]
        [TestCase("OneTimeTearDown")]
        public async Task ReportsNonStaticOneTimeMethodsForInstancePerTestCase(string attribute)
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing($$"""
                [FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
                public class TestClass
                {
                    [{{attribute}}]
                    public void {|#0:LifecycleMethod|}() { }
                }
                """);

            await Verify.VerifyAnalyzerAsync(testCode, expectedDiagnostic.WithLocation(0));
        }

        [Test]
        public async Task DoesNotReportStaticOneTimeMethodsForInstancePerTestCase()
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing("""
                [FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
                public class TestClass
                {
                    [OneTimeSetUp]
                    public static void SetUp() { }

                    [OneTimeTearDown]
                    public static void TearDown() { }
                }
                """);

            await Verify.VerifyAnalyzerAsync(testCode);
        }

        [Test]
        public async Task DoesNotReportForDefaultOrSingleInstanceLifecycle()
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing("""
                public class DefaultLifecycleFixture
                {
                    [OneTimeSetUp]
                    public void SetUp() { }
                }

                [FixtureLifeCycle(LifeCycle.SingleInstance)]
                public class SingleInstanceFixture
                {
                    [OneTimeTearDown]
                    public void TearDown() { }
                }
                """);

            await Verify.VerifyAnalyzerAsync(testCode);
        }

        [Test]
        public async Task ReportsWhenInstancePerTestCaseIsSpecifiedOnAssembly()
        {
            var testCode = """
                using NUnit.Framework;

                [assembly: FixtureLifeCycle(LifeCycle.InstancePerTestCase)]

                namespace NUnit.Analyzers.Tests.Targets
                {
                    public class TestClass
                    {
                        [OneTimeSetUp]
                        public void {|#0:SetUp|}() { }
                    }
                }
                """;

            await Verify.VerifyAnalyzerAsync(testCode, expectedDiagnostic.WithLocation(0));
        }

        [Test]
        public async Task ClassLifecycleOverridesAssemblyLifecycle()
        {
            var testCode = """
                using NUnit.Framework;

                [assembly: FixtureLifeCycle(LifeCycle.InstancePerTestCase)]

                namespace NUnit.Analyzers.Tests.Targets
                {
                    [FixtureLifeCycle(LifeCycle.SingleInstance)]
                    public class TestClass
                    {
                        [OneTimeSetUp]
                        public void SetUp() { }
                    }
                }
                """;

            await Verify.VerifyAnalyzerAsync(testCode);
        }
    }
}
