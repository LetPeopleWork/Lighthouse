namespace Lighthouse.Backend.Modules.Access.Contracts
{
    /// <summary>The codes a caller recognises a refused unit by. They are part of the public API, so a code never changes.</summary>
    public static class UnitRefusalCodes
    {
        public const string NotAllowed = "not-allowed";

        public const string NotFound = "not-found";
    }
}
