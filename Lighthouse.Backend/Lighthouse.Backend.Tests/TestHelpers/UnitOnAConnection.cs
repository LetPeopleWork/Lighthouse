using Lighthouse.Backend.Models;

#pragma warning disable IDE0130 // Every test namespace sees the helper without a using line, so it sits in the root namespace of the test project.
namespace Lighthouse.Backend.Tests
#pragma warning restore IDE0130
{
    /// <summary>
    /// The one place a test puts a Team or a Portfolio on its tracker connection, so the day a unit stops holding the
    /// connection itself only this helper changes.
    /// </summary>
    public static class UnitOnAConnection
    {
        extension(WorkTrackingSystemOptionsOwner unit)
        {
            public WorkTrackingSystemConnection StoredOn
            {
                get => unit.WorkTrackingSystemConnection;
                set => unit.WorkTrackingSystemConnection = value;
            }
        }
    }
}
