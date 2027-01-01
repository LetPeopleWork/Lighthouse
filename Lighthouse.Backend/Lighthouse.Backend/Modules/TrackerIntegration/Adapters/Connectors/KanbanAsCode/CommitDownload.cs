using System.Text;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// Downloads the Markdown files of one commit and decides what to ask for it. The folders come first, without the files, and
    /// then only the Markdown files. A server that cannot do that, or refuses it, is asked once for everything.
    /// </summary>
    internal sealed class CommitDownload(GitConversation conversation, NewestCommit newest, ReadAllowance allowance)
    {
        private const string TheLastLine = "done";

        /// <summary>The content of every Markdown file, by its path.</summary>
        /// <exception cref="KanbanAsCodeReadException">The server refused, or a file did not come.</exception>
        public async Task<IReadOnlyDictionary<string, byte[]>> MarkdownFilesAsync(CancellationToken stop)
            => await WithoutOtherFilesAsync(stop) ?? await WithEverythingAsync(stop);

        private async Task<IReadOnlyDictionary<string, byte[]>?> WithoutOtherFilesAsync(CancellationToken stop)
        {
            if (!newest.CanComeWithoutFiles || await AskAsync([newest.Id], ofTheCommit: true, withFiles: false, stop) is not { } folders)
            {
                return null;
            }

            // Some servers send the files although they were not wanted. Then nothing is left to ask for.
            var files = RepositoryFolders.MarkdownFilesOf(newest.Id, folders, allowance);
            var missing = files.Values.Where(id => folders.File(id) is null).ToHashSet();
            if (missing.Count == 0)
            {
                return ContentsOf(files, folders.File);
            }

            return await AskAsync(missing, ofTheCommit: false, withFiles: true, stop) is { } rest
                ? ContentsOf(files, id => folders.File(id) ?? rest.File(id))
                : null;
        }

        private async Task<IReadOnlyDictionary<string, byte[]>> WithEverythingAsync(CancellationToken stop)
        {
            var everything = await AskAsync([newest.Id], ofTheCommit: true, withFiles: true, stop) ?? throw KanbanAsCodeReadException.NotUnderstood();
            return ContentsOf(RepositoryFolders.MarkdownFilesOf(newest.Id, everything, allowance), everything.File);
        }

        // A file that is not there ends the read. Left out, it would look like a card that somebody deleted.
        private static Dictionary<string, byte[]> ContentsOf(IReadOnlyDictionary<string, ObjectId> files, Func<ObjectId, byte[]?> contentOf)
            => files.ToDictionary(file => file.Key, file => contentOf(file.Value) ?? throw KanbanAsCodeReadException.NotUnderstood(), StringComparer.Ordinal);

        /// <summary>The objects the server sent, or nothing when it refuses this question.</summary>
        private Task<PackedObjects?> AskAsync(HashSet<ObjectId> wanted, bool ofTheCommit, bool withFiles, CancellationToken stop)
        {
            var withoutHistory = ofTheCommit && newest.CanComeWithoutHistory;
            return conversation.AskForObjectsAsync(Question(wanted, withoutHistory, withFiles), answer => ReadAsync(answer, withoutHistory, stop), stop);
        }

        private byte[] Question(HashSet<ObjectId> wanted, bool withoutHistory, bool withFiles)
        {
            List<string> conditions = [];
            if (withoutHistory)
            {
                conditions.Add("deepen 1");
            }

            if (!withFiles)
            {
                conditions.Add($"{NewestCommit.WithoutFiles} blob:none");
            }

            // The first line also says how the answer has to look. An older server does not know that there are two formats.
            // Azure DevOps refuses a client that cannot read several answers. We can offer it safely: servers answer once for each
            // commit the client already has, and we never name one.
            var form = (newest.CanAnswerMoreThanOnce ? $" {NewestCommit.SeveralAnswers}" : string.Empty)
                + $" {NewestCommit.DataAndMessagesApart}"
                + (withFiles ? string.Empty : $" {NewestCommit.WithoutFiles}")
                + (newest.Format == ObjectFormat.Sha1 ? string.Empty : $" object-format={newest.Format.Name}");
            var length = ((long)wanted.Count * PacketLines.LengthOf(Want(newest.Id))) + form.Length
                + conditions.Sum(PacketLines.LengthOf) + PacketLines.LengthOfAnEnd + PacketLines.LengthOf(TheLastLine);
            allowance.Take(length);
            var question = new byte[length];
            using var writing = new MemoryStream(question);
            foreach (var id in wanted)
            {
                PacketLines.Write(writing, Want(id) + form);
                form = string.Empty;
            }

            conditions.ForEach(condition => PacketLines.Write(writing, condition));
            PacketLines.WriteEnd(writing);
            PacketLines.Write(writing, TheLastLine);
            return question;
        }

        private string Want(ObjectId id) => $"want {newest.Format.TextOf(id)}";

        private async Task<PackedObjects?> ReadAsync(PacketLines answer, bool withoutHistory, CancellationToken stop)
        {
            if (withoutHistory && !await SkipTheEndOfTheHistoryAsync(answer, stop))
            {
                return null;
            }

            // We never say what we already have, so the server always answers that it knows of nothing.
            switch (await answer.NextAsync(stop))
            {
                case PacketLine.Refusal:
                    return null;
                case PacketLine.Content { Bytes.Span: var line } when line.SequenceEqual("NAK"u8):
                    return await answer.ObjectsAsync(stop) is { } objects ? PackedObjects.Unpack(objects, newest.Format, allowance) : null;
                default:
                    throw KanbanAsCodeReadException.NotUnderstood();
            }
        }

        // A server that leaves the history out names the commits at which it stopped. Says whether it did not refuse.
        private static async Task<bool> SkipTheEndOfTheHistoryAsync(PacketLines answer, CancellationToken stop)
        {
            while (true)
            {
                switch (await answer.NextAsync(stop))
                {
                    case PacketLine.End:
                        return true;
                    case PacketLine.Refusal:
                        return false;
                    case PacketLine.Content { Bytes.Span: var line } when line.StartsWith("shallow "u8):
                        break;
                    default:
                        throw KanbanAsCodeReadException.NotUnderstood();
                }
            }
        }
    }
}
