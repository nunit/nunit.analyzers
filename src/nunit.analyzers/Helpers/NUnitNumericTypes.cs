using System;
using Microsoft.CodeAnalysis;

namespace NUnit.Analyzers.Helpers
{
    public sealed class NUnitNumericTypes
    {
        internal static readonly Version FirstVersionWithExtendedNumericComparison = new(5, 1);

        private readonly INamedTypeSymbol? halfType;
        private readonly INamedTypeSymbol? int128Type;
        private readonly INamedTypeSymbol? uint128Type;

        internal NUnitNumericTypes(Compilation compilation)
        {
            this.halfType = compilation.GetTypeByMetadataName("System.Half");
            this.int128Type = compilation.GetTypeByMetadataName("System.Int128");
            this.uint128Type = compilation.GetTypeByMetadataName("System.UInt128");
        }

        internal static bool IsStandardNumericType(ITypeSymbol type) =>
            type.SpecialType is
                SpecialType.System_Decimal or
                SpecialType.System_Double or
                SpecialType.System_Single or
                /* SpecialType.System_Char or  // Exception has separate comparision */
                SpecialType.System_Byte or
                SpecialType.System_SByte or
                SpecialType.System_Int16 or
                SpecialType.System_Int32 or
                SpecialType.System_Int64 or
                SpecialType.System_UInt16 or
                SpecialType.System_UInt32 or
                SpecialType.System_UInt64;

        internal bool IsAdditionalNumericType(ITypeSymbol type) =>
            SymbolEqualityComparer.Default.Equals(type, this.halfType) ||
            SymbolEqualityComparer.Default.Equals(type, this.int128Type) ||
            SymbolEqualityComparer.Default.Equals(type, this.uint128Type);

        // Roslyn classifies conversions involving Half, Int128 and UInt128 as user-defined.
        internal bool CanCompareWithAdditionalNumericType(ITypeSymbol actualType, ITypeSymbol expectedType)
        {
            if (this.IsAdditionalNumericType(actualType))
                return IsBuiltInNumericType(expectedType) || this.IsAdditionalNumericType(expectedType);

            return IsBuiltInNumericType(actualType) && this.IsAdditionalNumericType(expectedType);
        }

        private static bool IsBuiltInNumericType(ITypeSymbol type) =>
            IsStandardNumericType(type) ||
            type.SpecialType is SpecialType.System_Char or SpecialType.System_IntPtr or SpecialType.System_UIntPtr;
    }
}
