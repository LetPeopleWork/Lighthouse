namespace Lighthouse.Backend.Models
{
    public class FeatureBlockedTransition : IEntity
    {
        public int Id { get; set; }
        public int FeatureId { get; set; }
        public int PortfolioId { get; set; }

        /// <summary>The level of the upper unit the spell belongs to; units of every level share one table keyed by level and number.</summary>
        public int PortfolioLevelId { get; set; }
        public DateTime EnteredAt { get; set; }
        public DateTime? LeftAt { get; set; }
    }
}
