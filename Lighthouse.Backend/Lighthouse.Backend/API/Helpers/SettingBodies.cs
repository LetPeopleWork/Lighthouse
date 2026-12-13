using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>
    /// A route that serves several levels takes its body as JSON and reads it as the settings of the level in the address,
    /// refusing it as a bound body is refused: a 400 that names what is wrong.
    /// </summary>
    public class SettingBodies(IOptions<Microsoft.AspNetCore.Mvc.JsonOptions> json)
    {
        public IActionResult? Refusal<TSetting>(ControllerBase controller, JsonElement body, out TSetting? setting)
            where TSetting : class
        {
            try
            {
                setting = body.Deserialize<TSetting>(json.Value.JsonSerializerOptions);
            }
            catch (JsonException problem)
            {
                setting = null;
                controller.ModelState.AddModelError(string.Empty, problem.Message);
                return controller.ValidationProblem();
            }

            if (setting is null)
            {
                controller.ModelState.AddModelError(string.Empty, "A body with the settings of the unit is required.");
                return controller.ValidationProblem();
            }

            return controller.TryValidateModel(setting) ? null : controller.ValidationProblem();
        }
    }
}
