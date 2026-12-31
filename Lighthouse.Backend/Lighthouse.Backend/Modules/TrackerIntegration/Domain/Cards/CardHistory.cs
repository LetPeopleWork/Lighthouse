namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>The moves of a card as its header lists them, with everything that is wrong with them.</summary>
    internal sealed record CardHistory(IReadOnlyList<CardMove> Moves, IReadOnlyList<string> Problems, string? LastState)
    {
        public static CardHistory From(HeaderValue? transitions, WorkflowFile workflow) => transitions switch
        {
            null => Refused("no transitions"),
            HeaderValue.Items items when items.Values.All(move => move is HeaderValue.Fields)
                => From([.. items.Values.Cast<HeaderValue.Fields>()], workflow),
            _ => Refused("transitions is not a list of moves"),
        };

        private static CardHistory Refused(string reason) => new([], [reason], null);

        private static CardHistory From(IReadOnlyList<HeaderValue.Fields> entries, WorkflowFile workflow)
        {
            List<CardMove> moves = [];
            List<string> problems = [];
            DateTime? latest = null;
            foreach (var entry in entries)
            {
                var to = entry.TextOf("to") ?? string.Empty;
                var state = workflow.StateWithId(to);
                if (state is null)
                {
                    problems.Add($"a move to the unknown state {Quoted.Text(to)}");
                }

                var written = entry.TextOf("at") ?? string.Empty;
                var at = MoveTime.InUtc(written);
                if (at is null)
                {
                    problems.Add($"{Quoted.Text(written)} is not a time with a time zone");
                }
                else if (at < latest)
                {
                    problems.Add($"the move at {Quoted.Text(written)} is out of order");
                }

                latest = at ?? latest;
                if (state is not null && at is not null)
                {
                    moves.Add(new CardMove(state, at.Value));
                }
            }

            return new CardHistory(moves, problems, entries[^1].TextOf("to") ?? string.Empty);
        }
    }
}
