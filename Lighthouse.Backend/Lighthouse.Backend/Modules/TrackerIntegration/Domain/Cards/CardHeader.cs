namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>What stands between the two <c>---</c> lines at the top of a file, and whether there is text below it.</summary>
    public abstract record CardHeader
    {
        private CardHeader()
        {
        }

        public sealed record Readable(HeaderValue.Fields Fields, bool HasTextBelow) : CardHeader;

        /// <summary>The file has no header, or one without a field.</summary>
        public sealed record Missing : CardHeader;

        public sealed record Unreadable(string Reason) : CardHeader;
    }
}
