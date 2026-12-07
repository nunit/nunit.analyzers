namespace NUnit.Analyzers.DoNotUseNullForgivenessOperator
{
    internal static class DoNotUseNullForgivenessOperatorConstants
    {
        internal const string Title = "Replace null forgiveness operator (!) with Assert.That(value, Is.Not.Null)";
        internal const string Message = "Never use the null forgiveness operator in Fixtures use Assert.That(value, Is.Not.Null) instead";
        internal const string Description = "Never use the null forgiveness operator in Fixtures use Assert.That(value, Is.Not.Null) instead.";
    }
}
