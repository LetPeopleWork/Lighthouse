using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain
{
    /// <summary>A connection default that names Additional Fields of the connection, and what that default is called.</summary>
    public sealed record ConnectionFieldDefault(
        ConnectionDefaultSetting Setting,
        DefaultHeldFor HeldFor,
        Func<OwnerTerms, string> NameIn,
        Func<WorkTrackingSystemConnection, IReadOnlyList<int>> FieldsOn,
        Action<WorkTrackingSystemConnection, int?> PointAt,
        Action<WorkTrackingSystemConnection, EstimationBundle>? HoldBundle = null,
        Func<WorkTrackingSystemConnection, EstimationBundle>? BundleOn = null,
        Action<WorkTrackingSystemConnection, ParentSources?>? HoldParentSources = null,
        Func<WorkTrackingSystemConnection, ParentSources?>? ParentSourcesOn = null)
    {
        /// <summary>The name in the words Lighthouse seeds, for the log an operator reads.</summary>
        public string FieldName => NameIn(OwnerTerms.Seeded);

        /// <summary>The field this default answers with where only one can be named.</summary>
        public int? FirstFieldOn(WorkTrackingSystemConnection connection) => FieldsOn(connection) is [var first, ..] ? first : null;
    }
}
