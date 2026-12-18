using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using NUnit.Analyzers.Helpers;
using NUnit.Analyzers.Tests.Verifiers;
using NUnit.Framework;
using NUnit.Framework.Constraints;

namespace NUnit.Analyzers.Tests.Helpers
{
    public class NUnitEqualityComparerHelperTests
    {
        private static readonly Type[] NumericTypes =
        [
            typeof(decimal), typeof(double), typeof(float), typeof(int), typeof(uint),
            typeof(long), typeof(ulong), typeof(short), typeof(ushort)
        ];

        [TestCase(typeof(string), typeof(int))]
        [TestCase(typeof(string), typeof(bool))]
        [TestCase(typeof(int), typeof(bool))]
        [TestCase(typeof(decimal), typeof(bool))]
        [TestCase(typeof(List<string>), typeof(List<int>), TestName = "FalseWhenCollectionsWithIncompatibleItemTypesProvided")]
        [TestCase(typeof(Dictionary<string, string>), typeof(Dictionary<string, double>), TestName = "FalseWhenDictionariesWithIncompatibleValueTypesProvided")]
        [TestCase(typeof(Dictionary<int, string>), typeof(Dictionary<double, string>), TestName = "FalseWhenDictionariesWithDifferentNumericKeyTypesProvided")]
        [TestCase(typeof(Tuple<string, string>), typeof(Tuple<string, int>), TestName = "FalseWhenTuplesWithIncompatibleElementTypesProvided")]
        public async Task FalseWhenIncompatibleTypesProvided(Type leftType, Type rightType)
        {
            var compilation = await TestSetup.CreateCompilationAsync();
            var leftTypeSymbol = GetTypeSymbol(compilation, leftType);
            var rightTypeSymbol = GetTypeSymbol(compilation, rightType);

            AssertThatCommutativeEqual(leftTypeSymbol, rightTypeSymbol, compilation, Is.False);
        }

        [Test]
        public async Task FalseWhenValueTuplesWithIncompatibleElementTypesProvided()
        {
            var compilation = await TestSetup.CreateCompilationAsync();

            var intTypeSymbol = compilation.GetSpecialType(SpecialType.System_Int32);
            var stringTypeSymbol = compilation.GetSpecialType(SpecialType.System_String);
            var leftTypeSymbol = compilation.CreateTupleTypeSymbol(ImmutableArray.Create<ITypeSymbol>(intTypeSymbol, intTypeSymbol));
            var rightTypeSymbol = compilation.CreateTupleTypeSymbol(ImmutableArray.Create<ITypeSymbol>(intTypeSymbol, stringTypeSymbol));

            AssertThatCommutativeEqual(leftTypeSymbol, rightTypeSymbol, compilation, Is.False);
        }

        [Test]
        public async Task FalseWhenDifferentEnumsProvided()
        {
            var compilation = await TestSetup.CreateCompilationAsync("""
                enum EnumOne { A, B, C }
                enum EnumTwo { A, B, C }
            """);
            var leftTypeSymbol = compilation.GetTypeByMetadataName("EnumOne");
            var rightTypeSymbol = compilation.GetTypeByMetadataName("EnumTwo");

            AssertThatCommutativeEqual(leftTypeSymbol, rightTypeSymbol, compilation, Is.False);
        }

        [Test]
        public async Task FalseWhenDifferentNullableEnumsProvided()
        {
            var compilation = await TestSetup.CreateCompilationAsync("""
                enum EnumOne { A, B, C }
                enum EnumTwo { A, B, C }
            """);
            var nullableTypeSymbol = compilation.GetSpecialType(SpecialType.System_Nullable_T);
            var enumOneSymbol = compilation.GetTypeByMetadataName("EnumOne");
            Assert.That(enumOneSymbol, Is.Not.Null, "Cannot find type 'EnumOne'");
            var leftTypeSymbol = nullableTypeSymbol.Construct(enumOneSymbol);
            var rightTypeSymbol = compilation.GetTypeByMetadataName("EnumTwo");

            AssertThatCommutativeEqual(leftTypeSymbol, rightTypeSymbol, compilation, Is.False);
        }

        [Test]
        public async Task FalseWhenIncompatibleTypesWithCyclicTypesProvided()
        {
            var compilation = await TestSetup.CreateCompilationAsync("""
                class A : IEnumerable<A>
                {
                    public IEnumerator<A> GetEnumerator() => null;
                    IEnumerator IEnumerable.GetEnumerator() => null;
                }

                class B : IEnumerable<B>
                {
                    public IEnumerator<B> GetEnumerator() => null;
                    IEnumerator IEnumerable.GetEnumerator() => null;
                }
            """);
            var leftTypeSymbol = compilation.GetTypeByMetadataName("A");
            var rightTypeSymbol = compilation.GetTypeByMetadataName("B");

            AssertThatCommutativeEqual(leftTypeSymbol, rightTypeSymbol, compilation, Is.False);
        }

