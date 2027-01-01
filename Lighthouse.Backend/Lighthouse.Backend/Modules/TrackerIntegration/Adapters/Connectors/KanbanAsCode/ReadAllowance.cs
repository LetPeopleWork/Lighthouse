using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// Counts what one read takes, and ends it when that is too much. Whoever builds something takes its size here first,
    /// because a small answer can announce a huge one.
    /// </summary>
    /// <param name="mostBytes">What the whole read may take.</param>
    /// <param name="refusal">What to say when it takes more. Without one, the sentence about a repository is used.</param>
    internal sealed class ReadAllowance(long mostBytes, Func<KanbanAsCodeReadException>? refusal = null)
    {
        // A small object costs more memory than its own bytes: its ID, its place in a list and what .NET adds to each.
        private const int OneThing = 200;

        // The same for one value of a header: the value, its text and its place among the others.
        private const int OneValue = 100;

        private long taken;

        public void Take(long bytes)
        {
            if (bytes > mostBytes - taken)
            {
                throw refusal?.Invoke() ?? KanbanAsCodeReadException.TooLarge(mostBytes);
            }

            taken += bytes;
        }

        /// <summary>For an object, or for an entry in a folder each time it is walked over.</summary>
        public void TakeOneThing() => Take(OneThing);

        public void TakeAPath(int characters) => Take(SizeOfAPath(characters));

        /// <summary>For a header that is kept after the text of its file is gone.</summary>
        public void TakeAHeader(CardHeader header) => Take(SizeOf(header));

        /// <summary>What a whole read takes as long as it is kept.</summary>
        public static long SizeOf(CardRepositoryFiles files) => files.MarkdownFiles.Sum(file => SizeOfAPath(file.Path.Length) + SizeOf(file.Header));

        private static long SizeOfAPath(int characters) => OneThing + SizeOfAText(characters);

        private static long SizeOfAText(int characters) => (long)characters * sizeof(char);

        private static long SizeOf(CardHeader header) => header switch
        {
            CardHeader.Readable readable => SizeOf(readable.Fields),
            CardHeader.Unreadable unreadable => SizeOfAText(unreadable.Reason.Length),
            _ => 0,
        };

        private static long SizeOf(HeaderValue value) => OneValue + value switch
        {
            HeaderValue.Text text => SizeOfAText(text.Value.Length),
            HeaderValue.Items items => items.Values.Sum(SizeOf),
            HeaderValue.Fields fields => fields.Values.Sum(field => OneValue + SizeOfAText(field.Key.Length) + SizeOf(field.Value)),
            _ => 0,
        };
    }
}
