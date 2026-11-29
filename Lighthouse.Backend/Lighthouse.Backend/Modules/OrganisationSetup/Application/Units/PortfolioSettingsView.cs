using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    /// <summary>The stored Portfolio whose settings were asked for, or that no such Portfolio is stored.</summary>
    public abstract record PortfolioSettingsView
    {
        private PortfolioSettingsView()
        {
        }

        public sealed record Found(Portfolio Portfolio) : PortfolioSettingsView;

        public sealed record PortfolioNotFound(int PortfolioId) : PortfolioSettingsView;
    }
}