        [TestCase(typeof(FileStream), typeof(MemoryStream), TestName = "TrueForStreams")]
        [TestCase(typeof(List<string>), typeof(string[]), TestName = "TrueForDifferentCollectionsWithSameType")]
        [TestCase(typeof(List<string>), typeof(ArrayList), TestName = "TrueForNonGenericCollections")]
        [TestCase(typeof(List<int>), typeof(double[]), TestName = "TrueForDifferentCollectionsWithNumerics")]
        [TestCase(typeof(Dictionary<string, int>), typeof(Dictionary<string, decimal>), TestName = "TrueForDictionariesOfNumerics")]
        [TestCase(typeof(KeyValuePair<string, int>), typeof(KeyValuePair<string, double>), TestName = "TrueForKeyValuePairsOfNumerics")]
        [TestCase(typeof(Tuple<string, double>), typeof(Tuple<string, decimal>), TestName = "TrueForTuplesWithCompatibleElementTypes")]
        public async Task TrueWhenCompatibleTypesProvided(Type leftType, Type rightType)
        {
            var compilation = await TestSetup.CreateCompilationAsync();
            var leftTypeSymbol = GetTypeSymbol(compilation, leftType);
            var rightTypeSymbol = GetTypeSymbol(compilation, rightType);

            AssertThatCommutativeEqual(leftTypeSymbol, rightTypeSymbol, compilation, Is.True);
        }

        [TestCase(typeof(string))]
        [TestCase(typeof(int))]
        [TestCase(typeof(bool))]
        public async Task TrueWhenTypesAreSame(Type type)
        {
            var compilation = await TestSetup.CreateCompilationAsync();
            var typeSymbol = GetTypeSymbol(compilation, type);

            Assert.That(NUnitEqualityComparerHelper.CanBeEqual(typeSymbol, typeSymbol, compilation), Is.True);
        }

        [Test]
        public async Task TrueWhenOneTypeInheritsAnother()
        {
            var compilation = await TestSetup.CreateCompilationAsync("""
                class A { }
                class B : A { }
            """);
            var leftTypeSymbol = compilation.GetTypeByMetadataName("A");
            var rightTypeSymbol = compilation.GetTypeByMetadataName("B");

            AssertThatCommutativeEqual(leftTypeSymbol, rightTypeSymbol, compilation, Is.True);
        }

        [Test]
        public async Task TrueForNumericTypes(
            [ValueSource(nameof(NumericTypes))] Type leftType,
            [ValueSource(nameof(NumericTypes))] Type rightType)
        {
            var compilation = await TestSetup.CreateCompilationAsync();
            var leftTypeSymbol = GetTypeSymbol(compilation, leftType);
            var rightTypeSymbol = GetTypeSymbol(compilation, rightType);

            AssertThatCommutativeEqual(leftTypeSymbol, rightTypeSymbol, compilation, Is.True);
        }

        [Test]
        public async Task TrueWhenSameNullableEnumsProvided()
        {
            var compilation = await TestSetup.CreateCompilationAsync("""
                enum EnumOne { A, B, C }
            """);
            var nullableTypeSymbol = compilation.GetSpecialType(SpecialType.System_Nullable_T);
            var leftTypeSymbol = compilation.GetTypeByMetadataName("EnumOne");
            Assert.That(leftTypeSymbol, Is.Not.Null, "Cannot find type 'EnumOne'");
            var rightTypeSymbol = nullableTypeSymbol.Construct(leftTypeSymbol);

            AssertThatCommutativeEqual(leftTypeSymbol, rightTypeSymbol, compilation, Is.True);
        }

        [Test]
        public async Task TrueWhenValueTuplesWithCompatibleElementTypesProvided()
        {
            var compilation = await TestSetup.CreateCompilationAsync();

            var intTypeSymbol = compilation.GetSpecialType(SpecialType.System_Int32);
            var doubleTypeSymbol = compilation.GetSpecialType(SpecialType.System_Double);
            var leftTypeSymbol = compilation.CreateTupleTypeSymbol(ImmutableArray.Create<ITypeSymbol>(intTypeSymbol, intTypeSymbol));
            var rightTypeSymbol = compilation.CreateTupleTypeSymbol(ImmutableArray.Create<ITypeSymbol>(intTypeSymbol, doubleTypeSymbol));

            AssertThatCommutativeEqual(leftTypeSymbol, rightTypeSymbol, compilation, Is.True);
        }

