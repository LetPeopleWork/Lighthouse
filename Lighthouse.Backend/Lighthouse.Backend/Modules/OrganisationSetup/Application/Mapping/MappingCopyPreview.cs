using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <param name="TargetVersion">The version of the target mapping a copy sends back.</param>
    /// <param name="SourceVersion">The version of the source mapping a copy sends back.</param>
    /// <param name="Levels">The target's lists once copied, per level in ordinal order.</param>
    /// <param name="Removed">The types the copy takes off a level.</param>
    /// <param name="StopReading">Every unit that loses a type.</param>
    /// <param name="LeftWithNone">The units of StopReading left with no type on a connector that uses types.</param>
    /// <param name="AlreadyTheSame">True when the copy would change nothing.</param>
    public sealed record MappingCopyPreview(
        int TargetConnectionId,
        int SourceConnectionId,
        string TargetVersion,
        string SourceVersion,
        IReadOnlyList<MappedLevel> Levels,
        IReadOnlyList<MappingCopyPreview.RemovedTypeView> Removed,
        IReadOnlyList<UnitStoppingReading> StopReading,
        IReadOnlyList<UnitReading> LeftWithNone,
        bool AlreadyTheSame)
    {
        public sealed record RemovedTypeView(LevelId Level, string Type);
    }
}
