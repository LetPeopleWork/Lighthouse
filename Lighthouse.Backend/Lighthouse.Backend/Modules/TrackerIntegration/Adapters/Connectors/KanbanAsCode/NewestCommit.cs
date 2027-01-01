using System.Text;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// The newest commit of a branch, as a server named it to one connection just now. Only the answer of the server makes one,
    /// so whoever holds it has access to the repository.
    /// </summary>
    internal sealed class NewestCommit
    {
        /// <summary>What git calls an answer in which every line says whether it holds data or a message.</summary>
        public const string DataAndMessagesApart = "side-band-64k";

        /// <summary>What git calls leaving something out of an answer.</summary>
        public const string WithoutFiles = "filter";

        /// <summary>What git calls answering more than once to what the client already has.</summary>
        public const string SeveralAnswers = "multi_ack";

        private const string TheService = "# service=git-upload-pack";

        private const string DefaultBranch = "HEAD";

        private const string BranchPrefix = "refs/heads/";

        private const string FormatOfTheIds = "object-format=";

        private readonly HashSet<string> offers;

        private NewestCommit(CardRepositoryAddress address, ObjectId id, ObjectFormat format, HashSet<string> offers)
        {
            Address = address;
            Id = id;
            Format = format;
            this.offers = offers;
        }

        /// <summary>Where the repository is, with the token the server has just accepted.</summary>
        public CardRepositoryAddress Address { get; }

        public ObjectId Id { get; }

        public ObjectFormat Format { get; }

        /// <summary>Whether the server can send the folders without the files.</summary>
        public bool CanComeWithoutFiles => offers.Contains(WithoutFiles);

        /// <summary>Whether the server can send the commit without the ones before it.</summary>
        public bool CanComeWithoutHistory => offers.Contains("shallow");

        /// <summary>Whether the server can answer more than once.</summary>
        public bool CanAnswerMoreThanOnce => offers.Contains(SeveralAnswers);

        /// <param name="conversation">The conversation with the server of one connection.</param>
        /// <param name="branch">The branch, empty for the default one.</param>
        /// <param name="stop">Ends the question, also while the server is silent.</param>
        public static Task<NewestCommit> AskAsync(GitConversation conversation, string branch, CancellationToken stop)
            => conversation.AskWhatIsThereAsync(answer => ReadAsync(answer, conversation.Address, branch, stop), stop);

        // Each line is an ID and the name of a branch or tag. The first also holds, after a zero byte, what the server can do.
        private static async Task<NewestCommit> ReadAsync(PacketLines answer, CardRepositoryAddress address, string branch, CancellationToken stop)
        {
            if (await answer.NextAsync(stop) is not PacketLine.Content service
                || !service.Bytes.Span.SequenceEqual(Encoding.ASCII.GetBytes(TheService))
                || await answer.NextAsync(stop) is not PacketLine.End)
            {
                throw KanbanAsCodeReadException.NotUnderstood();
            }

            var wanted = Encoding.UTF8.GetBytes(branch.Length == 0 ? $" {DefaultBranch}" : $" {BranchPrefix}{branch}");
            HashSet<string>? offers = null;
            ObjectId? id = null;
            var format = ObjectFormat.Sha1;
            while (await NextAsync(answer, stop) is { } line)
            {
                var name = line;
                if (offers is null)
                {
                    offers = OffersIn(line.Span);
                    format = FormatAmong(offers);
                    name = line[..EndOfTheName(line.Span)];
                }

                if (name.Span.EndsWith(wanted))
                {
                    id = format.IdIn(name.Span[..^wanted.Length]);
                }
            }

            if (id is not { } newest)
            {
                throw branch.Length == 0 ? KanbanAsCodeReadException.NoCommit() : KanbanAsCodeReadException.NoSuchBranch(branch);
            }

            // Without it a server sends its messages in the middle of the objects, or none at all.
            return offers!.Contains(DataAndMessagesApart)
                ? new NewestCommit(address, newest, format, offers)
                : throw KanbanAsCodeReadException.NotUnderstood();
        }

        private static async Task<ReadOnlyMemory<byte>?> NextAsync(PacketLines answer, CancellationToken stop) => await answer.NextAsync(stop) switch
        {
            PacketLine.Content line => line.Bytes,
            PacketLine.End => (ReadOnlyMemory<byte>?)null,
            _ => throw KanbanAsCodeReadException.NotUnderstood(),
        };

        private static int EndOfTheName(ReadOnlySpan<byte> line) => line.IndexOf((byte)0) is >= 0 and var end ? end : line.Length;

        private static HashSet<string> OffersIn(ReadOnlySpan<byte> line)
            => new(Encoding.ASCII.GetString(line[EndOfTheName(line)..]).Trim('\0').Split(' '), StringComparer.Ordinal);

        private static ObjectFormat FormatAmong(HashSet<string> offers)
            => offers.FirstOrDefault(offer => offer.StartsWith(FormatOfTheIds, StringComparison.Ordinal)) is { } format
                ? ObjectFormat.Named(format[FormatOfTheIds.Length..])
                : ObjectFormat.Sha1;
    }
}
