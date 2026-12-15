using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>How an over-time route answers a request the over-time history refused.</summary>
    public static class OverTimeRefusalResponse
    {
        public static ObjectResult RefusedWith(this ControllerBase controller, OverTimeRefusal refusal)
        {
            return controller.BadRequest(refusal switch
            {
                OverTimeRefusal.WindowIsInverted => "Start date must be before end date.",
                OverTimeRefusal.HorizonIsNotKept => "Horizon must be one of 30, 60 or 90 days.",
                OverTimeRefusal.MetricTypeIsUnsupported => "Unsupported process behavior metric type.",
                _ => throw new ArgumentOutOfRangeException(nameof(refusal), refusal, "Every over-time refusal needs its own 400 sentence. Add the new refusal to OverTimeRefusalResponse."),
            });
        }
    }
}
