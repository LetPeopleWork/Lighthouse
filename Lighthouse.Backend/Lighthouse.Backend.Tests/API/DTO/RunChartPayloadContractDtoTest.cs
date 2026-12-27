using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.API.DTO
{
    public class RunChartPayloadContractDtoTest
    {
        private static readonly string[] Urgent = ["urgent"];

        private static readonly int[] BothItems = [1, 2];

        [Test]
        public void CreatePortfolioRunChartWorkItemDto_ItemIsNotAFeature_ReportsNoSizeAndNoOwningTeam()
        {
            var workItem = new WorkItem
            {
                Id = 42,
                Name = "An item that is not a Feature",
                State = "Doing",
                StateCategory = StateCategories.Doing,
            };

            var subject = new PortfolioRunChartWorkItemDto(FlowItem.Of(workItem, new FakeLighthouseClock(DateTimeOffset.UtcNow)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.OwningTeam, Is.Empty);
                Assert.That(subject.Size, Is.Zero);
            }
        }

        [Test]
        public void A_Feature_reports_its_size_and_its_owning_team()
        {
            var team = new Team { Id = 1, Name = "Payments" };
            var feature = new Feature(team, 2) { Id = 7, Name = "A Feature", OwningTeam = "Payments" };

            var subject = new PortfolioRunChartWorkItemDto(FlowItem.Of(feature, new FakeLighthouseClock(DateTimeOffset.UtcNow)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.Size, Is.EqualTo(2));
                Assert.That(subject.OwningTeam, Is.EqualTo("Payments"));
            }
        }

        [Test]
        public void The_fields_a_client_side_filter_matches_on_are_carried()
        {
            var workItem = new WorkItem { Id = 5, Name = "Item", Tags = ["urgent"], AdditionalFieldValues = { [3] = "Yes" } };

            var subject = new RunChartWorkItemDto(FlowItem.Of(workItem, new FakeLighthouseClock(DateTimeOffset.UtcNow)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.Tags, Is.EqualTo(Urgent));
                Assert.That(subject.AdditionalFieldValues[3], Is.EqualTo("Yes"));
            }
        }

        [Test]
        public void Each_item_of_each_day_is_sent_with_its_type_so_the_reader_can_filter_it()
        {
            var data = RunChartOf(Mock.Of<IBlockedItemService>(), [[new WorkItem { Id = 1, Type = "Bug" }, new WorkItem { Id = 2, Type = "Story" }], [new WorkItem { Id = 3, Type = "Chore" }]]);

            var days = System.Text.Json.JsonSerializer.SerializeToElement(data, System.Text.Json.JsonSerializerOptions.Web).GetProperty("workItemsPerUnitOfTime");

            Assert.That(
                days.EnumerateObject().Select(day => string.Join(",", day.Value.EnumerateArray().Select(item => item.GetProperty("type").GetString()))),
                Is.EqualTo(["Bug,Story", "Chore"]));
        }

        [Test]
        public void An_item_open_on_several_days_is_asked_about_once_and_keeps_the_day_order_of_the_throughput()
        {
            var first = new WorkItem { Id = 1 };
            var second = new WorkItem { Id = 2 };
            var asked = new List<int>();
            var blockedItemService = new Mock<IBlockedItemService>();
            blockedItemService.Setup(service => service.IsBlocked(It.IsAny<WorkItem>(), It.IsAny<Team>()))
                .Returns((WorkItem item, Team _) => { asked.Add(item.Id); return item.Id == 1; });

            var data = RunChartOf(blockedItemService.Object, [[first, second], [first]]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(asked, Is.EqualTo(BothItems));
                Assert.That(data.Total, Is.EqualTo(3));
                Assert.That(data.WorkItemsPerUnitOfTime[0].Select(item => (item.Id, item.IsBlocked)), Is.EqualTo(new[] { (1, true), (2, false) }));
                Assert.That(data.WorkItemsPerUnitOfTime[1].Select(item => (item.Id, item.IsBlocked)), Is.EqualTo(new[] { (1, true) }));
            }
        }

        private static RunChartDataDto<RunChartWorkItemDto> RunChartOf(IBlockedItemService blockedItemService, WorkItemBase[][] itemsPerDay)
        {
            var reader = new FlowItemReader(blockedItemService, new FakeLighthouseClock(new DateTimeOffset(2026, 3, 11, 9, 0, 0, TimeSpan.Zero)));
            var rows = reader.Rows(new Team { Id = 1 }.OnAConnectionWithoutDefaults(), itemsPerDay.SelectMany(items => items));

            return RunChartDataDto<RunChartWorkItemDto>.Of(
                ItemsPerDay.Of(rows, [.. itemsPerDay.Select(items => items.Select(item => item.Id).ToList())], []),
                row => new RunChartWorkItemDto(row));
        }
    }
}
