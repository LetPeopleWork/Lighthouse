using System.Buffers;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>A made-up pack. Its objects stand in the order in which they are sent, and arrive in pieces of one size.</summary>
    internal sealed record MadePack(ObjectFormat Format, IReadOnlyList<MadeObject> Objects, int PieceSize)
    {
        private const int MostObjects = 30;

        private const int LongestChain = 12;

        private static readonly int[] PieceSizes = [1, 7, 1_000, 65_536];

        public static MadePack By(Random random)
        {
            List<MadeObject> made = [];
            List<int> chains = [];
            for (var left = random.Next(MostObjects + 1); left > 0; left--)
            {
                var another = made.Count - 1 - Math.Min(random.Next(4), Math.Max(0, made.Count - 1));
                var builds = made.Count > 0 && random.Next(3) > 0 && chains[another] < LongestChain;
                chains.Add(builds ? chains[another] + 1 : 0);
                made.Add(builds
                    ? new MadeObject(made[another].Kind, AChangeOf(made[another].Content, random), another, ByPosition: random.Next(2) == 0)
                    : new MadeObject(random.Next(PackWriter.Commit, PackWriter.File + 1), SomeBytes(random)));
            }

            var format = random.Next(2) == 0 ? ObjectFormat.Sha1 : ObjectFormat.Sha256;
            return new MadePack(format, random.Next(2) == 0 ? made : Shuffled(made, random), PieceSizes[random.Next(PieceSizes.Length)]);
        }

        public byte[] Packed()
        {
            var writer = new PackWriter(Format);
            List<long> positions = [];
            foreach (var (number, made) in Objects.Index())
            {
                positions.Add(writer.Position);
                if (made.BuildsOn is not { } other)
                {
                    writer.Add(made.Kind, made.Content);
                    continue;
                }

                var changes = PackWriter.Changes(Objects[other].Content, made.Content);
                _ = made.ByPosition && other < number
                    ? writer.AddChangesAt(writer.Position - positions[other], changes)
                    : writer.AddChangesTo(Objects[other].IdIn(Format), changes);
            }

            return writer.Pack();
        }

        public ReadOnlySequence<byte> Arriving(byte[] answer) => PackWriter.InPieces(answer, PieceSize);

        /// <summary>The same pack with one object less, and then the same with shorter contents.</summary>
        public IEnumerable<MadePack> Smaller()
            => Objects.Select((_, number) => this with { Objects = Without(number) })
                .Concat(Objects.Select((made, number) => (made, number)).Where(entry => entry.made.Content.Length > 0)
                    .Select(entry => this with { Objects = [.. Objects.Take(entry.number), entry.made with { Content = entry.made.Content[..(entry.made.Content.Length / 2)] }, .. Objects.Skip(entry.number + 1)] }));

        public override string ToString()
            => $"{Format.Name}, in pieces of {PieceSize}{string.Concat(Objects.Select((made, number) => $"{Environment.NewLine}{number}: {made}"))}";

        private List<MadeObject> Without(int gone) => [.. Objects.Where((_, number) => number != gone).Select(made => made.BuildsOn switch
        {
            { } other when other == gone => made with { BuildsOn = null },
            { } other when other > gone => made with { BuildsOn = other - 1 },
            _ => made,
        })];

        private static List<MadeObject> Shuffled(List<MadeObject> made, Random random)
        {
            var order = Enumerable.Range(0, made.Count).ToArray();
            random.Shuffle(order);
            return [.. order.Select(number => made[number] with { BuildsOn = made[number].BuildsOn is { } other ? Array.IndexOf(order, other) : null })];
        }

        private static byte[] SomeBytes(Random random)
        {
            var bytes = new byte[random.Next(12) switch { 0 => 0, 1 => random.Next(70_001), < 6 => random.Next(20), _ => random.Next(2_000) }];
            random.NextBytes(bytes);
            return bytes;
        }

        // One in eight stays as it is, so a pack holds the same object twice.
        private static byte[] AChangeOf(byte[] content, Random random)
        {
            if (random.Next(8) == 0)
            {
                return content;
            }

            var at = random.Next(content.Length + 1);
            return [.. content[..at], .. SomeBytes(random).Take(300), .. content[Math.Min(content.Length, at + random.Next(300))..]];
        }
    }
}
