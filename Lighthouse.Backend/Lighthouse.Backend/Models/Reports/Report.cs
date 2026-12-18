namespace Lighthouse.Backend.Models.Reports
{
    public class Report : IConcurrencyTokenEntity
    {
        public const int LongestTemplateKey = 64;

        public const int LongestName = 200;

        public const int CurrentPayloadSchemaVersion = 1;

        public int Id { get; set; }

        public int OwnerLevelId { get; set; }

        public int OwnerUnitId { get; set; }

        public int? TeamId { get; set; }

        public int? PortfolioId { get; set; }

        public string TemplateKey { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public string ShownMetricKeysJson { get; set; } = "[]";

        public string TemplatePayloadJson { get; set; } = "{}";

        public int PayloadSchemaVersion { get; set; }

        public Guid ConcurrencyToken { get; set; }

        /// <summary>
        /// A new report of one unit. The old Team or Portfolio column is filled too, so the release before, which reads
        /// only those, still finds the report after a rollback.
        /// </summary>
        public static Report For(ReportOwner owner, string templateKey, string name, DateTime createdAt)
        {
            return new Report
            {
                OwnerLevelId = owner.Unit.Level.Id,
                OwnerUnitId = owner.Unit.Number,
                TeamId = owner.Unit.IsUpper ? null : owner.Unit.Number,
                PortfolioId = owner.Unit.IsUpper ? owner.Unit.Number : null,
                TemplateKey = templateKey,
                Name = name,
                CreatedAt = createdAt,
                PayloadSchemaVersion = CurrentPayloadSchemaVersion,
                ConcurrencyToken = Guid.NewGuid(),
            };
        }

        public ReportOwner OwnedBy() => new(new UnitId(new LevelId(OwnerLevelId), OwnerUnitId));
    }
}
