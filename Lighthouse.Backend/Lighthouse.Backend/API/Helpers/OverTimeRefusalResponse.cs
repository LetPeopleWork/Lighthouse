using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>How an over-time route answers a request the over-time history refused.</summary>
    public static class OverTimeRefusalResponse
    {
        public static ObjectResult RefusedWith(this ControllerBase controller, OverTimeRefusal refusal)
        {
            return controller.BadRequest(refusal.Sentence());
        }
    }
}
