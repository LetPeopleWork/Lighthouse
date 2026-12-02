using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.API.DTO
{
    public sealed record MappingCopyPreviewDto(
        int TargetConnectionId,
        int SourceConnectionId,
        string TargetVersion,
        string SourceVersion,
        IReadOnlyList<MappedLevel> Levels,
        IReadOnlyList<MappingCopyPreviewDto.RemovedDto> Removed,
        IReadOnlyList<MappingCopyPreviewDto.StoppingDto> StopReading,
        IReadOnlyList<UnitReadingDto> LeftWithNone,
        bool AlreadyTheSame)
    {
        public sealed record RemovedDto(string Level, string Type);

        public sealed record StoppingDto(string Level, int Id, string Name, IReadOnlyList<string> Types);

        public static MappingCopyPreviewDto From(MappingCopyPreview preview)
            => new(
                preview.TargetConnectionId,
                preview.SourceConnectionId,
                preview.TargetVersion,
                preview.SourceVersion,
                preview.Levels,
                [.. preview.Removed.Select(removed => new RemovedDto(removed.Level, removed.Type))],
                [.. preview.StopReading.Select(stopping => new StoppingDto(stopping.Unit.Level, stopping.Unit.Number, stopping.Name, stopping.Types))],
                [.. preview.LeftWithNone.Select(UnitReadingDto.From)],
                preview.AlreadyTheSame);
    }
}
