using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Tests.Modules.Licensing;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging;
using Moq;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.Modules.Licensing.Application
{
    [TestFixture]
    public class LicenseServiceTest
    {
        private Mock<ILicenseStore> licenseStoreMock;

        [SetUp]
        public void SetUp()
        {
            licenseStoreMock = new Mock<ILicenseStore>();
        }

        [Test]
        public async Task ImportLicense_EmptyLicense_ReturnsNull()
        {
            var licenseService = CreateSubject();

            var result = await licenseService.ImportLicense(string.Empty);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task ImportLicense_IsNotValidJson_ReturnsNull()
        {
            var licenseService = CreateSubject();
            var licenseContent = "This is not a valid JSON string";

            var result = await licenseService.ImportLicense(licenseContent);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task ImportLicense_ValidLicense_ReturnsLicenseInfo()
        {
            var licenseService = CreateSubject();

            var result = await licenseService.ImportLicense(TestLicenseData.ValidExpiredLicense);

            Assert.That(result, Is.Not.Null);
        }

        [Test]
        public async Task ImportLicense_InvalidLicense_ReturnsNull()
        {
            var licenseService = CreateSubject();
            
            var result = await licenseService.ImportLicense(TestLicenseData.InvalidLicense);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task ImportLicense_ValidLicense_StoresInDatabase()
        {
            var licenseService = CreateSubject();
            
            await licenseService.ImportLicense(TestLicenseData.ValidExpiredLicense);

            licenseStoreMock.Verify(store => store.Add(It.IsAny<LicenseInformation>()), Times.Once);
            licenseStoreMock.Verify(store => store.Save(), Times.Once);
        }

        [Test]
        public async Task ImportLicense_NoLicenseYet_AddsTheImportedLicense()
        {
            var licenseService = CreateSubject();
            LicenseInformation? added = null;
            licenseStoreMock.Setup(store => store.Add(It.IsAny<LicenseInformation>())).Callback<LicenseInformation>(license => added = license);

            var imported = await licenseService.ImportLicense(TestLicenseData.ValidExpiredLicense);

            Assert.That(added, Is.SameAs(imported));
        }

        [Test]
        public async Task ImportLicense_LicenseAlreadyStored_OverwritesTheStoredLicenseInsteadOfAddingASecond()
        {
            var licenseService = CreateSubject();
            var stored = new LicenseInformation
            {
                Name = "Old Name",
                Email = "old@mail.com",
                LicenseNumber = "1",
                Organization = "Old Org",
                ExpiryDate = TestToday.FrozenNow.UtcDateTime.AddYears(-3),
                ValidFrom = TestToday.FrozenNow.UtcDateTime.AddYears(-4),
                Signature = "old-signature",
            };
            licenseStoreMock.Setup(store => store.Current()).Returns(stored);

            var imported = await licenseService.ImportLicense(TestLicenseData.ValidExpiredLicense);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(imported, Is.Not.Null);
                Assert.That(stored.Name, Is.EqualTo(imported!.Name));
                Assert.That(stored.Email, Is.EqualTo(imported.Email));
                Assert.That(stored.LicenseNumber, Is.EqualTo(imported.LicenseNumber));
                Assert.That(stored.Organization, Is.EqualTo(imported.Organization));
                Assert.That(stored.ExpiryDate, Is.EqualTo(imported.ExpiryDate));
                Assert.That(stored.ValidFrom, Is.EqualTo(imported.ValidFrom));
                Assert.That(stored.Signature, Is.EqualTo(imported.Signature));
                licenseStoreMock.Verify(store => store.Add(It.IsAny<LicenseInformation>()), Times.Never);
                licenseStoreMock.Verify(store => store.Save(), Times.Once);
            }
        }

        [Test]
        public void GetLicenseData_NoLicense_ReturnsNullAndFalse()
        {
            var licenseService = CreateSubject();
            licenseStoreMock.Setup(store => store.Current()).Returns((LicenseInformation?)null);

            var (licenseInfo, isValid) = licenseService.GetLicenseData();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(licenseInfo, Is.Null);
                Assert.That(isValid, Is.False);
            }
        }

        [Test]
        public async Task GetLicenseData_ValidLicense_ReturnsLicenseInformationAndTrue()
        {
            var licenseService = CreateSubject();
            
            var licenseInfo = await licenseService.ImportLicense(TestLicenseData.ValidExpiredLicense) ?? throw new ArgumentNullException("LicenseInfo cannot be null");
            licenseStoreMock.Setup(store => store.Current()).Returns(licenseInfo);

            var (result, isValid) = licenseService.GetLicenseData();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(isValid, Is.True);
            }
        }

        [Test]
        public void GetLicenseData_InvalidLicense_ReturnsLicenseInformationAndFalse()
        {
            var licenseService = CreateSubject();

            licenseStoreMock.Setup(store => store.Current()).Returns(
                new LicenseInformation
                {
                    Name = "Invalid License",
                    Organization = "Test Org",
                    Email = "invalid@mail.com",
                    ExpiryDate = TestToday.FrozenNow.UtcDateTime.AddDays(10),
                    Signature = "invalid_signature"
                });

            var (result, isValid) = licenseService.GetLicenseData();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(isValid, Is.False);
            }
        }

        [Test]
        public async Task CanUsePremiumFeature_InvalidLicense_ReturnsFalse()
        {
            var licenseService = CreateSubject();

            await licenseService.ImportLicense(TestLicenseData.InvalidLicense);

            var canUsePremiumFeatures = licenseService.CanUsePremiumFeatures();
            Assert.That(canUsePremiumFeatures, Is.False);
        }

        [Test]
        public async Task CanUsePremiumFeature_ValidLicense_Expired_ReturnsFalse()
        {
            var licenseService = CreateSubject();

            await licenseService.ImportLicense(TestLicenseData.ValidExpiredLicense);

            var canUsePremiumFeatures = licenseService.CanUsePremiumFeatures();
            Assert.That(canUsePremiumFeatures, Is.False);
        }

        [Test]
        public void CanUsePremiumFeature_ValidLicense_NotExpired_ReturnsTrue()
        {
            var licenseInfo = new LicenseInformation
            {
                Name = "Benjamin",
                Organization = "Let People Work",
                Email = "benjamin@letpeople.work",
                ExpiryDate = TestToday.FrozenNow.UtcDateTime.AddYears(1),
            };

            var licenseVerifierMock = new Mock<ILicenseVerifier>();
            licenseVerifierMock
                .Setup(verifier => verifier.VerifyLicense(licenseInfo))
                .Returns(true);

            licenseStoreMock.Setup(store => store.Current()).Returns(licenseInfo);

            var licenseService = CreateSubject(licenseVerifierMock.Object);

            var canUsePremiumFeatures = licenseService.CanUsePremiumFeatures();

            Assert.That(canUsePremiumFeatures, Is.True);
        }

        [Test]
        public void CanUsePremiumFeature_ValidLicense_ExpiresToday_ReturnsTrue()
        {
            var licenseInfo = new LicenseInformation
            {
                Name = "Benjamin",
                Organization = "Let People Work",
                Email = "benjamin@letpeople.work",
                ExpiryDate = TestToday.AmbientAsUtcMidnight,
            };

            var licenseVerifierMock = new Mock<ILicenseVerifier>();
            licenseVerifierMock
                .Setup(verifier => verifier.VerifyLicense(licenseInfo))
                .Returns(true);

            licenseStoreMock.Setup(store => store.Current()).Returns(licenseInfo);

            var licenseService = CreateSubject(licenseVerifierMock.Object);

            var canUsePremiumFeatures = licenseService.CanUsePremiumFeatures();

            Assert.That(canUsePremiumFeatures, Is.True);
        }

        [Test]
        public void CanUsePremiumFeature_ValidLicense_ValidFromInFuture_ReturnsFalse()
        {
            var licenseInfo = new LicenseInformation
            {
                Name = "Benjamin",
                Organization = "Let People Work",
                Email = "benjamin@letpeople.work",
                ExpiryDate = TestToday.FrozenNow.UtcDateTime.AddYears(1),
                ValidFrom = TestToday.FrozenNow.UtcDateTime.AddDays(10),
            };

            var licenseVerifierMock = new Mock<ILicenseVerifier>();
            licenseVerifierMock
                .Setup(verifier => verifier.VerifyLicense(licenseInfo))
                .Returns(true);

            licenseStoreMock.Setup(store => store.Current()).Returns(licenseInfo);

            var licenseService = CreateSubject(licenseVerifierMock.Object);

            var canUsePremiumFeatures = licenseService.CanUsePremiumFeatures();

            Assert.That(canUsePremiumFeatures, Is.False);
        }

        [Test]
        public void CanUsePremiumFeature_ValidLicense_ValidFromInPast_ReturnsTrue()
        {
            var licenseInfo = new LicenseInformation
            {
                Name = "Benjamin",
                Organization = "Let People Work",
                Email = "benjamin@letpeople.work",
                ExpiryDate = TestToday.FrozenNow.UtcDateTime.AddYears(1),
                ValidFrom = TestToday.FrozenNow.UtcDateTime.AddDays(-10),
            };

            var licenseVerifierMock = new Mock<ILicenseVerifier>();
            licenseVerifierMock
                .Setup(verifier => verifier.VerifyLicense(licenseInfo))
                .Returns(true);

            licenseStoreMock.Setup(store => store.Current()).Returns(licenseInfo);

            var licenseService = CreateSubject(licenseVerifierMock.Object);

            var canUsePremiumFeatures = licenseService.CanUsePremiumFeatures();

            Assert.That(canUsePremiumFeatures, Is.True);
        }

        [Test]
        public void CanUsePremiumFeature_ValidLicense_ValidFromToday_ReturnsTrue()
        {
            var licenseInfo = new LicenseInformation
            {
                Name = "Benjamin",
                Organization = "Let People Work",
                Email = "benjamin@letpeople.work",
                ExpiryDate = TestToday.FrozenNow.UtcDateTime.AddYears(1),
                ValidFrom = TestToday.AmbientAsUtcMidnight,
            };

            var licenseVerifierMock = new Mock<ILicenseVerifier>();
            licenseVerifierMock
                .Setup(verifier => verifier.VerifyLicense(licenseInfo))
                .Returns(true);

            licenseStoreMock.Setup(store => store.Current()).Returns(licenseInfo);

            var licenseService = CreateSubject(licenseVerifierMock.Object);

            var canUsePremiumFeatures = licenseService.CanUsePremiumFeatures();

            Assert.That(canUsePremiumFeatures, Is.True);
        }

        [Test]
        public void CanUsePremiumFeature_ValidLicense_ValidFromNull_ReturnsTrue()
        {
            var licenseInfo = new LicenseInformation
            {
                Name = "Benjamin",
                Organization = "Let People Work",
                Email = "benjamin@letpeople.work",
                ExpiryDate = TestToday.FrozenNow.UtcDateTime.AddYears(1),
                ValidFrom = null,
            };

            var licenseVerifierMock = new Mock<ILicenseVerifier>();
            licenseVerifierMock
                .Setup(verifier => verifier.VerifyLicense(licenseInfo))
                .Returns(true);

            licenseStoreMock.Setup(store => store.Current()).Returns(licenseInfo);

            var licenseService = CreateSubject(licenseVerifierMock.Object);

            var canUsePremiumFeatures = licenseService.CanUsePremiumFeatures();

            Assert.That(canUsePremiumFeatures, Is.True);
        }

        [Test]
        public async Task ImportLicense_LicenseWithoutValidFrom_SetsValidFromToNull()
        {
            var licenseService = CreateSubject();
            
            var result = await licenseService.ImportLicense(TestLicenseData.ValidExpiredLicense);

            // The valid_expired_license.json doesn't have valid_from, so it should be null
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.ValidFrom, Is.Null);
        }

        [Test]
        public void CanUsePremiumFeature_StoredLicenseFailsVerification_IsNotValidAndIsNoPremiumLicense()
        {
            var licenseInfo = new LicenseInformation
            {
                Name = "Benjamin",
                Organization = "Let People Work",
                Email = "benjamin@letpeople.work",
                ExpiryDate = TestToday.FrozenNow.UtcDateTime.AddYears(1),
            };

            var licenseVerifierMock = new Mock<ILicenseVerifier>();
            licenseVerifierMock.Setup(verifier => verifier.VerifyLicense(licenseInfo)).Returns(false);
            licenseStoreMock.Setup(store => store.Current()).Returns(licenseInfo);

            var licenseService = CreateSubject(licenseVerifierMock.Object);

            var (stored, isValid) = licenseService.GetLicenseData();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stored, Is.SameAs(licenseInfo));
                Assert.That(isValid, Is.False);
                Assert.That(licenseService.CanUsePremiumFeatures(), Is.False);
            }
        }

        [Test]
        public async Task ImportLicense_LicenseWithValidFrom_KeepsValidFromAsUtc()
        {
            const string licenseWithValidFrom = """
                {"license":{"name":"Benjamin","email":"benjamin@letpeople.work","organization":"Let People Work","expiry":"2030-01-01T00:00:00","valid_from":"2026-01-15T00:00:00"},"signature":"c2lnbmF0dXJl"}
                """;
            var licenseVerifierMock = new Mock<ILicenseVerifier>();
            licenseVerifierMock.Setup(verifier => verifier.VerifyLicense(It.IsAny<LicenseInformation>())).Returns(true);
            var licenseService = CreateSubject(licenseVerifierMock.Object);

            var result = await licenseService.ImportLicense(licenseWithValidFrom);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.ValidFrom, Is.EqualTo(new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc)));
        }

        [Test]
        public async Task ClearLicense_NoLicense_DoesNotThrow()
        {
            var licenseService = CreateSubject();
            licenseStoreMock.Setup(store => store.Current()).Returns((LicenseInformation?)null);

            await Assert.DoesNotThrowAsync(async () => await licenseService.ClearLicense());

            licenseStoreMock.Verify(store => store.Remove(It.IsAny<int>()), Times.Never);
            licenseStoreMock.Verify(store => store.Save(), Times.Never);
        }

        [Test]
        public async Task ClearLicense_WithLicense_RemovesLicenseFromStore()
        {
            var licenseService = CreateSubject();
            var licenseInfo = new LicenseInformation
            {
                Id = 1,
                Name = "Test User",
                Organization = "Test Org",
                Email = "test@example.com",
                ExpiryDate = TestToday.FrozenNow.UtcDateTime.AddDays(30),
                Signature = "test_signature"
            };

            licenseStoreMock.Setup(store => store.Current()).Returns(licenseInfo);

            await licenseService.ClearLicense();

            licenseStoreMock.Verify(store => store.Remove(licenseInfo.Id), Times.Once);
            licenseStoreMock.Verify(store => store.Save(), Times.Once);
        }

        [Test]
        public async Task ClearLicense_WithLicense_SubsequentGetLicenseDataReturnsNull()
        {
            var licenseService = CreateSubject();
            var licenseInfo = await licenseService.ImportLicense(TestLicenseData.ValidExpiredLicense);

            // Setup: Initially has license
            licenseStoreMock.Setup(store => store.Current()).Returns(licenseInfo!);

            var (initialLicense, initialIsValid) = licenseService.GetLicenseData();
            Assert.That(initialLicense, Is.Not.Null);

            // Clear license
            await licenseService.ClearLicense();

            // Setup: After clearing, no license
            licenseStoreMock.Setup(store => store.Current()).Returns((LicenseInformation?)null);

            var (clearedLicense, clearedIsValid) = licenseService.GetLicenseData();
            
            using (Assert.EnterMultipleScope())
            {
                Assert.That(clearedLicense, Is.Null);
                Assert.That(clearedIsValid, Is.False);
            }
        }

        /// <summary>
        /// 02:00 UTC on the 11th is still the 10th in Los Angeles. A licence
        /// expiring on the 10th must survive the licensee's whole 10th, not lapse mid-afternoon.
        /// </summary>
        [Test]
        public void CanUsePremiumFeature_ExpiresOnTheInstanceDayWhileUtcIsAlreadyTomorrow_ReturnsTrue()
        {
            var licenseInfo = new LicenseInformation
            {
                Name = "Benjamin",
                Organization = "Let People Work",
                Email = "benjamin@letpeople.work",
                ExpiryDate = new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc),
            };

            var licenseVerifierMock = new Mock<ILicenseVerifier>();
            licenseVerifierMock.Setup(verifier => verifier.VerifyLicense(licenseInfo)).Returns(true);
            licenseStoreMock.Setup(store => store.Current()).Returns(licenseInfo);

            var clock = new FakeLighthouseClock(
                new DateTimeOffset(2026, 3, 11, 2, 0, 0, TimeSpan.Zero),
                TimeZoneInfo.FindSystemTimeZoneById("America/Los_Angeles"));

            var licenseService = CreateSubject(licenseVerifierMock.Object, clock);

            Assert.That(licenseService.CanUsePremiumFeatures(), Is.True);
        }

        private LicenseService CreateSubject(ILicenseVerifier? licenseVerifierOverride = null, ILighthouseClock? clock = null)
        {
            var licenseVerifier = licenseVerifierOverride ?? new LicenseVerifier();

            return new LicenseService(Mock.Of<ILogger<LicenseService>>(), licenseStoreMock.Object, licenseVerifier, clock ?? TestToday.Clock);
        }
    }
}
