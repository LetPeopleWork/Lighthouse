namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// A made-up pack with one thing wrong: it is cut, one of its bytes is another one, or there are more bytes than there should
    /// be. Most often the checksum at the end fits again, as a server that means harm would make it.
    /// </summary>
    internal sealed record DamagedPack(MadePack Pack, string Damage, double Where, byte Difference, bool IsSealedAgain)
    {
        private const string Cut = "cut";

        private const string Changed = "changed";

        private const string Padded = "padded";

        private static readonly string[] Damages = [Cut, Changed, Changed, Padded];

        public static DamagedPack By(Random random)
            => new(MadePack.By(random), Damages[random.Next(Damages.Length)], random.NextDouble(), (byte)random.Next(1, 256), random.Next(5) > 0);

        public byte[] Packed()
        {
            var packed = Pack.Packed();
            var body = packed[..^Pack.Format.IdLength];
            var at = (int)(Where * body.Length);
            byte[] damaged = Damage switch
            {
                Cut => body[..at],
                Padded => [.. body[..at], Difference, .. body[at..]],
                _ => [.. body[..at], (byte)(body[at] ^ Difference), .. body[(at + 1)..]],
            };
            return IsSealedAgain ? PackWriter.Sealed(Pack.Format, damaged) : [.. damaged, .. packed[body.Length..]];
        }

        public IEnumerable<DamagedPack> Smaller() => Pack.Smaller().Select(smaller => this with { Pack = smaller });
    }
}
