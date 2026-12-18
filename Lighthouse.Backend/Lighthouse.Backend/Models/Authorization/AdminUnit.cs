namespace Lighthouse.Backend.Models.Authorization
{
    /// <summary>A unit someone administers, written as plain level and unit numbers so a client needs no nested level.</summary>
    public sealed record AdminUnit(int Level, int Number)
    {
        public bool IsUpper => LevelId.FromNumber(Level).IsUpper;

        public static AdminUnit From(UnitId unit) => new(unit.Level.ToNumber(), unit.Number);
    }
}
