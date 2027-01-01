namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>One line of git.</summary>
    internal abstract record PacketLine
    {
        private PacketLine()
        {
        }

        /// <summary>What the line says. It is only there until the next line is read.</summary>
        public sealed record Content(ReadOnlyMemory<byte> Bytes) : PacketLine;

        /// <summary>A part of the answer ends here.</summary>
        public sealed record End : PacketLine;

        /// <summary>The server does not answer this question. Its own words are left out, because they may hold a secret.</summary>
        public sealed record Refusal : PacketLine;
    }
}
