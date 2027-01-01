using System.Buffers;
using System.Text;
using System.Text.Unicode;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// Walks the folders of a commit and names its Markdown files. A small answer can describe a huge number of files, when a
    /// folder holds another one under many names, or when names are long and folders deep. So every entry is counted with all its
    /// bytes each time it is walked over, and every path before it is put together.
    /// </summary>
    internal static class RepositoryFolders
    {
        private static readonly byte[] MarkdownExtension = Encoding.ASCII.GetBytes(CardFile.Extension);

        private enum EntryKind
        {
            Folder = 0x4000,
            File = 0x8000,
            Link = 0xa000,
            AnotherRepository = 0xe000,
        }

        /// <summary>The path and the ID of every Markdown file. A link is a file too: its text is the path it leads to, and it is never followed.</summary>
        public static IReadOnlyDictionary<string, ObjectId> MarkdownFilesOf(ObjectId commit, PackedObjects objects, ReadAllowance allowance)
        {
            Dictionary<string, ObjectId> files = new(StringComparer.Ordinal);
            Stack<(string Path, ObjectId Id)> folders = new([(string.Empty, RootOf(commit, objects))]);
            while (folders.TryPop(out var folder))
            {
                ReadOnlySpan<byte> entries = objects.Folder(folder.Id) ?? throw KanbanAsCodeReadException.NotUnderstood();
                while (!entries.IsEmpty)
                {
                    allowance.TakeOneThing();
                    var before = entries.Length;
                    var entry = NextEntry(ref entries, objects.Format);
                    allowance.Take(before - entries.Length);
                    if (entry.Kind == EntryKind.Folder)
                    {
                        folders.Push((PathOf(folder.Path, entry.Name, "/", allowance), entry.Id));
                    }
                    else if (entry.Kind != EntryKind.AnotherRepository
                        && entry.Name.EndsWith(MarkdownExtension)
                        && !files.TryAdd(PathOf(folder.Path, entry.Name, string.Empty, allowance), entry.Id))
                    {
                        throw KanbanAsCodeReadException.NotUnderstood();
                    }
                }
            }

            return files;
        }

        // A commit is a text, and its first line names the folder everything is in.
        private static ObjectId RootOf(ObjectId commit, PackedObjects objects)
        {
            ReadOnlySpan<byte> text = objects.Commit(commit);
            var start = "tree "u8;
            var lengthOfTheId = objects.Format.IdLength * 2;
            return text.StartsWith(start) && text.Length >= start.Length + lengthOfTheId
                ? objects.Format.IdIn(text.Slice(start.Length, lengthOfTheId))
                : throw KanbanAsCodeReadException.NotUnderstood();
        }

        // An entry is its kind, a space, its name, a zero byte and its ID.
        private static Entry NextEntry(ref ReadOnlySpan<byte> entries, ObjectFormat format)
        {
            var space = entries.IndexOf((byte)' ');
            var end = entries.IndexOf((byte)0);
            if (space < 0 || end <= space + 1 || entries.Length - end <= format.IdLength)
            {
                throw KanbanAsCodeReadException.NotUnderstood();
            }

            var name = entries[(space + 1)..end];
            if (name.Contains((byte)'/'))
            {
                throw KanbanAsCodeReadException.NotUnderstood();
            }

            var entry = new Entry(KindIn(entries[..space]), name, new ObjectId(entries.Slice(end + 1, format.IdLength)));
            entries = entries[(end + 1 + format.IdLength)..];
            return entry;
        }

        // The kind is an octal number, and its last twelve bits only say who may use the file.
        private static EntryKind KindIn(ReadOnlySpan<byte> digits)
        {
            const int OnlyTheKind = 0xf000;
            var number = 0;
            foreach (var digit in digits)
            {
                number = digit is >= (byte)'0' and <= (byte)'7' ? (number * 8) + (digit - '0') : throw KanbanAsCodeReadException.NotUnderstood();
            }

            var kind = (EntryKind)(number & OnlyTheKind);
            return Enum.IsDefined(kind) ? kind : throw KanbanAsCodeReadException.NotUnderstood();
        }

        private static string PathOf(string folder, ReadOnlySpan<byte> name, string end, ReadAllowance allowance)
        {
            const int LongestWayToWriteAByte = 4;
            var isPlain = Utf8.IsValid(name) && !name.Contains((byte)'\\');
            allowance.TakeAPath(folder.Length + (isPlain ? Encoding.UTF8.GetCharCount(name) : name.Length * LongestWayToWriteAByte) + end.Length);
            return string.Concat(folder, isPlain ? Encoding.UTF8.GetString(name) : AsGitWritesIt(name), end);
        }

        // For git a name is only bytes. Bytes that are no text become a backslash and an octal number, and a backslash becomes two,
        // so two names that differ never look the same.
        private static string AsGitWritesIt(ReadOnlySpan<byte> name)
        {
            var text = new StringBuilder();
            while (!name.IsEmpty)
            {
                var isText = Rune.DecodeFromUtf8(name, out var sign, out var length) == OperationStatus.Done;
                if (!isText)
                {
                    foreach (var one in name[..length])
                    {
                        text.Append('\\').Append(Convert.ToString(one, toBase: 8));
                    }
                }
                else if (sign.Value == '\\')
                {
                    text.Append(@"\\");
                }
                else
                {
                    text.Append(sign);
                }

                name = name[length..];
            }

            return text.ToString();
        }

        private readonly ref struct Entry(EntryKind kind, ReadOnlySpan<byte> name, ObjectId id)
        {
            public readonly EntryKind Kind = kind;

            public readonly ReadOnlySpan<byte> Name = name;

            public readonly ObjectId Id = id;
        }
    }
}
