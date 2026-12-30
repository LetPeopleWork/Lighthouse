namespace Lighthouse.Backend.Platform.Host
{
    /// <summary>
    /// Put on the resolver of a GraphQL field that waits for a tracker. How long a tracker may take is set on the
    /// connection, so a request that asks for such a field is not ended by <see cref="RequestTimeLimit"/>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    public sealed class AsksTheTrackerAttribute : Attribute
    {
    }
}
