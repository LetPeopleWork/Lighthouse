namespace Lighthouse.Backend.Modules.Access.Contracts
{
    /// <summary>Says that a schema field needs no check in front of it, and why.</summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Property)]
    public sealed class ChecksAccessItselfAttribute(string reason) : Attribute
    {
        public string Reason { get; } = reason;
    }
}
