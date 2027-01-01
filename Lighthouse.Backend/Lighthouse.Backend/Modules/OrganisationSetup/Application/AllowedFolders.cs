using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    /// <summary>The list is one row of the settings, so that a backup holds it.</summary>
    public sealed class AllowedFolders(IAppSettingStore store) : IAllowedFolders
    {
        public Task<IReadOnlyList<string>> Read() => throw new NotImplementedException($"{AppSettingKeys.AllowedCardFolders} is not read from {store} yet.");

        public Task Store(IReadOnlyList<string> folders) => throw new NotImplementedException($"{folders.Count} folders are not written to {store} yet.");
    }
}
