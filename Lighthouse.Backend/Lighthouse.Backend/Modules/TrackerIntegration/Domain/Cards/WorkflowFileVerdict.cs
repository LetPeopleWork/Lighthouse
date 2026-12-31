namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>What the file a unit names turned out to be.</summary>
    public abstract record WorkflowFileVerdict
    {
        private WorkflowFileVerdict()
        {
        }

        public sealed record Usable(WorkflowFile File) : WorkflowFileVerdict;

        /// <summary>There is no such file, it is not a workflow file, or it has a mistake. The message is for the person who set up the unit.</summary>
        public sealed record Refused(string Message) : WorkflowFileVerdict;
    }
}
