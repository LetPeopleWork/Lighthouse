using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    /// <summary>The stored Team whose settings were asked for, or that no such Team is stored.</summary>
    public abstract record TeamSettingsView
    {
        private TeamSettingsView()
        {
        }

        public sealed record Found(Team Team) : TeamSettingsView;

        public sealed record TeamNotFound(int TeamId) : TeamSettingsView;
    }
}
