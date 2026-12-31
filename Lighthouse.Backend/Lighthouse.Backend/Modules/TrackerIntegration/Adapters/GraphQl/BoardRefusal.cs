using Lighthouse.Backend.Models.Validation;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>Why there are no boards to answer with.</summary>
    /// <param name="Code">NO_BOARDS, or the tracker's own code. A text and no closed list, because every tracker has codes of its own.</param>
    /// <param name="Field">The option that has to change, when the tracker can tell.</param>
    public sealed record BoardRefusal(string Code, string Message, string? TechnicalDetails, string? Field)
    {
        internal static BoardRefusal NoBoards() => new("NO_BOARDS", "The tracker of this connection has no boards.", null, null);

        internal static BoardRefusal Of(ConnectionValidationResult verdict) => new(verdict.Code, verdict.Message, verdict.TechnicalDetails, verdict.FieldName);
    }
}
