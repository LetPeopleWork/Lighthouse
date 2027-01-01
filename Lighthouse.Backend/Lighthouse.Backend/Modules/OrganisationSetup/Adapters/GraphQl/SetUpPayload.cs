namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>What a change to the set-up answers: nothing, or why it was refused.</summary>
    public sealed record SetUpPayload(SetUpRefusal? Refusal)
    {
        public static SetUpPayload Done { get; } = new((SetUpRefusal?)null);

        public static SetUpPayload Refused(SetUpRefusal refusal) => new(refusal);
    }
}
