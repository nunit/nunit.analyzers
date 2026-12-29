using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Analyzers.Constants;
using NUnit.Analyzers.Extensions;
using NUnit.Analyzers.Tests.Verifiers;
using NUnit.Framework;

namespace NUnit.Analyzers.Tests.Extensions
{
    [TestFixture]
    public sealed class IMethodSymbolExtensionsTests
    {
        [Test]
        public async Task GetParameterCounts()
        {
            var testCode = """
                namespace NUnit.Analyzers.Tests.Targets.Extensions
                {
                    public sealed class IMethodSymbolExtensionsTestsGetParameterCounts
                    {
                        public void Foo(int a1, int a2, int a3, string b1 = "b1", string b2 = "b2", params char[] c) { }
                    }
                }
            """;
            var (method, _) = await GetMethodSymbolAsync(testCode);
            var (requiredParameters, optionalParameters, paramsCount) = method.GetParameterCounts(null);

            Assert.Multiple(() =>
            {
                Assert.That(requiredParameters, Is.EqualTo(3), nameof(requiredParameters));
                Assert.That(optionalParameters, Is.EqualTo(2), nameof(optionalParameters));
                Assert.That(paramsCount, Is.EqualTo(1), nameof(paramsCount));
            });
        }

        [TestCase("CancellationToken token", 0, 1)]
        [TestCase("CancellationToken token = default", 0, 1)]
        [TestCase("int number, CancellationToken token = default", 1, 1)]
        [TestCase("CancellationToken token, int number", 2, 0)]
        [TestCase("CancellationToken? token", 1, 0)]
        [TestCase("ref CancellationToken token", 1, 0)]
        public async Task GetParameterCountsWithCancellationToken(string parameters, int required, int optional)
        {
            var testCode = $$"""
                using System.Threading;

                namespace NUnit.Analyzers.Tests.Targets.Extensions
                {
                    public sealed class IMethodSymbolExtensionsTestsGetParameterCounts
                    {
                        public void Foo({{parameters}}) { }
                    }
                }
            """;
            var (method, compilation) = await GetMethodSymbolAsync(testCode);
            INamedTypeSymbol? cancellationTokenType = compilation.GetTypeByMetadataName(NUnitV4FrameworkConstants.FullNameOfCancellationToken);

            var (requiredParameters, optionalParameters, paramsCount) = method.GetParameterCounts(cancellationTokenType);

            Assert.Multiple(() =>
            {
                Assert.That(requiredParameters, Is.EqualTo(required), nameof(requiredParameters));
                Assert.That(optionalParameters, Is.EqualTo(optional), nameof(optionalParameters));
                Assert.That(paramsCount, Is.EqualTo(0), nameof(paramsCount));
            });
        }

        private static async Task<(IMethodSymbol MethodSymbol, Compilation Compilation)> GetMethodSymbolAsync(string code)
        {
            var rootCompilationAndModel = await TestSetup.GetRootCompilationAndModelAsync(code);

            MethodDeclarationSyntax methodDeclaration = rootCompilationAndModel.Node
                .DescendantNodes().OfType<TypeDeclarationSyntax>().Single()
                .DescendantNodes().OfType<MethodDeclarationSyntax>().Single();
            IMethodSymbol? methodSymbol = rootCompilationAndModel.Model.GetDeclaredSymbol(methodDeclaration);

            Assert.That(methodSymbol, Is.Not.Null, $"Cannot find symbol for {methodDeclaration.Identifier}");

            return (methodSymbol!, rootCompilationAndModel.Compilation);
        }
    }
}
