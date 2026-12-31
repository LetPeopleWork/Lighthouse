using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;

namespace Lighthouse.Backend.Platform.UpdateQueue
{
    public interface IUpdateTaskNaming
    {
        string NameOf(UpdateStatus work);

        /// <summary>The name, and the level of the unit the work is about; no level once that unit is gone.</summary>
        (string Name, int? Level) Describe(UpdateStatus work);
    }
}
