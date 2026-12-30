using Lighthouse.Backend.Models.Validation;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>What came of trying a connection at its tracker, in the tracker's own words.</summary>
    /// <param name="Code">"valid" when it works. A text and no closed list, because every tracker has codes of its own.</param>
    /// <param name="Field">The option that has to change, when the tracker can tell.</param>
    public sealed record ConnectionVerdict(string Code, string Message, string? TechnicalDetails, string? Field)
    {
        public static ConnectionVerdict Of(ConnectionValidationResult result) => new(result.Code, result.Message, result.TechnicalDetails, result.FieldName);
    }
}
