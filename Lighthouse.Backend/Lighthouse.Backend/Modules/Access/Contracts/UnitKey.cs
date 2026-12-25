using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Access.Contracts
{
    /// <summary>The unit a change names: its level and its number on that level.</summary>
    public sealed record UnitKey(int Level, int Number)
    {
        public UnitId ToUnitId() => new(LevelId.FromNumber(Level), Number);
    }
}
