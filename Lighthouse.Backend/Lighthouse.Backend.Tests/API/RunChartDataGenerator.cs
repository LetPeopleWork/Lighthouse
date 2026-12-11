using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Tests.API
{
    internal static class RunChartDataGenerator
    {
        public static Throughput GenerateThroughput(int[] input) => new([.. GenerateRunChartData(input).Values]);

        public static Dictionary<int, List<WorkItemBase>> GenerateRunChartData(int[] input)
        {
            var runChartData = new Dictionary<int, List<WorkItemBase>>();

            for (var index = 0; index < input.Length; index++)
            {
                runChartData[index] = new List<WorkItemBase>();

                for (var i = 0; i < input[index]; i++)
                {
                    runChartData[index].Add(new WorkItemBase
                    {
                        Id = index * 10 + i,
                        Name = $"Item {index * 10 + i}",
                        CreatedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-index),
                        StartedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-index + 1),
                        ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-index + 2)
                    });
                }
            }

            return runChartData;
        }
    }
}
