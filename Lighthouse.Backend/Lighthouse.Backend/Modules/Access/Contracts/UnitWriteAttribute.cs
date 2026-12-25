namespace Lighthouse.Backend.Modules.Access.Contracts
{
    /// <summary>
    /// Says that a schema field may be used only by someone who may change the unit it belongs to: the unit it sits on, or
    /// the unit its argument unit or its arguments level and number name.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Property)]
    public sealed class UnitWriteAttribute : Attribute;
}
