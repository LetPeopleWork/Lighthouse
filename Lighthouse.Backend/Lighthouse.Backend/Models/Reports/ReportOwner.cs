namespace Lighthouse.Backend.Models.Reports
{
    /// <summary>The unit a report belongs to, on any level.</summary>
    public sealed record ReportOwner(UnitId Unit)
    {
        public int Id => Unit.Number;

        /// <summary>The number of the level the owner sits on, as the wire names it.</summary>
        public int Level => Unit.Level.ToNumber();

        public LevelRole Role => Unit.Role;

        public override string ToString() => $"unit {Id} on level {Level}";
    }
}
