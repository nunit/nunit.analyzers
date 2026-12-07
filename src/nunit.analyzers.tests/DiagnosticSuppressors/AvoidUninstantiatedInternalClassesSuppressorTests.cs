using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Analyzers.DiagnosticSuppressors;
using NUnit.Analyzers.Tests.Verifiers;
using NUnit.Framework;

namespace NUnit.Analyzers.Tests.DiagnosticSuppressors
{
    internal class AvoidUninstantiatedInternalClassesSuppressorTests
    {
        private const string CalculatorClass = """
            internal sealed class {|#0:Calculator|}
            {
                private readonly Calculation _calculation;

                public Calculator(Calculation calculation) => _calculation = calculation;

                public int Calculate(int op1, int op2)
                {
                    return _calculation == Calculation.Add ? op1 + op2 : op1 - op2;
                }

                public enum Calculation
                {
                    Add,
                    Subtract,
                }
            }

        """;

        private const string CalculatorTest = """
            internal sealed class {|#1:CalculatorTests|}
            {
                [Test]
                public void TestAdd()
                {
                    var instance = new Calculator(Calculator.Calculation.Add);
                    var result = instance.Calculate(3, 4);
                    Assert.That(result, Is.EqualTo(7));
                }

                [Test]
                public void TestSubtract()
                {
                    var instance = new Calculator(Calculator.Calculation.Subtract);
                    var result = instance.Calculate(3, 4);
                    Assert.That(result, Is.EqualTo(-1));
                }
            }

        """;

        private const string TestDataClass = """
            internal sealed class {|#2:TestData|} : IEnumerable
            {
                public IEnumerator GetEnumerator()
                {
                    yield return "Hello";
                    yield return "World";
                }
            }

        """;

        private const string TestFixtureWithParameterizedTestMethod = """
            [TestFixture]
            public sealed class TestFixture
            {
                [TestCaseSource(typeof(TestData))]
                public void ParameterizedTestMethod(string value)
                {
                    Assert.That(value, Is.Not.Null);
                    Assert.That(value, Has.Length.EqualTo(5));
                }
            }

        """;

        private const string ParameterizedTestFixture = """
            [TestFixtureSource(typeof(TestData))]
            public sealed class ParameterizedTestFixture
            {
                private readonly string value;

                public ParameterizedTestFixture(string value)
                {
                    this.value = value;
                }

                [Test]
                public void MustBeNotNull()
                {
                    Assert.That(value, Is.Not.Null);
                }

                [Test]
                public void MustBeFiveCharactersLong()
                {
                    Assert.That(value, Has.Length.EqualTo(5));
                }
            }

        """;

        private const int CalculatorLocation = 0;
        private const int CalculatorTestsLocation = 1;
        private const int TestDataLocation = 2;

        private const string SearchAllSourcesForTestCaseUsages = "dotnet_diagnostic.NUnit3003.search_all_code_for_use_as_data_source = true";
        private DiagnosticAnalyzer analyzer;

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            // Find the NetAnalyzers assembly (note version should match the one referenced)
            string netAnalyzersPath = Path.Combine(PathHelper.GetNuGetPackageDirectory(),
                "microsoft.codeanalysis.netanalyzers/8.0.0/analyzers/dotnet/cs/Microsoft.CodeAnalysis.CSharp.NetAnalyzers.dll");
            Assembly netAnalyzerAssembly = Assembly.LoadFrom(netAnalyzersPath);
            Type? analyzerType = netAnalyzerAssembly.GetType("Microsoft.CodeQuality.CSharp.Analyzers.Maintainability.CSharpAvoidUninstantiatedInternalClasses", true);
            Assert.That(analyzerType, Is.Not.Null, "Could not find the CSharpAvoidUninstantiatedInternalClasses analyzer type in the Microsoft.CodeAnalysis.CSharp.NetAnalyzers assembly.");
            var instance = Activator.CreateInstance(analyzerType);
            Assert.That(instance, Is.Not.Null, "Could not create an instance of the CSharpAvoidUninstantiatedInternalClasses analyzer type.");
            this.analyzer = (DiagnosticAnalyzer)instance;
        }

