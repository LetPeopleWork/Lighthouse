namespace Lighthouse.Backend.Modules.Access.Domain
{
    /// <summary>How the limits of an API key compare with the rights of the caller who wants to handle it.</summary>
    public enum ApiKeyRightsVerdict
    {
        WithinRights,
        Broader,
        InvalidLimit,
    }
}
