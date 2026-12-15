namespace Lighthouse.Backend.API.DTO
{
    /// <summary>One kind of reason an item or Delivery has no date, with how many subjects it names and the unit names the reader may read.</summary>
    public record OutlookReasonDto(string Kind, int Count, IReadOnlyList<string> Names);
}
