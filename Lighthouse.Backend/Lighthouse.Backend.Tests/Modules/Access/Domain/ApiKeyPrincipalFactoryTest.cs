using Lighthouse.Backend.Modules.Access.Domain;
using System.Security.Claims;

namespace Lighthouse.Backend.Tests.Modules.Access.Domain
{
    // Epic 5146 slice 02a (#5641) — ADR-129 D29.
    // A dropped api_key_id fails OPEN: GetEffectivePermissionsAsync stops intersecting with the
    // per-key scope and returns the OWNER's permissions. Comparing two principals cannot catch that,
    // because the comparison passes when both sides drop the claim — so presence is asserted first.
    [TestFixture]
    public class ApiKeyPrincipalFactoryTest
    {
        private const int ApiKeyId = 77;
        private const string OwnerSubject = "owner-subject";
        private const string OwnerDisplayName = "Owner Display Name";

        [Test]
        public void Create_ResolvedOwner_CarriesTheApiKeyIdClaim()
        {
            var principal = ApiKeyPrincipalFactory.Create(ResolvedKey(), SchemeUnderTest);

            var apiKeyIdClaim = principal.FindFirst(ApiKeyPrincipalFactory.ApiKeyIdClaimType);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(apiKeyIdClaim, Is.Not.Null,
                    "without api_key_id the session silently widens to the key owner's full scope");
                Assert.That(apiKeyIdClaim!.Value, Is.EqualTo("77"));
            }
        }

        [Test]
        public void Create_ResolvedOwner_CarriesTheStableSubjectClaim()
        {
            var principal = ApiKeyPrincipalFactory.Create(ResolvedKey(), SchemeUnderTest);

            var subjectClaim = principal.FindFirst(ApiKeyPrincipalFactory.SubjectClaimType);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subjectClaim, Is.Not.Null,
                    "without sub every scoped RBAC check fails closed");
                Assert.That(subjectClaim!.Value, Is.EqualTo(OwnerSubject));
            }
        }

        [Test]
        public void Create_UnlinkedOwner_EmitsNoSubjectButStillIdentifiesTheKey()
        {
            var principal = ApiKeyPrincipalFactory.Create(
                new ApiKeyValidationResult
                {
                    IsValid = true,
                    ApiKeyId = ApiKeyId,
                    OwnerResolutionState = ApiKeyOwnerResolutionState.Unlinked,
                },
                SchemeUnderTest);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(principal.FindFirst(ApiKeyPrincipalFactory.SubjectClaimType), Is.Null);
                Assert.That(principal.FindFirst(ApiKeyPrincipalFactory.ApiKeyIdClaimType), Is.Not.Null);
            }
        }

        [Test]
        public void Create_NoValidationResult_RefusesToBuildAPrincipal()
        {
            Assert.Throws<ArgumentNullException>(() => ApiKeyPrincipalFactory.Create(null!, SchemeUnderTest));
        }

        [Test]
        public void Create_UnlinkedOwnerStillCarryingASubject_EmitsNoSubjectClaim()
        {
            var principal = ApiKeyPrincipalFactory.Create(
                new ApiKeyValidationResult
                {
                    IsValid = true,
                    ApiKeyId = ApiKeyId,
                    OwnerResolutionState = ApiKeyOwnerResolutionState.Unlinked,
                    OwnerSubject = OwnerSubject,
                },
                SchemeUnderTest);

            Assert.That(principal.FindFirst(ApiKeyPrincipalFactory.SubjectClaimType), Is.Null,
                "the resolution state decides, not a leftover subject — an unlinked key must never authenticate as that person");
        }

        [Test]
        public void Create_ResolvedOwnerWithoutASubject_EmitsNoSubjectClaim()
        {
            var principal = ApiKeyPrincipalFactory.Create(
                new ApiKeyValidationResult
                {
                    IsValid = true,
                    ApiKeyId = ApiKeyId,
                    OwnerResolutionState = ApiKeyOwnerResolutionState.Resolved,
                    OwnerSubject = "   ",
                },
                SchemeUnderTest);

            Assert.That(principal.FindFirst(ApiKeyPrincipalFactory.SubjectClaimType), Is.Null,
                "a blank sub is an identity no RBAC row can match; emitting none at all is what fails closed");
        }

        [Test]
        public void Create_ResolvedOwner_CarriesTheOwnerDisplayNameAsTheNameClaim()
        {
            var principal = ApiKeyPrincipalFactory.Create(ResolvedKey(), SchemeUnderTest);

            Assert.That(principal.FindFirst(ApiKeyPrincipalFactory.NameClaimType)?.Value, Is.EqualTo(OwnerDisplayName),
                "the app shows this name for whoever the key acts for");
        }

        [Test]
        [TestCase((string?)null)]
        [TestCase("")]
        [TestCase("   ")]
        public void Create_ResolvedOwnerWithoutADisplayName_EmitsNoNameClaim(string? blankDisplayName)
        {
            var validationResult = ResolvedKey();
            validationResult.OwnerDisplayName = blankDisplayName;

            var principal = ApiKeyPrincipalFactory.Create(validationResult, SchemeUnderTest);

            Assert.That(principal.FindFirst(ApiKeyPrincipalFactory.NameClaimType), Is.Null,
                "no display name is not the same as a blank one — the SPA falls back only when the claim is absent");
        }

        private const string SchemeUnderTest = "AnyScheme";

        private static ApiKeyValidationResult ResolvedKey()
        {
            return new ApiKeyValidationResult
            {
                IsValid = true,
                ApiKeyId = ApiKeyId,
                OwnerResolutionState = ApiKeyOwnerResolutionState.Resolved,
                OwnerSubject = OwnerSubject,
                OwnerDisplayName = OwnerDisplayName,
            };
        }
    }
}
