namespace Lighthouse.Backend.Services.Interfaces
{
    /// <summary>An item an upper unit's query returns that another unit holds, with that unit's name, or none when the reader may not read it.</summary>
    public sealed record ItemHeldElsewhere(string ReferenceId, string? HolderName);
}
