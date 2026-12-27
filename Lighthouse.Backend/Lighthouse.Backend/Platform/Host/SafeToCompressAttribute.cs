namespace Lighthouse.Backend.Platform.Host
{
    /// <summary>
    /// Put by hand on the resolver of a GraphQL field whose answer holds no secret and no log text. Whoever puts it there
    /// vouches for the plain properties of what the field answers too. A GraphQL answer is compressed only when every
    /// field asked for is vouched for, so a field without the mark keeps the whole answer uncompressed.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, Inherited = false)]
    public sealed class SafeToCompressAttribute : Attribute
    {
    }
}
