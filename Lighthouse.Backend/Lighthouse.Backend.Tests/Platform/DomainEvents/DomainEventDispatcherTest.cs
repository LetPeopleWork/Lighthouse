using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Platform.DomainEvents
{
    public class DomainEventDispatcherTest
    {
        [Test]
        public async Task PublishAsync_RunsEveryRegisteredHandlerExactlyOnceWithTheEvent()
        {
            var firstHandler = new RecordingHandler();
            var secondHandler = new RecordingHandler();
            var subject = CreateSubject(firstHandler, secondHandler);

            var domainEvent = new UnitItemsRefreshed(42);
            await subject.PublishAsync(domainEvent);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(firstHandler.HandledEvents, Is.EqualTo(new[] { domainEvent }));
                Assert.That(secondHandler.HandledEvents, Is.EqualTo(new[] { domainEvent }));
            }
        }

        [Test]
        public async Task PublishAsync_OneHandlerThrows_StillRunsTheOthersAndDoesNotPropagate()
        {
            var throwingHandler = new ThrowingHandler();
            var survivingHandler = new RecordingHandler();
            var subject = CreateSubject(throwingHandler, survivingHandler);

            await subject.PublishAsync(new UnitItemsRefreshed(7));

            Assert.That(survivingHandler.HandledEvents, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task PublishAsync_OneHandlerThrows_LogsTheFailure()
        {
            var loggerMock = new Mock<ILogger<DomainEventDispatcher>>();
            var subject = CreateSubject(loggerMock.Object, new ThrowingHandler());

            await subject.PublishAsync(new UnitItemsRefreshed(7));

            loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        private static DomainEventDispatcher CreateSubject(params IDomainEventHandler<UnitItemsRefreshed>[] handlers)
        {
            return CreateSubject(Mock.Of<ILogger<DomainEventDispatcher>>(), handlers);
        }

        private static DomainEventDispatcher CreateSubject(ILogger<DomainEventDispatcher> logger, params IDomainEventHandler<UnitItemsRefreshed>[] handlers)
        {
            var services = new ServiceCollection();
            foreach (var handler in handlers)
            {
                services.AddSingleton(handler);
            }

            var scopeFactory = services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
            return new DomainEventDispatcher(scopeFactory, logger);
        }

        private sealed class RecordingHandler : IDomainEventHandler<UnitItemsRefreshed>
        {
            private readonly List<UnitItemsRefreshed> handledEvents = [];

            public IReadOnlyList<UnitItemsRefreshed> HandledEvents => handledEvents;

            public Task HandleAsync(UnitItemsRefreshed domainEvent, CancellationToken cancellationToken)
            {
                handledEvents.Add(domainEvent);
                return Task.CompletedTask;
            }
        }

        private sealed class ThrowingHandler : IDomainEventHandler<UnitItemsRefreshed>
        {
            public Task HandleAsync(UnitItemsRefreshed domainEvent, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("handler boom");
            }
        }
    }
}
