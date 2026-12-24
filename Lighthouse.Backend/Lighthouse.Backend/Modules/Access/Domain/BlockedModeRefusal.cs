namespace Lighthouse.Backend.Modules.Access.Domain
{
    /// <summary>What a caller is told while sign-in is on and no premium license covers it.</summary>
    public static class BlockedModeRefusal
    {
        public const int StatusCode = 403;

        public const string Text = "Access denied: Premium license required for authentication feature.";
    }
}
