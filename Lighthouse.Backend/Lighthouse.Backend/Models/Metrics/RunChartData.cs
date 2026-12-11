namespace Lighthouse.Backend.Models.Metrics
{
    public class RunChartData
    {
        public RunChartData() : this(new Dictionary<int, List<WorkItemBase>>())
        {
        }

        public RunChartData(Dictionary<int, List<WorkItemBase>> workItemsPerUnitOfTime)
        {
            WorkItemsPerUnitOfTime = workItemsPerUnitOfTime;
        }
    
        private int[] GetValuePerUnitOfTime() => WorkItemsPerUnitOfTime.Keys.Select(k => WorkItemsPerUnitOfTime[k].Count).ToArray();
    
        public Dictionary<int, List<WorkItemBase>> WorkItemsPerUnitOfTime { get; }

        public int History => WorkItemsPerUnitOfTime.Count;

        public int Total => GetValuePerUnitOfTime().Sum();
    
        public IEnumerable<int> CountPerDay => WorkItemsPerUnitOfTime.OrderBy(day => day.Key).Select(day => day.Value.Count);

        public int GetCountOnDay(int day)
        {
            return WorkItemsPerUnitOfTime[day].Count;
        }

        public int[] BlackoutDayIndices { get; set; } = [];
    }
}
