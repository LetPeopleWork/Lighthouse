using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// A commit, folder or file with made-up bytes. It is packed whole, or as changes to another one of the same pack, named by
    /// its number.
    /// </summary>
    internal sealed record MadeObject(int Kind, byte[] Content, int? BuildsOn = null, bool ByPosition = false)
    {
        public byte[] IdIn(ObjectFormat format) => PackWriter.IdOf(format, Kind, Content);

        public override string ToString()
            => $"kind {Kind}, {Content.Length} bytes{(BuildsOn is { } other ? $", as changes to number {other}{(ByPosition ? " by position" : " by ID")}" : string.Empty)}";
    }
}
