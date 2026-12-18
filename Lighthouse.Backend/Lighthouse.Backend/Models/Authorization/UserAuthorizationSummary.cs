namespace Lighthouse.Backend.Models.Authorization
{
    public record UserAuthorizationSummary
    {
        public bool IsRbacEnabled { get; init; }

        public bool IsSystemAdmin { get; init; }

        public bool CanCreateTeam { get; init; }

        public bool CanCreatePortfolio { get; init; }

        public IReadOnlyList<string> SystemAdminDisplayNames { get; init; } = [];

        private readonly IReadOnlyList<AdminUnit> adminUnits = [];
        private readonly IReadOnlyList<int> adminLeafUnitNumbers = [];
        private readonly IReadOnlyList<int> adminUpperUnitNumbers = [];

        /// <summary>
        /// The units the current user administers (write rights), each by its level and number. Empty when RBAC is
        /// disabled or the user is a System Admin, whose access <see cref="IsSystemAdmin"/> already covers.
        /// </summary>
        public IReadOnlyList<AdminUnit> AdminUnits
        {
            get => adminUnits;
            init
            {
                adminUnits = value;
                adminLeafUnitNumbers = [.. value.Where(unit => !unit.IsUpper).Select(unit => unit.Number)];
                adminUpperUnitNumbers = [.. value.Where(unit => unit.IsUpper).Select(unit => unit.Number)];
            }
        }

#pragma warning disable S1133 // Clients older than the admin units still read these lists; they go once those clients are gone.
        [Obsolete("Read AdminUnits: a Team number alone cannot say on which level a unit sits.")]
        public IReadOnlyList<int> AdminTeamIds => adminLeafUnitNumbers;

        [Obsolete("Read AdminUnits: a Portfolio number alone cannot say on which level a unit sits.")]
        public IReadOnlyList<int> AdminPortfolioIds => adminUpperUnitNumbers;
#pragma warning restore S1133
    }
}
