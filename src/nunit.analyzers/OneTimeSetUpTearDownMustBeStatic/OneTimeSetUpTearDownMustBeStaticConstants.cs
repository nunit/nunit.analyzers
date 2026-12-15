namespace NUnit.Analyzers.OneTimeSetUpTearDownMustBeStatic
{
    internal static class OneTimeSetUpTearDownMustBeStaticConstants
    {
        internal const string Title = "OneTimeSetUp and OneTimeTearDown methods must be static with InstancePerTestCase";
        internal const string Message = "OneTimeSetUp and OneTimeTearDown methods must be static when using LifeCycle.InstancePerTestCase";
        internal const string Description = "OneTimeSetUp and OneTimeTearDown methods must be static when the fixture lifecycle is InstancePerTestCase.";
    }
}
