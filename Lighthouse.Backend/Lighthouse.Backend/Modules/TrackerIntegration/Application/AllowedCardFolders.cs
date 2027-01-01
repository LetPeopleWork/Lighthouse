using System.Diagnostics;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>The folders of this machine that Lighthouse may read cards from. Each one allows everything below it.</summary>
    public sealed class AllowedCardFolders(IAllowedFolders stored, ICardFolderReader disk)
    {
        private static readonly AllowedFolderVerdict NotAFullPath = new AllowedFolderVerdict.Refused("Enter the full path of the folder, for example /storage/repos.");

        public Task<IReadOnlyList<string>> List() => stored.Read();

        /// <summary>Allows one more folder, when it is a full path and the folder can be read.</summary>
        public async Task<AllowedFolderVerdict> Add(string folder, CancellationToken cancellationToken)
        {
            if (FullPath.In(folder) is not { } entered)
            {
                return NotAFullPath;
            }

            var verdict = VerdictOn(entered, await disk.AccessTo(entered.Text, entered.Text, cancellationToken));
            if (verdict is AllowedFolderVerdict.Allowed)
            {
                await Keep(entered);
            }

            return verdict;
        }

        public async Task Remove(string folder)
            => await stored.Store([.. (await stored.Read()).Where(entry => entry != folder)]);

        /// <summary>Whether a folder may be read now: it is an allowed one or below one, can be read, and is behind no link.</summary>
        public async Task<AllowedFolderVerdict> Judge(string folder, CancellationToken cancellationToken)
        {
            if (FullPath.In(folder) is not { } asked)
            {
                return NotAFullPath;
            }

            // Of two entries that hold the folder, the longer one has less of the path below it, so fewer links can be in the way.
            return (await stored.Read()).Where(asked.IsInside).MaxBy(entry => entry.Length) is { } allowed
                ? VerdictOn(asked, await disk.AccessTo(asked.Text, allowed, cancellationToken))
                : new AllowedFolderVerdict.Refused($"Lighthouse may not read the folder '{asked.Text}'. A System Admin can allow it under Settings › System › Connections.");
        }

        /// <summary>The sentence for a folder that cannot be read.</summary>
        public static string ReasonFor(FolderAccess access, string folder) => access switch
        {
            FolderAccess.NotThere => $"There is no folder '{folder}'. If Lighthouse runs in Docker, enter the path inside the container.",
            FolderAccess.NoRight => $"Lighthouse has no right to read the folder '{folder}'.",
            FolderAccess.NotReached => $"The folder '{folder}' could not be read. Check that its drive is connected.",
            FolderAccess.BehindALink behind => $"The folder '{behind.Link}' is a link. Allow the folder it leads to instead.",
            _ => throw new UnreachableException($"No sentence is written for {access}."),
        };

        private static AllowedFolderVerdict VerdictOn(FullPath folder, FolderAccess access)
            => access is FolderAccess.Readable
                ? new AllowedFolderVerdict.Allowed(folder.Text)
                : new AllowedFolderVerdict.Refused(ReasonFor(access, folder.Text));

        private async Task Keep(FullPath folder)
        {
            var allowed = await stored.Read();
            if (!allowed.Any(folder.IsTheSameAs))
            {
                await stored.Store([.. allowed, folder.Text]);
            }
        }

        /// <summary>A full path with every <c>..</c> worked out and no separator at its end.</summary>
        private sealed class FullPath
        {
            private static readonly StringComparison AsTheSystemCompares = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

            private FullPath(string text)
            {
                Text = text;
            }

            public string Text { get; }

            /// <summary>Drops spaces around the path, and the quotes that Windows puts around a path it copies.</summary>
            public static FullPath? In(string entered)
            {
                var trimmed = entered.Trim();
                var path = trimmed is ['"', .. var quoted, '"'] ? quoted.Trim() : trimmed;
                return Path.IsPathFullyQualified(path) && !path.Contains('\0')
                    ? new FullPath(Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)))
                    : null;
            }

            public bool IsTheSameAs(string folder) => string.Equals(Text, folder, AsTheSystemCompares);

            public bool IsInside(string folder)
                => IsTheSameAs(folder) || Text.StartsWith(Path.EndsInDirectorySeparator(folder) ? folder : $"{folder}{Path.DirectorySeparatorChar}", AsTheSystemCompares);
        }
    }
}
