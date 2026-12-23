namespace Lighthouse.Backend.Models.Auth
{
    public class ApiKeyInfo
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        /// <summary>How the key starts, so its owner can recognise it; null for a key without an ID.</summary>
        public string? KeyStart { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? LastUsedAt { get; set; }

        public IReadOnlyList<ApiKeyScopeInfo> Scopes { get; set; } = Array.Empty<ApiKeyScopeInfo>();
    }
}
