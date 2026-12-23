namespace Lighthouse.Backend.Models.Auth
{
    public record AuthorizationConfiguration
    {
        public bool Enabled { get; init; }

        public IReadOnlyList<string> EmergencySystemAdminSubjects { get; init; } = [];

        public bool HasEmergencyAdmins => EmergencySystemAdminSubjects.Count > 0;

        public bool IsEmergencyAdmin(string subject) => EmergencySystemAdminSubjects.Contains(subject, StringComparer.Ordinal);

        public string? GroupClaimName { get; init; }
    }
}