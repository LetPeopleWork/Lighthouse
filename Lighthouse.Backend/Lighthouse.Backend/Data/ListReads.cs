using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Data
{
    /// <summary>
    /// Reads a list whose parts, such as a Feature and its work, come from separate statements. On Postgres a refresh can
    /// store new rows between them, and the read then fails although nothing is wrong, so the list is read again.
    /// A tracked list keeps what the first try loaded and completes it. A row the refresh deleted meanwhile can still be
    /// in it, and saving a change to that row is refused, as for any row that is gone.
    /// </summary>
    public static class ListReads
    {
        private const int MostReads = 3;

        public static List<T> ReadWhole<T>(this IQueryable<T> list) => Read(list, MostReads);

        public static Task<List<T>> ReadWholeAsync<T>(this IQueryable<T> list) => ReadAsync(list, MostReads);

        private static List<T> Read<T>(IQueryable<T> list, int readsLeft)
        {
            try
            {
                return [.. list];
            }
            catch (DbQueryConcurrencyException) when (readsLeft > 1)
            {
                return Read(list, readsLeft - 1);
            }
        }

        private static async Task<List<T>> ReadAsync<T>(IQueryable<T> list, int readsLeft)
        {
            try
            {
                return await list.ToListAsync();
            }
            catch (DbQueryConcurrencyException) when (readsLeft > 1)
            {
                return await ReadAsync(list, readsLeft - 1);
            }
        }
    }
}
