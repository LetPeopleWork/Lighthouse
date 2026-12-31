using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>
    /// One item kept as a markdown file. A card exists only when its header follows the rules, so whoever holds one can trust its
    /// ID, its state and its history.
    /// </summary>
    public sealed class Card
    {
        private const string TypeOfACardWithoutOne = "Card";

        private Card(CardFile file, string id, string title, HeaderValue.Fields header, IReadOnlyList<CardMove> moves)
        {
            File = file;
            Id = id;
            Title = title;
            Moves = moves;
            History = HistoryOf(moves);
            Type = header.TextOf("type") ?? TypeOfACardWithoutOne;
            Labels = header.TextsOf("labels");
            Parent = header.TextOf("parent");
            Dependencies = header.TextsOf("dependencies");
            Order = header.TextOf("order");
            Url = WebAddressIn(header);
        }

        public CardFile File { get; }

        public string Id { get; }

        public string Title { get; }

        public string Type { get; }

        public IReadOnlyList<string> Labels { get; }

        public string? Parent { get; }

        public IReadOnlyList<string> Dependencies { get; }

        public string? Order { get; }

        /// <summary>A link to the item somewhere else. Anything but a web address is left out, because the link is shown to be clicked.</summary>
        public string? Url { get; }

        /// <summary>The whole history, in time order. There is always at least one move, and the last one led to <see cref="State"/>.</summary>
        public IReadOnlyList<CardMove> Moves { get; }

        public CardState State => Moves[^1].State;

        public DateTime Created => Moves[0].At;

        /// <summary>The history in the words every tracker uses. The first move comes from no state.</summary>
        public IReadOnlyList<WorkItemStateTransition> History { get; }

        public static CardVerdict From(CardFile file, WorkflowFile workflow) => file.Header switch
        {
            CardHeader.Readable readable => From(file, readable.Fields, workflow),
            CardHeader.Unreadable unreadable => Refused(file, null, unreadable.Reason),
            _ => Refused(file, null, "no header"),
        };

        private static CardVerdict From(CardFile file, HeaderValue.Fields header, WorkflowFile workflow)
        {
            var id = header.TextOf("id");
            var title = header.ValueOf("title")?.AsTyped;
            var status = header.TextOf("status");
            var history = CardHistory.From(header.ValueOf("transitions"), workflow);

            List<string> problems = [];
            if (id is null)
            {
                problems.Add("no id");
            }
            else if (!workflow.Owns(id))
            {
                problems.Add($"the id {Quoted.Text(id)} does not start with {workflow.Key}-");
            }

            if (title is null)
            {
                problems.Add("no title");
            }

            if (status is null)
            {
                problems.Add("no status");
            }
            else if (workflow.StateWithId(status) is null)
            {
                problems.Add($"unknown state {Quoted.Text(status)}");
            }

            problems.AddRange(history.Problems);
            if (status is not null && history.LastState is { } last && last != status)
            {
                problems.Add("status differs from its last move");
            }

            if (problems.Count == 0)
            {
                return new CardVerdict.Accepted(new Card(file, id!, title!, header, history.Moves));
            }

            var usableId = id is not null && workflow.Owns(id) ? id : null;
            return Refused(file, usableId, string.Join(", ", problems));
        }

        private static List<WorkItemStateTransition> HistoryOf(IReadOnlyList<CardMove> moves)
            => [.. moves.Select((move, index) => new WorkItemStateTransition
            {
                FromState = index == 0 ? string.Empty : moves[index - 1].State.Name,
                ToState = move.State.Name,
                TransitionedAt = move.At,
            })];

        private static CardVerdict.Refused Refused(CardFile file, string? id, string reason) => new(new UnreadableCard(file, id, reason));

        private static string? WebAddressIn(HeaderValue.Fields header)
            => header.TextOf("url") is { } url
                && Uri.TryCreate(url, UriKind.Absolute, out var address)
                && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps)
                    ? url
                    : null;
    }
}
