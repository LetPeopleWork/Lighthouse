namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>One value in the header of a file. Every single value is text: no dates, no numbers, no yes or no.</summary>
    public abstract record HeaderValue
    {
        private HeaderValue()
        {
        }

        /// <summary>The value on one line, close to how its author typed it.</summary>
        public abstract string AsTyped { get; }

        public sealed record Text(string Value) : HeaderValue
        {
            public override string AsTyped => Value;
        }

        public sealed record Items(IReadOnlyList<HeaderValue> Values) : HeaderValue
        {
            public override string AsTyped => $"[{string.Join(", ", Values.Select(value => value.AsTyped))}]";
        }

        public sealed record Fields(IReadOnlyDictionary<string, HeaderValue> Values) : HeaderValue
        {
            public override string AsTyped => $"{{{string.Join(", ", Values.Select(entry => $"{entry.Key}: {entry.Value.AsTyped}"))}}}";

            /// <summary>The value of a field, or nothing when the field is missing or empty.</summary>
            public HeaderValue? ValueOf(string name) => Values.GetValueOrDefault(name) switch
            {
                Text { Value.Length: 0 } or Items { Values.Count: 0 } or Fields { Values.Count: 0 } => null,
                var value => value,
            };

            public string? TextOf(string name) => (ValueOf(name) as Text)?.Value;

            /// <summary>The texts of a field that takes a list. A single text counts as a list of one.</summary>
            public IReadOnlyList<string> TextsOf(string name) => ValueOf(name) switch
            {
                Text text => [text.Value],
                Items items => [.. items.Values.OfType<Text>().Select(text => text.Value).Where(text => text.Length > 0)],
                _ => [],
            };
        }
    }
}
