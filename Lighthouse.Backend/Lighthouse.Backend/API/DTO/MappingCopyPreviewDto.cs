using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.API.DTO
{
    public sealed record MappingCopyPreviewDto(
        int TargetConnectionId,
        int SourceConnectionId,
        string TargetVersion,
        string SourceVersion,
        IReadOnlyList<MappedLevelDto> Levels,
        IReadOnlyList<MappingCopyPreviewDto.RemovedDto> Removed,
        IReadOnlyList<MappingCopyPreviewDto.StoppingDto> StopReading,
        IReadOnlyList<UnitReadingDto> LeftWithNone,
        bool AlreadyTheSame)
    {
        public sealed record RemovedDto(int Level, string Type);

        public sealed record StoppingDto(int Level, int Id, string Name, IReadOnlyList<string> Types);

        public static MappingCopyPreviewDto From(MappingCopyPreview preview)
            => new(
                preview.TargetConnectionId,
                preview.SourceConnectionId,
                preview.TargetVersion,
                preview.SourceVersion,
                [.. preview.Levels.Select(MappedLevelDto.From)],
                [.. preview.Removed.Select(removed => new RemovedDto(new LevelId(removed.Level).ToNumber(), removed.Type))],
                [.. preview.StopReading.Select(stopping => new StoppingDto(new LevelId(stopping.Unit.Level).ToNumber(), stopping.Unit.Number, stopping.Name, stopping.Types))],
                [.. preview.LeftWithNone.Select(UnitReadingDto.From)],
                preview.AlreadyTheSame);
    }
}
