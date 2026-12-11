namespace Lighthouse.Backend.Models
{
    /// <summary>A value refused when it was built; the text is what the caller of a save reads.</summary>
    public sealed class InvalidValueException : Exception
    {
        public InvalidValueException(string text)
            : base(text)
        {
        }
    }
}
