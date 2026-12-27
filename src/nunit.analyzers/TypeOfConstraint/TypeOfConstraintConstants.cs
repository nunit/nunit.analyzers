namespace NUnit.Analyzers.TypeOfConstraint
{
    internal static class TypeOfConstraintConstants
    {
        public const string Title = "Use Is.TypeOf for exact type comparisons";
        public const string Message = "Use Is.TypeOf instead of comparing the result of GetType() with Is.EqualTo";
        public const string Description = "Use the Is.TypeOf constraint to check the exact runtime type of an object.";
    }
}
