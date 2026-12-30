using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>
    /// The defaults a save sends for a connection. What it means by a list of parent sources depends on the list that is
    /// held, because an older client sends back the list it read beside the one field it changed.
    /// </summary>
    public interface ISentConnectionDefaults
    {
        /// <summary>The defaults that are given a value; one that is only cleared is not among them.</summary>
        IEnumerable<ConnectionDefaultSetting> Named();

        /// <summary>Names that were sent with a value and that no default of this version has.</summary>
        IEnumerable<string> NamedButNotHeld();

        bool Sends(ConnectionDefaultSetting setting);

        int? FieldOf(ConnectionDefaultSetting setting);

        IReadOnlyList<int> FieldsOf(ConnectionDefaultSetting setting, ParentSources? held);

        ParentSourcesChoice? ParentSourcesChoiceFor(ConnectionDefaultSetting setting, ParentSources? held);

        EstimationBundle? BundleOf(ConnectionDefaultSetting setting);
    }
}
