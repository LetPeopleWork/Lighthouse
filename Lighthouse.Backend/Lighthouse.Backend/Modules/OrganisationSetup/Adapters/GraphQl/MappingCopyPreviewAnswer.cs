using HotChocolate;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>What copying a source connection's mapping onto the target would change.</summary>
    /// <param name="TargetVersion">A copy names it, and is refused when the target's mapping changed since.</param>
    /// <param name="SourceVersion">A copy names it, and is refused when the source's mapping changed since.</param>
    /// <param name="Levels">The target's lists once copied.</param>
    /// <param name="Removed">The types the copy takes off a level.</param>
    /// <param name="StopReading">Every unit that loses a type; a copy names all of them.</param>
    /// <param name="LeftWithNone">The units of stopReading that are left with no type.</param>
    [GraphQLName("MappingCopyPreview")]
    public sealed record MappingCopyPreviewAnswer(
        int TargetConnectionId,
        int SourceConnectionId,
        string TargetVersion,
        string SourceVersion,
        IReadOnlyList<CopiedLevel> Levels,
        IReadOnlyList<RemovedItemType> Removed,
        IReadOnlyList<UnitStoppingReadingAnswer> StopReading,
        IReadOnlyList<MappingReaderAnswer> LeftWithNone,
        bool AlreadyTheSame)
    {
        internal static MappingCopyPreviewAnswer Of(MappingCopyPreview preview) => new(
            preview.TargetConnectionId,
            preview.SourceConnectionId,
            preview.TargetVersion,
            preview.SourceVersion,
            [.. preview.Levels.Select(level => new CopiedLevel(level.Level.ToNumber(), level.UnitCount, level.Types))],
            [.. preview.Removed.Select(removed => new RemovedItemType(removed.Level.ToNumber(), removed.Type))],
            [.. preview.StopReading.Select(UnitStoppingReadingAnswer.Of)],
            [.. preview.LeftWithNone.Select(MappingReaderAnswer.Of)],
            preview.AlreadyTheSame);
    }
}
