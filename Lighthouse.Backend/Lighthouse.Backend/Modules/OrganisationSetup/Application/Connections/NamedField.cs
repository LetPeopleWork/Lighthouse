using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>A connection default as it stands: the field it names, for Estimation the whole bundle, and for parent sources the whole list as text.</summary>
    public sealed record NamedField(int? FieldId, string? FieldName, EstimationBundle? Bundle = null, string? SourcesText = null)
    {
        public static readonly NamedField Nothing = new(null, null);

        // A rename keeps the field, so it is not a change of the default; for Estimation the unit, the
        // non-numeric switch and the categories are part of the default too.
        public bool IsTheSameDefaultAs(NamedField other)
            => FieldId == other.FieldId && Equals(Bundle, other.Bundle) && SourcesText == other.SourcesText;

        /// <summary>How the log names the default, or null when it names no field.</summary>
        public string? Description => Bundle is null || FieldName is null ? FieldName : DescribeTheEstimation(FieldName, Bundle);

        private static string DescribeTheEstimation(string fieldName, EstimationBundle bundle)
            => bundle.UseNonNumericEstimation
                ? $"{bundle.NamedWith(fieldName)}, categories [{string.Join(", ", bundle.CategoryValues)}]"
                : bundle.NamedWith(fieldName);
    }
}
