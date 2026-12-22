using System.ComponentModel.DataAnnotations;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>The whole wanted list, the version it was read at, and whether to update Teams and Portfolios now.</summary>
    public sealed class ConnectionAdditionalFieldsSaveDto
    {
        // Nullable so that a member left out is refused instead of being read as an empty list, version or "no".
        [Required]
        public List<AdditionalFieldDefinitionDto>? Fields { get; set; }

        [Required]
        public Guid? ConcurrencyToken { get; set; }

        [Required]
        public bool? StartUpdates { get; set; }
    }
}
