namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>Why nothing was stored.</summary>
    /// <param name="Message">A sentence that is shown as it stands.</param>
    public sealed record ConnectionRefusal(ConnectionRefusalReason Reason, string Message)
    {
        public static ConnectionRefusal ChangedMeanwhile { get; } = new(ConnectionRefusalReason.ChangedMeanwhile, "This connection was changed by someone else since you opened it. Reload to get the latest values, then re-apply your change.");

        public static ConnectionRefusal SecretNeeded { get; } = new(ConnectionRefusalReason.SecretNeeded, "Enter the secret again to save this connection.");

        public static ConnectionRefusal NotAccepted(IEnumerable<string> reasons) => new(ConnectionRefusalReason.NotAccepted, string.Join(" ", reasons));
    }
}