        [Test]
        public async Task TrueWhenActualHasIEquatableOfExpected()
        {
            var compilation = await TestSetup.CreateCompilationAsync("""
                class A : System.IEquatable<B>
                {
                    public bool Equals(B other) => true;
                }

                class B { }
            """);
            var leftTypeSymbol = compilation.GetTypeByMetadataName("A");
            var rightTypeSymbol = compilation.GetTypeByMetadataName("B");

            AssertThatCommutativeEqual(leftTypeSymbol, rightTypeSymbol, compilation, Is.True);
        }

        [Test]
        public async Task TrueForErrorType()
        {
            var compilation = await TestSetup.CreateCompilationAsync();

            var leftTypeSymbol = compilation.GetSpecialType(SpecialType.System_Int32);
            var rightTypeSymbol = compilation.CreateErrorTypeSymbol(null, "ErrorType", 0);

            AssertThatCommutativeEqual(leftTypeSymbol, rightTypeSymbol, compilation, Is.True);
        }

        [Test]
        public async Task TrueForArrayWithElementErrorType()
        {
            var compilation = await TestSetup.CreateCompilationAsync();

            var errorType = compilation.CreateErrorTypeSymbol(null, "ErrorType", 0);
            var leftTypeSymbol = GetTypeSymbol(compilation, typeof(IEnumerable<int>));
            var rightTypeSymbol = compilation.CreateArrayTypeSymbol(errorType);

            AssertThatCommutativeEqual(leftTypeSymbol, rightTypeSymbol, compilation, Is.True);
        }

        [Test]
        public async Task UriCanEqualStringButStringCanNotEqualUri()
        {
            var compilation = await TestSetup.CreateCompilationAsync();

            var stringSymbol = compilation.GetSpecialType(SpecialType.System_String);
            var uriSymbol = compilation.GetTypeByMetadataName("System.Uri");

            Assert.Multiple(() =>
            {
                Assert.That(NUnitEqualityComparerHelper.CanBeEqual(uriSymbol, stringSymbol, compilation), Is.True);
                Assert.That(NUnitEqualityComparerHelper.CanBeEqual(stringSymbol, uriSymbol, compilation), Is.False);
            });
        }

        private static void AssertThatCommutativeEqual(ITypeSymbol? leftTypeSymbol, ITypeSymbol? rightTypeSymbol, Compilation compilation, Constraint constraint)
        {
            Assert.Multiple(() =>
            {
                Assert.That(NUnitEqualityComparerHelper.CanBeEqual(leftTypeSymbol, rightTypeSymbol, compilation), constraint);
                Assert.That(NUnitEqualityComparerHelper.CanBeEqual(rightTypeSymbol, leftTypeSymbol, compilation), constraint);
            });
        }

        private static ITypeSymbol GetTypeSymbol(Compilation compilation, Type type)
        {
            if (type.IsArray)
            {
                // Unfortunately there is no way nullable knows that IsArray:true -> GetElementType:notnull
                Type? elementType = type.GetElementType();
                Assert.That(elementType, Is.Not.Null, $"Cannot get element type of array type '{type.FullName}'");
                var elementTypeSymbol = GetTypeSymbol(compilation, elementType);
                return compilation.CreateArrayTypeSymbol(elementTypeSymbol);
            }

            if (type.IsConstructedGenericType)
            {
                var fullyQualifiedGenericTypeDefinition = type.GetGenericTypeDefinition().FullName;
                Assert.That(fullyQualifiedGenericTypeDefinition, Is.Not.Null, $"Cannot get fully qualified name of generic type definition for '{type.FullName}'");
                var genericTypeDefinitionSymbol = compilation.GetTypeByMetadataName(fullyQualifiedGenericTypeDefinition);
                Assert.That(genericTypeDefinitionSymbol, Is.Not.Null, $"Cannot find type '{fullyQualifiedGenericTypeDefinition}'");
                var genericArgumentsSymbols = type.GetGenericArguments().Select(t => GetTypeSymbol(compilation, t)).ToArray();

                return genericTypeDefinitionSymbol.Construct(genericArgumentsSymbols);
            }

            Assert.That(type.FullName, Is.Not.Null, $"Cannot get fully qualified name of type '{type.FullName}'");
            INamedTypeSymbol? namedTypeSymbol = compilation.GetTypeByMetadataName(type.FullName);
            Assert.That(namedTypeSymbol, Is.Not.Null, $"Cannot find type '{type.FullName}'");
            return namedTypeSymbol;
        }
    }
}
