using Microsoft.CodeAnalysis;
using NUnit.Analyzers.Constants;

namespace NUnit.Analyzers.Extensions
{
    internal static class CompilationExtensions
    {
        internal static INamedTypeSymbol? GetImplicitCancellationTokenType(this Compilation compilation)
        {
            // NUnit 4.1 introduced both CancelAfterAttribute and injection of a trailing
            // CancellationToken. The attribute need not be applied for injection to work.
            return compilation.GetTypeByMetadataName(NUnitV4FrameworkConstants.FullNameOfCancelAfterAttribute) is null
                ? null
                : compilation.GetTypeByMetadataName(NUnitV4FrameworkConstants.FullNameOfCancellationToken);
        }
    }
}
