using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Domain;

namespace Lighthouse.Backend.Tests.Modules.Access.Domain
{
    [TestFixture]
    public class ApiKeyOwnerTest
    {
        private static readonly UserProfile Alice = new() { Id = 5, Subject = "alice-subject", DisplayName = "Alice" };

        private static readonly UserProfile AliceInCapitals = new() { Id = 6, Subject = "ALICE-SUBJECT", DisplayName = "Another Alice" };

        private static readonly UserProfile OneSam = new() { Id = 7, Subject = "sam-one", DisplayName = "Sam" };

        private static readonly UserProfile OtherSam = new() { Id = 8, Subject = "sam-two", DisplayName = "Sam" };

        [Test]
        public void A_key_with_a_blank_owner_subject_belongs_to_the_profile_it_names()
        {
            var key = new ApiKey { OwnerSubject = "  ", OwnerUserProfileId = Alice.Id };

            Assert.That(ApiKeyOwner.TryResolveOwnerSubject(key, [Alice, OneSam]), Is.EqualTo("alice-subject"));
        }

        [Test]
        public void A_subject_finds_only_the_profile_that_spells_it_the_same_way()
        {
            Assert.That(ApiKeyOwner.ResolveOwnerProfileBySubject("alice-subject", [AliceInCapitals, Alice]), Is.SameAs(Alice));
        }

        [TestCase("nobody-any-more", "Alice", "alice-subject", TestName = "A key whose owner subject has no profile is matched by its creator's display name")]
        [TestCase("Alice-Subject", "", null, TestName = "An owner subject in another case does not give the key to that profile")]
        [TestCase(null, "alice", null, TestName = "A creator's display name in another case does not give the key to that profile")]
        [TestCase(null, "Sam", null, TestName = "A key whose creator could be either of two people belongs to neither")]
        public void A_key_is_given_to_a_profile_only_when_the_match_is_certain(string? ownerSubject, string createdByUser, string? expectedSubject)
        {
            var key = new ApiKey { OwnerSubject = ownerSubject, CreatedByUser = createdByUser };

            Assert.That(ApiKeyOwner.TryResolveOwnerProfile(key, [Alice, OneSam, OtherSam])?.Subject, Is.EqualTo(expectedSubject));
        }
    }
}
