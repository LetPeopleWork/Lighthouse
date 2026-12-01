using System.Text.Json.Serialization;

namespace Lighthouse.Backend.API.DTO
{
    public sealed record UpgradeNoteDismissalRequest([property: JsonRequired] int ConnectionId, string Type);
}
