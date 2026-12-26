namespace Lighthouse.Backend.API.Swagger
{
    /// <summary>
    /// Marks a REST action that the GraphQL schema replaces. It keeps answering as before; the API description lists it
    /// as deprecated so a client learns to move.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class ReplacedByGraphQlAttribute : Attribute;
}
