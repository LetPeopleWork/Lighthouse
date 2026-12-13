using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>
    /// Reads the body of a route that serves every level as the settings of one level. The binder has refused a body that
    /// is not those settings by then, so reading it here cannot fail on its syntax.
    /// </summary>
    public class SettingBodies(IOptions<Microsoft.AspNetCore.Mvc.JsonOptions> json)
    {
        public TSetting Read<TSetting>(JsonElement body)
            where TSetting : class
            => body.Deserialize<TSetting>(json.Value.JsonSerializerOptions)!;
    }
}
