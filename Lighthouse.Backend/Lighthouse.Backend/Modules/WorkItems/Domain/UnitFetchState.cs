using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Domain
{
    /// <summary>
    /// What the last completed refresh of a unit asked its tracker for, kept by Work Items under the unit's level and
    /// number. The next refresh compares against it to tell whether the query changed.
    /// </summary>
    public sealed class UnitFetchState
    {
        private UnitFetchState()
        {
        }

        public int LevelId { get; private set; }

        public int UnitNumber { get; private set; }

        public string Fingerprint { get; private set; } = string.Empty;

        public static UnitFetchState For(UnitId unit, string fingerprint)
            => new() { LevelId = unit.Level.Id, UnitNumber = unit.Number, Fingerprint = fingerprint };

        public void Record(string fingerprint) => Fingerprint = fingerprint;
    }
}
