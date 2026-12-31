using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>A state of a workflow file. Cards name it by its ID, people see its name.</summary>
    public sealed record CardState(string Id, string Name, StateCategories Category);
}
