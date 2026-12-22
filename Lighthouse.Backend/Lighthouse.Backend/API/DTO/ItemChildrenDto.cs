namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// What lies directly below an item, as far as the reader may open it. The number left out travels with the list, so
    /// a shortened list is never taken for the whole.
    /// </summary>
    public record ItemChildrenDto(IReadOnlyList<WorkItemDto> Items, int HiddenCount);
}
