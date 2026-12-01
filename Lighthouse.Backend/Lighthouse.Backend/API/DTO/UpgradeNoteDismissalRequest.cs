using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Lighthouse.Backend.API.DTO
{
    public sealed record UpgradeNoteDismissalRequest([property: JsonRequired] int ConnectionId, [Required] string Type);
}
