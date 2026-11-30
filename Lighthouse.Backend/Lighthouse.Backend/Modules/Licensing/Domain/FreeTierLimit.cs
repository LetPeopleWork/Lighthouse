using System.Globalization;

namespace Lighthouse.Backend.Modules.Licensing.Domain
{
    /// <summary>How many units of one level a free licence may hold, and what a refusal says.</summary>
    public sealed record FreeTierLimit(int Limit)
    {
        public bool Exceeded(int count) => count > Limit;

        public string Message(string unitWord, string unitWordPlural)
            => string.Create(CultureInfo.InvariantCulture, $"Free users can use up to {Limit} {(Limit == 1 ? unitWord : unitWordPlural)}.");
    }
}
