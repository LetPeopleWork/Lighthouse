using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Modules.Access.Contracts
{
    /// <summary>
    /// Says that a schema field may be used only by someone who holds a right that belongs to no unit, such as System Admin.
    /// A right on a unit stops the schema build here, because nothing would say which unit.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Property)]
    public sealed class NeedsRightAttribute(RbacGuardRequirement right) : Attribute
    {
        public RbacGuardRequirement Right { get; } = right;
    }
}
