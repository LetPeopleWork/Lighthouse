using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>A save that someone else's save overtook, between reading what it changes and writing it.</summary>
    internal static class OvertakenSave
    {
        public static async Task<T> AnsweredWith<T>(Func<T> refusal, Func<Task<T>> save)
        {
            try
            {
                return await save();
            }
            catch (DbUpdateConcurrencyException)
            {
                return refusal();
            }
        }
    }
}
