namespace Lighthouse.Backend.Models
{
    /// <summary>A value refused when it was built, for several reasons at once; the texts are what the caller of a save reads, in order.</summary>
    public sealed class InvalidValuesException : Exception
    {
        public InvalidValuesException(IReadOnlyList<string> texts)
            : base(string.Join(" ", texts))
        {
            Texts = texts;
        }

        public IReadOnlyList<string> Texts { get; }
    }
}
