namespace Lighthouse.Backend.API.Swagger
{
    /// <summary>
    /// Marks an action of an old Team or Portfolio route that a route of <c>/levels/{level}/units</c> replaces. The route
    /// keeps answering as before; the API description lists it as deprecated so a client learns to move.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class ReplacedByUnitRouteAttribute : Attribute;
}
