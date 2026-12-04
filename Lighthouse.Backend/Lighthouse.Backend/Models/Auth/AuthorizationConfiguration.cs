namespace Lighthouse.Backend.Models.Auth
{
    public record AuthorizationConfiguration
    {
        public bool Enabled { get; init; }

        public IReadOnlyList<string> EmergencySystemAdminSubjects { get; init; } = [];

        public bool HasEmergencyAdmins => EmergencySystemAdminSubjects.Count > 0;

        public string? GroupClaimName { get; init; }
    }
}