        [Test]
        public async Task NonTestClass()
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing(CalculatorClass);

            await this.VerifySuppressionAsync([testCode], CalculatorLocation, isSuppressed: false);
        }

        [Test]
        public async Task TestClass()
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing($$"""
                {{CalculatorClass}}
                {{CalculatorTest}}

            """);

            await this.VerifySuppressionAsync([testCode], CalculatorTestsLocation, isSuppressed: true);
        }

        [Test]
        public async Task TestClassNotUsedAsTestSource()
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing(TestDataClass, "using System.Collections;");

            await this.VerifySuppressionAsync([testCode], TestDataLocation, isSuppressed: false, SearchAllSourcesForTestCaseUsages);
        }

        [Test]
        public async Task TestClassUsedAsTestCaseSource()
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing($$"""
                {{TestDataClass}}
                {{TestFixtureWithParameterizedTestMethod}}
                """, additionalUsings: "using System.Collections;");

            await this.VerifySuppressionAsync([testCode], TestDataLocation, isSuppressed: true, SearchAllSourcesForTestCaseUsages);
        }

        [Test]
        public async Task TestClassUsedAsTestFixtureSource()
        {
            var testCode = TestUtility.WrapClassInNamespaceAndAddUsing($$"""
                {{TestDataClass}}
                {{ParameterizedTestFixture}}
                """, additionalUsings: "using System.Collections;");

            await this.VerifySuppressionAsync([testCode], TestDataLocation, isSuppressed: true, SearchAllSourcesForTestCaseUsages);
        }

        [Test]
        public async Task TestClassUsedInMultipleSourceFiles()
        {
            var testDataCode = TestUtility.WrapClassInNamespaceAndAddUsing(TestDataClass, additionalUsings: "using System.Collections;");
            var testFixtureCode = TestUtility.WrapClassInNamespaceAndAddUsing(TestFixtureWithParameterizedTestMethod);
            var parameterizedTestFixtureCode = TestUtility.WrapClassInNamespaceAndAddUsing(ParameterizedTestFixture);

            await this.VerifySuppressionAsync([testDataCode, testFixtureCode, parameterizedTestFixtureCode], TestDataLocation, isSuppressed: true, SearchAllSourcesForTestCaseUsages);

            // Test that the suppressor does not suppress when the setting is not set
            await this.VerifySuppressionAsync([testDataCode, testFixtureCode, parameterizedTestFixtureCode], TestDataLocation, isSuppressed: false);

            // Test that the suppressor does not suppress when the setting is explicitly disabled
            await this.VerifySuppressionAsync([testDataCode, testFixtureCode, parameterizedTestFixtureCode], TestDataLocation, isSuppressed: false,
                "dotnet_diagnostic.NUnit3003.search_all_code_for_use_as_data_source = false");
        }

        private async Task VerifySuppressionAsync(string[] sources, int markupKey, bool isSuppressed, string? analyzerConfig = null)
        {
            string id = this.analyzer.SupportedDiagnostics[0].Id;
            Assert.That(new AvoidUninstantiatedInternalClassSuppressor().SupportedSuppressions.Select(x => x.SuppressedDiagnosticId), Does.Contain(id));

            var test = new NUnitCSharpSuppressorTest<AvoidUninstantiatedInternalClassSuppressor>
            {
                SuppressedAnalyzers = { this.analyzer },
                ExpectedDiagnostics =
                {
                    new DiagnosticResult(id, DiagnosticSeverity.Warning).WithLocation(markupKey).WithIsSuppressed(isSuppressed),
                },
            };

            foreach (string source in sources)
            {
                test.TestState.Sources.Add(source);
            }

            if (analyzerConfig is not null)
            {
                test.TestState.AddAnalyzerConfig(analyzerConfig);
            }

            await test.RunAsync(TestSetup.CancellationToken);
        }
    }
}
