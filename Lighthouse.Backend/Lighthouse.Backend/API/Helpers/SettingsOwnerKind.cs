namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>Which kind of owner a refused setting belongs to, as the code of the refusal says it.</summary>
    public sealed record SettingsOwnerKind(string Code)
    {
        public static readonly SettingsOwnerKind Team = new("team");

        public static readonly SettingsOwnerKind Portfolio = new("portfolio");
    }
}
