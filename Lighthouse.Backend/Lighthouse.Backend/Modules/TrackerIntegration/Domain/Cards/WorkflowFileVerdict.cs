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
        /// <param name="Message">What to tell that person.</param>
        /// <param name="IsAnotherFile">The file is there and has no mistake, it is just no workflow file.</param>
        public sealed record Refused(string Message, bool IsAnotherFile = false) : WorkflowFileVerdict;
    }
}
