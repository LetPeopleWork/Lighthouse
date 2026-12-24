using Lighthouse.Backend.Configuration;
using Lighthouse.Backend.Modules.Access.Application;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Access.Application
{
    internal static class SlowKeyCheckLimits
    {
        public static SlowKeyCheckLimit WithTheBuiltInNumbers(TimeProvider clock)
            => new(Mock.Of<IOptionsMonitor<RateLimitingConfiguration>>(monitor => monitor.CurrentValue == new RateLimitingConfiguration()), clock);
    }
}
