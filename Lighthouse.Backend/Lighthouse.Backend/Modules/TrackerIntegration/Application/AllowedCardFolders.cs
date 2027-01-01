using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>The folders of this machine that Lighthouse may read cards from. Each one allows everything below it.</summary>
    public sealed class AllowedCardFolders(IAllowedFolders stored, ICardFolderReader disk)
    {
        public Task<IReadOnlyList<string>> List() => throw new NotImplementedException($"{stored} is not asked yet.");

        /// <summary>Allows one more folder, when it is a full path and the folder can be read.</summary>
        public Task<AllowedFolderVerdict> Add(string folder, CancellationToken cancellationToken)
            => throw new NotImplementedException($"{folder} is neither checked with {disk} nor stored in {stored} yet.");

        public Task Remove(string folder) => throw new NotImplementedException($"{folder} is not taken out of {stored} yet.");

        /// <summary>Whether a folder may be read now: it is an allowed one or below one, can be read, and is behind no link.</summary>
        public Task<AllowedFolderVerdict> Judge(string folder, CancellationToken cancellationToken)
            => throw new NotImplementedException($"{folder} is neither compared with {stored} nor looked at with {disk} yet.");
    }
}
