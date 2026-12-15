using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    public sealed class UpperItemOutlooks : IUpperItemOutlookReader
    {
        public Task<IReadOnlyDictionary<int, CompletionOutlook>> OutlookOfEach(IReadOnlyCollection<int> upperItemIds)
            => Task.FromResult<IReadOnlyDictionary<int, CompletionOutlook>>(new Dictionary<int, CompletionOutlook>());
    }
}
