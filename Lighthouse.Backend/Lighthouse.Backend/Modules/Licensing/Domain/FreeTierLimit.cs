using System.Globalization;

namespace Lighthouse.Backend.Modules.Licensing.Domain
{
    /// <summary>How many units of one level a free licence may hold, and what a refusal says.</summary>
    public sealed record FreeTierLimit(int Limit)
    {
        public bool Exceeded(int count) => Limit < 0;

        public string Message(string unitWord, string unitWordPlural) => Limit.ToString(CultureInfo.InvariantCulture);
    }
}
