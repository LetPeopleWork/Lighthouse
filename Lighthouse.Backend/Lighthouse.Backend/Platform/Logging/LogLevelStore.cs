using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Platform.Logging
{
    public class LogLevelStore(LighthouseAppContext context) : ILogLevelStore
    {
        private const string Key = "Logging:Level";

        public string? Read()
            => context.AppSettings.AsNoTracking().SingleOrDefault(setting => setting.Key == Key)?.Value;

        public void Save(string level)
        {
            var row = context.AppSettings.SingleOrDefault(setting => setting.Key == Key);
            var entry = row is null
                ? context.AppSettings.Add(new AppSetting { Key = Key, Value = level })
                : context.Entry(row);
            entry.Entity.Value = level;

            try
            {
                context.SaveChanges();
            }
            finally
            {
                // A refused row left staged would be written again by the next save on this context, and fail it too.
                entry.State = EntityState.Detached;
            }
        }
    }
}
