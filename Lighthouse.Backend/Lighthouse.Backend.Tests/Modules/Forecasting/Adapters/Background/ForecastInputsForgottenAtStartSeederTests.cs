using Lighthouse.Backend.Services.Implementation.Seeding;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Background;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Adapters.Background
{
    public class ForecastInputsForgottenAtStartSeederTests
    {
        private Mock<IForecastInputFingerprintStore> fingerprintStoreMock;

        [SetUp]
        public void Setup()
        {
            fingerprintStoreMock = new Mock<IForecastInputFingerprintStore>();
            fingerprintStoreMock.Setup(r => r.InvalidateAll(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        }

        [Test]
        public async Task Seed_ForgetsWhatEveryPortfolioRecordedOnce_AndTouchesNothingElse()
        {
            var subject = new ForecastInputsForgottenAtStartSeeder(fingerprintStoreMock.Object);

            await subject.Seed();

            fingerprintStoreMock.Verify(r => r.InvalidateAll(It.IsAny<CancellationToken>()), Times.Once);
            fingerprintStoreMock.VerifyNoOtherCalls();
        }
    }
}
