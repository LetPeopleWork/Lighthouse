using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>A connection default as it was before a save, with what it names after it and who follows it.</summary>
    internal sealed record ChangedConnectionDefault(
        string Name,
        NamedField Before,
        NamedField After,
        OwnerWords Owners,
        Func<WorkTrackingSystemConnection, List<string>> FollowersOf);
}
