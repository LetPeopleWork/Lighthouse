namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>Keeps the folders a System Admin allows Lighthouse to read.</summary>
    public interface IAllowedFolders
    {
        Task<IReadOnlyList<string>> Read();

        /// <summary>Takes the whole list.</summary>
        Task Store(IReadOnlyList<string> folders);
    }
}
