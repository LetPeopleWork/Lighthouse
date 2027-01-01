using System.Collections.Concurrent;
using System.Globalization;
using System.IO.Pipelines;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Nodes;
using HotChocolate.Execution;
using HotChocolate.Execution.Configuration;
using HotChocolate.Transport.Formatters;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.TrackerIntegration;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Linear;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl
{
    /// <summary>
    /// A System Admin reads what each tracker needs, checks a connection, creates it and edits it, over GraphQL. The rules, the
    /// database and the encryption step of a save are the product's own; only the tracker's answers are made up.
    /// </summary>
    [TestFixture]
    public class CreatingCheckingAndEditingConnectionsOverGraphQlTest : ConnectionsWithAStandInTracker
    {
        private const int Payments = 7;

        private const string Site = "https://payments.atlassian.net";

        private const string AnotherSite = "https://billing.atlassian.net";

        private const string StoredSecret = "made-up-secret-of-payments";

        private const string TypedSecret = "made-up-secret-typed-now";

        private const string PaymentsUntouched =
            "7 Payments (Jira) by jira.cloud [Api Token=<made-up-secret-of-payments, sealed>, Jira Url=https://payments.atlassian.net, Username=alex@example.test] fields [Story Points, The tracker's own] mappings [1]";

        public enum WhenSomeoneElseSaves
        {
            BeforeTheSaveArrives,
            WhileTheSaveIsStored,
        }

        public enum WhatIsAsked
        {
            Check,
            Create,
            Edit,
        }

        public enum HowTheSecretTravels
        {
            ACheckTheTrackerRefuses,
            ACheckTheTrackerBreaksOff,
            ACheckThatIsNotWellFormed,
            ACreatedConnection,
            AnEditRefusedForItsNewAddress,
        }

        [SetUp]
        public Task GivenATrackerWithMadeUpAnswers() => GivenConnectionsCanBeChanged();

        // --- What each tracker needs ---

        [Test]
        public async Task Someone_who_is_no_admin_reads_for_every_tracker_how_to_sign_in_and_what_to_enter()
        {
            var answer = await WhenAsked(Ines, "query Trackers { trackers { tracker name highestPlace signInMethods { key displayName isPremium options { key displayName isSecret isOptional isAddress } } options { key value isSecret isOptional } } }");

            var listed = TrackersIn(answer);
            using var _ = Assert.EnterMultipleScope();
            Assert.That(
                listed.Select(one => one.Split(" with ")[0]),
                Is.EqualTo(new[]
                {
                    "New AzureDevOps Connection (azuredevops, up to any): ado.pat 'Personal Access Token' [Azure DevOps Url 'Organization URL' address, Personal Access Token 'Personal Access Token' secret]; "
                        + $"ado.oauth 'Azure DevOps (OAuth)' premium [Azure DevOps Url 'Organization URL' address, oauth.clientId 'Client ID', oauth.tenantId 'Directory (Tenant) ID', {OAuthWorkTrackingOptionNames.ClientSecret} 'Client Secret' secret]",
                    "New Jira Connection (jira, up to any): jira.cloud 'Jira Cloud (API Token)' [Jira Url 'Jira URL' address, Username 'Username (Email)', Api Token 'API Token' secret]; "
                        + "jira.datacenter 'Jira Data Center (Personal Access Token)' [Jira Url 'Jira URL' address, Api Token 'Personal Access Token' secret]; "
                        + "jira.scopedtoken 'Jira Cloud (Scoped Access Token)' [Jira Url 'Jira URL' address, Username 'Username (Email)', Api Token 'Scoped Access Token' secret]; "
                        + $"jira.oauth 'Jira Cloud (OAuth)' premium [Jira Url 'Jira URL' address, oauth.clientId 'Client ID', {OAuthWorkTrackingOptionNames.ClientSecret} 'Client Secret' secret]",
                    $"New Linear Connection (linear, up to 2): linear.apikey 'API Key' [{LinearWorkTrackingOptionNames.ApiKey} 'API Key' secret]",
                    "New Csv Connection (csv, up to any): none 'No Authentication' []",
                    $"New ServiceNow Connection (servicenow, up to 1): servicenow.basic 'Username and Password' [Instance Url 'ServiceNow Instance URL' address, Username 'Username', {ServiceNowWorkTrackingOptionNames.Password} 'Password' secret]",
                }),
                "WHAT: the trackers are not all listed with their ways to sign in. WHY: the form is built from this list, and it holds no stored connection, so whoever is signed in may read it. HOW: answer every supported tracker with its methods, options and highest level.");
            Assert.That(listed, Is.EqualTo(WhatRestOffers()), "WHAT: GraphQL offers something else than REST. WHY: the options and their first values are the ones REST gives. HOW: answer both from the same template.");
        }

        /// <summary>What an admin enters for one tracker, and its options as they are stored.</summary>
        private sealed record EnteredConnection(string Tracker, string Method, string StoredAs, string OptionsStored, Dictionary<string, object?>[] Sent)
        {
            /// <summary>The same options as the tracker is asked with: a secret is opened, and optional ones look like the others.</summary>
            public string OptionsAsked => OptionsStored
                .Replace("<", "", StringComparison.Ordinal)
                .Replace(", sealed>", "", StringComparison.Ordinal)
                .Replace("?=", "=", StringComparison.Ordinal);
        }

        // --- Creating ---

        private static IEnumerable<EnteredConnection> OnePerTracker()
        {
            yield return new EnteredConnection("AZURE_DEV_OPS", "ado.pat", "AzureDevOps", "Azure DevOps Url=https://dev.azure.com/payments, Personal Access Token=<made-up-secret-typed-now, sealed>",
                [Sent(AzureDevOpsWorkTrackingOptionNames.Url, "https://dev.azure.com/payments"), SentSecret(AzureDevOpsWorkTrackingOptionNames.PersonalAccessToken, TypedSecret)]);
            yield return new EnteredConnection("JIRA", "jira.cloud", "Jira", "Api Token=<made-up-secret-typed-now, sealed>, Jira Url=https://payments.atlassian.net, Username=alex@example.test",
                [Sent(JiraWorkTrackingOptionNames.Url, $"{Site}/jira/your-work"), Sent(JiraWorkTrackingOptionNames.Username, "alex@example.test"), SentSecret(JiraWorkTrackingOptionNames.ApiToken, TypedSecret)]);
            yield return new EnteredConnection("LINEAR", "linear.apikey", "Linear", $"{LinearWorkTrackingOptionNames.ApiKey}=<made-up-secret-typed-now, sealed>",
                [SentSecret(LinearWorkTrackingOptionNames.ApiKey, TypedSecret)]);
            yield return new EnteredConnection("CSV", "none", "Csv", "Delimiter=;, Tags Column?=Labels",
                [Sent(CsvWorkTrackingOptionNames.Delimiter, ";"), Sent(CsvWorkTrackingOptionNames.TagsHeader, "Labels", optional: true)]);
            yield return new EnteredConnection("SERVICE_NOW", "servicenow.basic", "ServiceNow", $"Instance Url=https://payments.service-now.test, {ServiceNowWorkTrackingOptionNames.Password}=<made-up-secret-typed-now, sealed>, Username=alex",
                [Sent(ServiceNowWorkTrackingOptionNames.InstanceUrl, "https://payments.service-now.test"), Sent(ServiceNowWorkTrackingOptionNames.Username, "alex"), SentSecret(ServiceNowWorkTrackingOptionNames.Password, TypedSecret)]);
        }

        private static IEnumerable<TestCaseData> OneConnectionPerTracker()
            => OnePerTracker().Select(one => new TestCaseData(one.Tracker, one.Method, one.Sent, $"Checkout ({one.StoredAs}) by {one.Method} [{one.OptionsStored}] fields [The tracker's own] mappings [0]")
                .SetArgDisplayNames(one.Tracker));

        private static IEnumerable<TestCaseData> OneCheckPerTracker()
            => OnePerTracker().Select(one => new TestCaseData(one.Tracker, one.Method, one.Sent, $"#0 {one.StoredAs} by {one.Method} [{one.OptionsAsked}] fields []")
                .SetArgDisplayNames(one.Tracker));

        [TestCaseSource(nameof(OneConnectionPerTracker))]
        public async Task A_created_connection_is_stored_with_its_secret_sealed_and_answered_as_it_is_read_afterwards(string tracker, string method, Dictionary<string, object?>[] options, string expected)
        {
            var answer = await WhenOneIsCreated(Alex, tracker, method, options);

            var stored = WhatIsStored();
            using var _ = Assert.EnterMultipleScope();
            Assert.That(stored.Select(WithoutItsId), Is.EqualTo(new[] { expected }), $"WHAT: the connection is not stored as it was entered; the answer was {answer}. WHY: creating stores it as REST does: the address cleaned, the secret sealed, the tracker's own field added. HOW: create it through the logic REST uses.");
            Assert.That(
                TheConnectionIn(TheChangedConnectionAsARead(answer, "createConnection")),
                Is.EqualTo(TheConnectionIn(await WhenOneIsAsked(Alex, stored.Length == 1 ? NumberOf(stored[0]) : NotStored))),
                "WHAT: the answer is not the connection a read gives. WHY: the form goes on with the number and the version it is answered. HOW: return the created connection.");
            Assert.That(VersionIn(answer, "createConnection"), Is.EqualTo(VersionsStored().SingleOrDefault()), "WHAT: the answer names another version than the stored one. WHY: the next save must name it or it is refused. HOW: answer the version that was stored.");
        }

        // --- Checking ---

        [TestCaseSource(nameof(OneCheckPerTracker))]
        public async Task A_check_that_succeeds_says_so_after_asking_the_tracker_with_what_was_entered_and_stores_nothing(string tracker, string method, Dictionary<string, object?>[] options, string expected)
        {
            var answer = await WhenAsked(Alex, CheckConnection, new Dictionary<string, object?>
            {
                ["connection"] = new Dictionary<string, object?> { ["tracker"] = tracker, ["signInMethod"] = method, ["options"] = options },
            });

            using var _ = Assert.EnterMultipleScope();
            Assert.That(VerdictIn(answer), Is.EqualTo("valid | Connection validated successfully. |  | "), "WHAT: the check did not say that the connection works. WHY: the form lets the admin go on only then. HOW: answer the verdict of the tracker.");
            Assert.That(string.Join("; ", TheTracker.Questions), Is.EqualTo(expected), "WHAT: another tracker was asked, or with something else. WHY: the check must try what the admin entered, at the address that will be stored. HOW: ask the connector of the tracker that was sent, with the entered options and the address cleaned.");
            Assert.That(WhatIsStored(), Is.Empty, "WHAT: the check stored a connection. WHY: checking stores nothing. HOW: only ask the tracker.");
        }

        [Test]
        public async Task A_check_the_tracker_refuses_answers_the_trackers_own_code_words_details_and_field()
        {
            TheTracker.Answers = _ => Task.FromResult(ConnectionValidationResult.Failure("jira_token_refused", "Jira did not accept the token.", "HTTP 401 from /rest/api/3/myself", "Api Token"));

            var answer = await WhenOneIsChecked(Alex, null, "jira.cloud", Site, TypedSecret);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(VerdictIn(answer), Is.EqualTo("jira_token_refused | Jira did not accept the token. | HTTP 401 from /rest/api/3/myself | Api Token"), "WHAT: the refusal of the tracker did not reach the admin as it is. WHY: only the tracker knows what is wrong, and every connector has codes of its own. HOW: hand on code, message, details and field unchanged.");
            Assert.That(WhatIsStored(), Is.Empty, "WHAT: a refused check stored a connection. WHY: checking stores nothing. HOW: only ask the tracker.");
        }

        [TestCase("", StoredSecret, TestName = "A check of a stored connection uses the stored secret when none is typed")]
        [TestCase(TypedSecret, TypedSecret, TestName = "A check of a stored connection uses the secret that is typed again")]
        public async Task A_check_of_a_stored_connection_at_its_address_uses_the_typed_secret_or_else_the_stored_one(string typed, string asked)
        {
            await GivenPayments();

            var answer = await WhenOneIsChecked(Alex, Payments, "jira.cloud", Site, typed);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(VerdictIn(answer), Does.StartWith("valid | "), "WHAT: the check failed. WHY: the form shows no stored secret, so a secret left empty means the stored one. HOW: fill it in from the stored connection.");
            Assert.That(TheTracker.Questions, Has.One.StartsWith($"#7 Jira by jira.cloud [Api Token={asked}, Jira Url=https://payments.atlassian.net, Username=alex@example.test]"), "WHAT: the tracker was not asked with the right secret. WHY: the check would be about another connection than the one a save would store. HOW: find the stored connection by its number and fill in only what was not typed.");
            Assert.That(WhatIsStored(), Is.EqualTo(new[] { PaymentsUntouched }), "WHAT: the check changed the stored connection. WHY: checking stores nothing. HOW: check a copy.");
        }

        [TestCase("jira.cloud", "secret_required | The address changed. Enter the API Token again. |  | Api Token")]
        [TestCase("jira.oauth", "sign_in_required | The address changed. Sign in again. |  | ")]
        public async Task A_check_of_a_stored_connection_at_another_address_asks_for_the_secret_or_the_sign_in_and_not_the_tracker(string method, string expected)
        {
            await GivenPayments(method);
            if (method == "jira.oauth")
            {
                await GivenASignIn(Payments, OAuthCredentialStatus.Valid, WorkItemRights.ReadAndWrite, "made-up-sign-in");
            }

            var before = (string.Join("; ", WhatIsStored()), VersionsStored().Single(), SignInsStored());

            var answer = await WhenOneIsChecked(Alex, Payments, method, AnotherSite, typedSecret: "");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(VerdictIn(answer), Is.EqualTo(expected), "WHAT: the check did not say what is needed for the new address. WHY: a stored secret belongs to the address it was entered for. HOW: compare the address with the stored one before asking.");
            Assert.That(TheTracker.Questions, Is.Empty, "WHAT: the new address was asked. WHY: it could be anyone's, and the stored secret would go there. HOW: answer before the tracker is asked.");
            Assert.That((string.Join("; ", WhatIsStored()), VersionsStored().Single(), SignInsStored()), Is.EqualTo(before), "WHAT: the refused check changed the stored connection or signed it out. WHY: only a save may do that, and nobody saved. HOW: check a copy and store nothing.");
        }

        [Test]
        public async Task A_check_of_a_stored_connection_names_a_stored_field_the_tracker_no_longer_knows()
        {
            await GivenPayments();
            TheTracker.Answers = connection => Task.FromResult(connection.AdditionalFieldDefinitions.Exists(field => field.DisplayName == "Story Points")
                ? ConnectionValidationResult.Failure("additional_fields_invalid", "Jira does not know the field Story Points.")
                : ConnectionValidationResult.Success());

            var answer = await WhenOneIsChecked(Alex, Payments, "jira.cloud", Site, typedSecret: "");

            Assert.That(VerdictIn(answer), Is.EqualTo("additional_fields_invalid | Jira does not know the field Story Points. |  | "), "WHAT: the check said nothing about the field. WHY: this form does not send the fields, so only the server can check the stored ones, as today. HOW: check the fields of the stored connection too.");
        }

        // --- Editing ---

        [Test]
        public async Task An_edit_stores_what_was_sent_and_keeps_the_secret_the_fields_and_the_mappings_nobody_sent()
        {
            var version = await GivenPayments();

            var answer = await WhenOneIsEdited(Alex, Payments, version, "Payments EU", "jira.cloud", Site, typedSecret: "", username: "sam@example.test");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(
                WhatIsStored().Single(),
                Is.EqualTo("7 Payments EU (Jira) by jira.cloud [Api Token=<made-up-secret-of-payments, sealed>, Jira Url=https://payments.atlassian.net, Username=sam@example.test] fields [Story Points, The tracker's own] mappings [1]"),
                $"WHAT: the edit is not stored as sent, or lost something; the answer was {answer}. WHY: an empty secret means the stored one, and fields and mappings are edited elsewhere. HOW: change only name, sign-in method and options.");
            Assert.That(VersionIn(answer, "editConnection"), Is.EqualTo(VersionsStored().Single()).And.Not.EqualTo(version), "WHAT: the edit did not answer the new version. WHY: the form keeps the newest version for its next save. HOW: answer the version that was stored.");
        }

        [Test]
        public async Task An_edit_to_another_address_with_the_secret_typed_again_stores_both()
        {
            var version = await GivenPayments();

            var answer = await WhenOneIsEdited(Alex, Payments, version, "Payments", "jira.cloud", $"{AnotherSite}/jira/", TypedSecret);

            Assert.That(WhatIsStored().Single(), Does.Contain("[Api Token=<made-up-secret-typed-now, sealed>, Jira Url=https://billing.atlassian.net,"), $"WHAT: the new address and secret are not stored; the answer was {answer}. WHY: the admin entered everything that is needed. HOW: store the cleaned address and seal the new secret.");
        }

        [Test]
        public async Task An_edit_to_another_address_without_its_secret_is_refused_and_changes_nothing()
        {
            var version = await GivenPayments();

            var answer = await WhenOneIsEdited(Alex, Payments, version, "Payments EU", "jira.cloud", AnotherSite, typedSecret: "");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(RefusedChangeIn(answer, "editConnection"), Is.EqualTo("SECRET_NEEDED: Enter the secret again to save this connection."), "WHAT: the save did not ask for the secret. WHY: the stored one belongs to the former address. HOW: refuse with the reason and the sentence REST answers.");
            Assert.That(WhatIsStored(), Is.EqualTo(new[] { PaymentsUntouched }), "WHAT: a refused save changed the connection. WHY: refused means nothing is stored. HOW: judge the address before storing.");
            Assert.That(VersionsStored(), Is.EqualTo(new[] { version }), "WHAT: a refused save gave the connection a new version. WHY: the next save of the open form would be refused as out of date. HOW: write nothing.");
        }

        [Test]
        public async Task An_edit_to_another_address_of_a_connection_that_signs_in_is_stored_and_signs_it_out()
        {
            var version = await GivenPayments("jira.oauth");
            await GivenASignIn(Payments, OAuthCredentialStatus.Valid, WorkItemRights.ReadAndWrite, "made-up-sign-in");

            var answer = await WhenOneIsEdited(Alex, Payments, version, "Payments", "jira.oauth", AnotherSite, typedSecret: "");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(WhatIsStored().Single(), Does.Contain($"Jira Url={AnotherSite}"), $"WHAT: the new address is not stored; the answer was {answer}. WHY: nothing can be typed for a sign-in, so the save goes through. HOW: store it.");
            Assert.That(SignInsStored(), Is.Zero, "WHAT: the former sign-in is still stored. WHY: it would be used at the new address. HOW: remove it in the same save.");
        }

        [TestCase(WhenSomeoneElseSaves.BeforeTheSaveArrives)]
        [TestCase(WhenSomeoneElseSaves.WhileTheSaveIsStored)]
        public async Task An_edit_after_someone_else_saved_is_refused_and_leaves_their_change(WhenSomeoneElseSaves when)
        {
            var version = await GivenPayments();
            if (when == WhenSomeoneElseSaves.BeforeTheSaveArrives)
            {
                await AnotherAdmin.SavesNow(TheHarness);
            }
            else
            {
                SomeoneElse.SavesDuringTheNextSave();
            }

            var answer = await WhenOneIsEdited(Alex, Payments, version, "Payments EU", "jira.cloud", Site, TypedSecret);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(RefusedChangeIn(answer, "editConnection"), Does.StartWith("CHANGED_MEANWHILE"), "WHAT: the save was not refused as out of date. WHY: the admin has not seen the other change. HOW: compare the version, before the save and when it is written.");
            Assert.That(WhatIsStored(), Is.EqualTo(new[] { PaymentsUntouched.Replace("7 Payments", $"7 {AnotherAdmin.NameTheyGave}", StringComparison.Ordinal) }), "WHAT: the other person's change is not what is stored. WHY: their save came first. HOW: store nothing of the refused one.");
        }

        [TestCase("version")]
        [TestCase("options")]
        public async Task An_edit_that_leaves_out_its_version_or_its_options_is_no_valid_request(string leftOut)
        {
            var version = await GivenPayments();
            var edit = AnEdit(version, "Payments EU", "jira.cloud", Site, "", "alex@example.test");
            edit.Remove(leftOut);

            var answer = await WhenAsked(Alex, EditConnection, new Dictionary<string, object?> { ["id"] = Payments, ["edit"] = edit });

            using var _ = Assert.EnterMultipleScope();
            Assert.That(answer, Does.Contain($"`{leftOut}`"), "WHAT: the answer does not name what is missing. WHY: left out it could mean 'keep' or 'remove', and a save without a version overwrites others. HOW: require it in the input.");
            Assert.That(WhatIsStored(), Is.EqualTo(new[] { PaymentsUntouched }), "WHAT: the incomplete save changed the connection. WHY: it is no valid request. HOW: store nothing.");
        }

        [Test]
        public async Task A_new_name_sent_without_the_options_is_refused_and_keeps_the_folder_of_the_connection()
        {
            await GivenConnections(AConnection(Payments, "Backlog", WorkTrackingSystems.KanbanAsCode, AuthenticationMethodKeys.KanbanAsCodeFolder, Plain(CardRepositoryOptionNames.Folder, "/storage/repos/backlog")));
            using var scope = TheHarness.NewScope();

            var outcome = await scope.ServiceProvider.GetRequiredService<ConnectionChanges>()
                .Edit(new ConnectionEdit(Payments, "Backlog EU", AuthenticationMethodKeys.KanbanAsCodeFolder, Options: null, Version: null));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.TypeOf<ConnectionChangeOutcome.NotAccepted.OptionsLeftOut>(), "WHAT: the edit was not refused. WHY: an edit that does not mention the options says nothing about the folder, and may not remove it. HOW: name the folder as the address of its way in.");
            Assert.That(WhatIsStored().Single(), Does.Contain("Backlog (").And.Contains("Folder=/storage/repos/backlog"), "WHAT: the refused edit changed the connection. WHY: without its folder the connection reads nothing. HOW: store nothing.");
        }

        // --- Who may, and what exists ---

        [TestCase(WhatIsAsked.Check)]
        [TestCase(WhatIsAsked.Create)]
        [TestCase(WhatIsAsked.Edit)]
        public async Task Someone_who_only_administers_a_unit_is_refused_alike_for_a_stored_and_a_missing_connection_and_nothing_happens(WhatIsAsked what)
        {
            var version = await GivenPayments();
            await GivenInesMayChange(await GivenAUnitOn(Payments, level: 1, number: 3));

            var stored = await WhenItIsAsked(what, Ines, Payments, version);
            var missing = await WhenItIsAsked(what, Ines, NotStored, version);

            using var _ = Assert.EnterMultipleScope();
            Assert.That((RefusalIn(stored), RefusalIn(missing)), Is.EqualTo(("not-allowed", "not-allowed")), "WHAT: the two were not refused in the same way. WHY: only a System Admin sets up connections, and nobody else may find out which exist. HOW: ask for the right before looking for the connection.");
            Assert.That(TheTracker.Questions, Is.Empty, "WHAT: a tracker was asked for someone who is not allowed to. WHY: nothing may leave the server for them. HOW: ask for the right first.");
            Assert.That(WhatIsStored(), Is.EqualTo(new[] { PaymentsUntouched }), "WHAT: the stored connections changed. WHY: the request was refused. HOW: ask for the right first.");
        }

        [TestCase(WhatIsAsked.Check)]
        [TestCase(WhatIsAsked.Edit)]
        public async Task A_connection_that_does_not_exist_is_named_as_not_found_and_nothing_happens(WhatIsAsked what)
        {
            var version = await GivenPayments();

            var answer = await WhenItIsAsked(what, Alex, NotStored, version);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(RefusalIn(answer), Is.EqualTo("not-found"), "WHAT: the answer does not say that the connection is missing. WHY: someone may have deleted it while the form was open. HOW: answer not-found, as a read does.");
            Assert.That(TheTracker.Questions, Is.Empty, "WHAT: a tracker was asked about a connection that is gone. WHY: there is nothing to check. HOW: look for it first.");
            Assert.That(WhatIsStored(), Is.EqualTo(new[] { PaymentsUntouched }), "WHAT: the stored connections changed. WHY: nothing was found to change. HOW: store nothing.");
        }

        // --- Secrets ---

        [TestCase(HowTheSecretTravels.ACheckTheTrackerRefuses, "jira_token_refused")]
        [TestCase(HowTheSecretTravels.ACheckTheTrackerBreaksOff, "Unexpected Execution Error")]
        [TestCase(HowTheSecretTravels.ACheckThatIsNotWellFormed, "`isSecret`")]
        [TestCase(HowTheSecretTravels.ACreatedConnection, "\"connection\":{")]
        [TestCase(HowTheSecretTravels.AnEditRefusedForItsNewAddress, "SECRET_NEEDED")]
        public async Task A_secret_is_in_no_answer_no_error_and_no_line_of_the_log(HowTheSecretTravels how, string whatTheAnswerHolds)
        {
            var version = await GivenPayments();

            var answer = how switch
            {
                HowTheSecretTravels.ACheckTheTrackerRefuses => await WhenTheTrackerAnswers(() => Task.FromResult(ConnectionValidationResult.Failure("jira_token_refused", "Jira did not accept the token."))),
                HowTheSecretTravels.ACheckTheTrackerBreaksOff => await WhenTheTrackerAnswers(() => Task.FromException<ConnectionValidationResult>(new HttpRequestException("The tracker hung up."))),
                HowTheSecretTravels.ACheckThatIsNotWellFormed => await WhenACheckLeavesOutThatAnOptionIsSecret(),
                HowTheSecretTravels.ACreatedConnection => await WhenOneIsCreated(Alex, "JIRA", "jira.cloud", OptionsAt(Site, TypedSecret, "alex@example.test")),
                _ => await WhenOneIsEdited(Alex, Payments, version, "Payments", "jira.cloud", AnotherSite, typedSecret: ""),
            };

            using var _ = Assert.EnterMultipleScope();
            Assert.That(answer, Does.Contain(whatTheAnswerHolds), "WHAT: the request did not get where the secret could leak. WHY: this scenario says something only then. HOW: answer the request as the other scenarios ask.");
            Assert.That(answer, Does.Not.Contain(TypedSecret).And.Not.Contain(StoredSecret).And.Not.Contain(Sealed(TypedSecret)).And.Not.Contain(Sealed(StoredSecret)), "WHAT: the answer holds a secret. WHY: a secret that was entered is never shown again. HOW: leave it out of answers and errors.");
            Assert.That(EverythingLogged, Is.Not.Empty.And.None.Contains(TypedSecret).And.None.Contains(StoredSecret), "WHAT: the log holds a secret. WHY: more people read logs than may see secrets. HOW: log the name of the operation, never what was sent with it.");
        }

        // --- Steps of these scenarios ---

        /// <summary>Stores the connection the scenarios are about and says its version.</summary>
        private async Task<string> GivenPayments(string method = "jira.cloud")
        {
            WorkTrackingSystemConnectionOption[] credentials = method == "jira.oauth"
                ? [Plain(OAuthWorkTrackingOptionNames.ClientId, "made-up-client"), Secret(OAuthWorkTrackingOptionNames.ClientSecret, Sealed(StoredSecret))]
                : [Plain(JiraWorkTrackingOptionNames.Username, "alex@example.test"), Secret(JiraWorkTrackingOptionNames.ApiToken, Sealed(StoredSecret))];
            var connection = AConnection(Payments, "Payments", WorkTrackingSystems.Jira, method, [Plain(JiraWorkTrackingOptionNames.Url, Site), .. credentials]);
            var field = new AdditionalFieldDefinition { DisplayName = "Story Points", Reference = "customfield_10016" };
            connection.AdditionalFieldDefinitions.AddRange([field, TrackerWithMadeUpAnswers.ItsOwnField()]);
            connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition { ValueSource = WriteBackValueSource.WorkItemAgeCycleTime, AppliesTo = WriteBackAppliesTo.Team, AdditionalFieldDefinition = field });
            await GivenConnections(connection);
            return VersionsStored().Single();
        }

        private Task<string> WhenOneIsChecked(ClaimsPrincipal who, int? stored, string method, string address, string typedSecret)
        {
            var connection = new Dictionary<string, object?>
            {
                ["tracker"] = "JIRA",
                ["signInMethod"] = method,
                ["options"] = OptionsFor(method, address, typedSecret, "alex@example.test"),
            };
            if (stored is not null)
            {
                connection["id"] = stored;
            }

            return WhenAsked(who, CheckConnection, new Dictionary<string, object?> { ["connection"] = connection });
        }

        private Task<string> WhenOneIsCreated(ClaimsPrincipal who, string tracker, string method, Dictionary<string, object?>[] options)
            => WhenAsked(who, CreateConnection, new Dictionary<string, object?>
            {
                ["connection"] = new Dictionary<string, object?> { ["name"] = "Checkout", ["tracker"] = tracker, ["signInMethod"] = method, ["options"] = options },
            });

        private Task<string> WhenOneIsEdited(ClaimsPrincipal who, int id, string version, string name, string method, string address, string typedSecret, string username = "alex@example.test")
            => WhenAsked(who, EditConnection, new Dictionary<string, object?> { ["id"] = id, ["edit"] = AnEdit(version, name, method, address, typedSecret, username) });

        private Task<string> WhenItIsAsked(WhatIsAsked what, ClaimsPrincipal who, int id, string version) => what switch
        {
            WhatIsAsked.Check => WhenOneIsChecked(who, id, "jira.cloud", Site, TypedSecret),
            WhatIsAsked.Create => WhenOneIsCreated(who, "JIRA", "jira.cloud", OptionsAt(Site, TypedSecret, "alex@example.test")),
            _ => WhenOneIsEdited(who, id, version, "Payments EU", "jira.cloud", Site, TypedSecret),
        };

        private Task<string> WhenTheTrackerAnswers(Func<Task<ConnectionValidationResult>> answer)
        {
            TheTracker.Answers = _ => answer();
            return WhenOneIsChecked(Alex, Payments, "jira.cloud", Site, TypedSecret);
        }

        private Task<string> WhenACheckLeavesOutThatAnOptionIsSecret()
        {
            var secret = SentSecret(JiraWorkTrackingOptionNames.ApiToken, TypedSecret);
            secret.Remove("isSecret");
            return WhenAsked(Alex, CheckConnection, new Dictionary<string, object?>
            {
                ["connection"] = new Dictionary<string, object?> { ["tracker"] = "JIRA", ["signInMethod"] = "jira.cloud", ["options"] = new[] { secret } },
            });
        }

        private static Dictionary<string, object?> AnEdit(string version, string name, string method, string address, string typedSecret, string username) => new()
        {
            ["name"] = name,
            ["signInMethod"] = method,
            ["options"] = OptionsFor(method, address, typedSecret, username),
            ["version"] = version,
        };

        private static Dictionary<string, object?>[] OptionsFor(string method, string address, string typedSecret, string username)
            => method == "jira.oauth"
                ? [Sent(JiraWorkTrackingOptionNames.Url, address), Sent(OAuthWorkTrackingOptionNames.ClientId, "made-up-client"), SentSecret(OAuthWorkTrackingOptionNames.ClientSecret, typedSecret)]
                : OptionsAt(address, typedSecret, username);

        // --- Reading the trackers ---

        private static string[] TrackersIn(string answer)
            => JsonNode.Parse(answer)?["data"]?["trackers"] is JsonArray listed ? [.. listed.Select(one => LineOf(one!))] : [answer];

        private static string LineOf(JsonNode one)
            => TrackerLine(
                one["name"]!.GetValue<string>(),
                one["tracker"]!.GetValue<string>(),
                one["highestPlace"]?.GetValue<int>(),
                one["signInMethods"]!.AsArray().Select(method => MethodLine(
                    method!["key"]!.GetValue<string>(),
                    method["displayName"]!.GetValue<string>(),
                    method["isPremium"]!.GetValue<bool>(),
                    method["options"]!.AsArray().Select(option => EntryLine(
                        option!["key"]!.GetValue<string>(),
                        option["displayName"]!.GetValue<string>(),
                        option["isSecret"]!.GetValue<bool>(),
                        option["isOptional"]!.GetValue<bool>(),
                        option["isAddress"]!.GetValue<bool>())))),
                one["options"]!.AsArray().Select(option => FirstValueLine(
                    option!["key"]!.GetValue<string>(),
                    option["value"]?.GetValue<string>(),
                    option["isSecret"]!.GetValue<bool>(),
                    option["isOptional"]!.GetValue<bool>())));

        private string[] WhatRestOffers()
        {
            using var scope = TheHarness.NewScope();
            var answer = ActivatorUtilities.CreateInstance<WorkTrackingSystemConnectionsController>(scope.ServiceProvider).GetSupportedWorkTrackingSystemConnections();
            var offered = (IEnumerable<WorkTrackingSystemConnectionDto>)((OkObjectResult)answer.Result!).Value!;
            return [.. offered.Select(one => TrackerLine(
                one.Name,
                $"{one.WorkTrackingSystem}",
                one.HighestFillablePlace,
                one.AvailableAuthenticationMethods.Select(method => MethodLine(
                    method.Key,
                    method.DisplayName,
                    method.IsPremium,
                    method.Options.Select(option => EntryLine(option.Key, option.DisplayName, option.IsSecret, option.IsOptional, option.IsAddress)))),
                one.Options.Select(option => FirstValueLine(option.Key, option.Value, option.IsSecret, option.IsOptional))))];
        }

        private static string TrackerLine(string name, string tracker, int? highestPlace, IEnumerable<string> methods, IEnumerable<string> options)
            => $"{name} ({tracker.Replace("_", "", StringComparison.Ordinal).ToLowerInvariant()}, up to {(highestPlace is null ? "any" : $"{highestPlace}")}): {string.Join("; ", methods)} with [{string.Join(", ", options)}]";

        private static string MethodLine(string key, string name, bool premium, IEnumerable<string> entries)
            => $"{key} '{name}'{(premium ? " premium" : "")} [{string.Join(", ", entries)}]";

        private static string EntryLine(string key, string name, bool secret, bool optional, bool address)
            => $"{key} '{name}'{(secret ? " secret" : "")}{(optional ? " optional" : "")}{(address ? " address" : "")}";

        private static string FirstValueLine(string key, string? value, bool secret, bool optional)
            => $"{key}{(optional ? "?" : "")}={value}{(secret ? "<secret>" : "")}";

        private static string WithoutItsId(string stored) => stored[(stored.IndexOf(' ', StringComparison.Ordinal) + 1)..];

        private static int NumberOf(string stored) => int.Parse(stored.Split(' ')[0], CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The connections of the port tests with a tracker whose answers a scenario makes up, secrets that visibly change when they
    /// are sealed, and a second person who may save in between.
    /// </summary>
    public abstract class ConnectionsWithAStandInTracker : ConnectionsAtThePortTest
    {
        protected const string CheckConnection =
            "mutation CheckConnection($connection: ConnectionToCheck!) { checkConnection(connection: $connection) { code message technicalDetails field } }";

        protected const string CreateConnection =
            $"mutation CreateConnection($connection: NewConnection!) {{ createConnection(connection: $connection) {{ {ConnectionOrRefusal} }} }}";

        protected const string EditConnection =
            $"mutation EditConnection($id: Int!, $edit: ConnectionEdit!) {{ editConnection(id: $id, edit: $edit) {{ {ConnectionOrRefusal} }} }}";

        private const string ConnectionOrRefusal =
            "connection { id name tracker version highestPlace signIn { method needsReconnect grantedRights needsConsent } options { key value isOptional secretState } usedBy { leafUnits upperUnits } } refusal { reason message }";

        private const string Seal = "sealed-";

        private IServiceCollection? registrations;

        private protected TrackerWithMadeUpAnswers TheTracker { get; private set; } = new();

        private protected AnotherAdmin SomeoneElse { get; private set; } = new();

        // --- Given ---

        protected Task GivenConnectionsCanBeChanged(Action<IServiceCollection>? standIns = null, Action<IRequestExecutorBuilder>? moreSchema = null)
        {
            TheTracker = new TrackerWithMadeUpAnswers();
            SomeoneElse = new AnotherAdmin();
            return GivenAccessRulesAreOn(
                services =>
                {
                    registrations = services;
                    services.AddTrackerIntegration(new ConfigurationBuilder().Build());
                    services.AddOrganisationSetup();
                    services.AddSingleton<ICryptoService, VisiblySealed>();
                    services.AddSingleton<IWorkTrackingConnectorFactory>(TheTracker);
                    KeepEveryLineLogged(services);
                    services.ConfigureDbContext<LighthouseAppContext>(options => options.AddInterceptors(SomeoneElse));
                    standIns?.Invoke(services);
                },
                moreSchema);
        }

        protected static string Sealed(string secret) => Seal + Convert.ToBase64String(Encoding.UTF8.GetBytes(secret));

        // --- What the app sends ---

        protected static Dictionary<string, object?> Sent(string key, string value, bool optional = false)
            => new() { ["key"] = key, ["value"] = value, ["isSecret"] = false, ["isOptional"] = optional };

        protected static Dictionary<string, object?> SentSecret(string key, string value)
            => new() { ["key"] = key, ["value"] = value, ["isSecret"] = true, ["isOptional"] = false };

        protected static Dictionary<string, object?>[] OptionsAt(string address, string typedSecret, string username)
            => [Sent(JiraWorkTrackingOptionNames.Url, address), Sent(JiraWorkTrackingOptionNames.Username, username), SentSecret(JiraWorkTrackingOptionNames.ApiToken, typedSecret)];

        // --- When ---

        /// <summary>The caller leaves at the given moment, before the answer is there. Says whether the request then ended by itself.</summary>
        protected async Task<bool> WhenTheCallerLeaves(ClaimsPrincipal who, string query, IReadOnlyDictionary<string, object?> variables, Task moment, TimeSpan patience)
        {
            await using var services = registrations!.BuildServiceProvider();
            await using var scope = services.CreateAsyncScope();
            using var leaving = new CancellationTokenSource();
            var executor = await services.GetRequiredService<IRequestExecutorProvider>().GetExecutorAsync();
            var request = OperationRequestBuilder.New().SetDocument(query).SetUser(who).SetServices(scope.ServiceProvider).SetVariableValues(variables).Build();
            var asked = executor.ExecuteAsync(request, leaving.Token);
            await Task.WhenAny(asked, moment).WaitAsync(patience);

            await leaving.CancelAsync();
            var ended = await EndsWithin(asked, patience);
            TheTracker.LetGo();
            await Task.WhenAny(asked);
            return ended;
        }

        /// <summary>Asks the named operation of a request that may hold several.</summary>
        protected async Task<string> WhenTheOperationIsAsked(ClaimsPrincipal who, string request, string operation)
        {
            await using var services = registrations!.BuildServiceProvider();
            await using var scope = services.CreateAsyncScope();
            var executor = await services.GetRequiredService<IRequestExecutorProvider>().GetExecutorAsync();
            await using var result = await executor.ExecuteAsync(OperationRequestBuilder.New().SetDocument(request).SetOperationName(operation).SetUser(who).SetServices(scope.ServiceProvider).Build());
            using var text = new MemoryStream();
            var writer = PipeWriter.Create(text, new StreamPipeWriterOptions(leaveOpen: true));
            await new JsonResultFormatter().FormatAsync(result, writer, ExecutionResultFormatFlags.None, CancellationToken.None);
            await writer.CompleteAsync();
            return Encoding.UTF8.GetString(text.ToArray());
        }

        protected static async Task<bool> EndsWithin(Task asked, TimeSpan patience)
        {
            await asked.WaitAsync(patience).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            return asked.IsCompleted;
        }

        // --- Reading the answer ---

        /// <summary>Code, message, details and field of a check, or the whole answer when it holds no verdict.</summary>
        protected static string VerdictIn(string answer)
            => JsonNode.Parse(answer)?["data"]?["checkConnection"] is JsonObject verdict
                ? $"{verdict["code"]} | {verdict["message"]} | {verdict["technicalDetails"]} | {verdict["field"]}"
                : answer;

        /// <summary>Reason and sentence of a refused change, or the whole answer when it was not refused or also names a connection.</summary>
        protected static string RefusedChangeIn(string answer, string change)
            => JsonNode.Parse(answer)?["data"]?[change] is JsonObject changed && changed["refusal"] is JsonObject refusal && changed["connection"] is null
                ? $"{refusal["reason"]}: {refusal["message"]}"
                : answer;

        protected static string VersionIn(string answer, string change)
            => JsonNode.Parse(answer)?["data"]?[change]?["connection"]?["version"]?.GetValue<string>() ?? "no version answered";

        protected static string TheChangedConnectionAsARead(string answer, string change)
            => JsonNode.Parse(answer)?["data"]?[change]?["connection"] is JsonObject connection
                ? new JsonObject { ["data"] = new JsonObject { ["connection"] = connection.DeepClone() } }.ToJsonString()
                : answer;

        // --- What is stored ---

        protected string[] WhatIsStored()
            => Read(context => context.Set<WorkTrackingSystemConnection>().AsNoTracking()
                .Include(one => one.Options)
                .Include(one => one.AdditionalFieldDefinitions)
                .Include(one => one.WriteBackMappingDefinitions)
                .OrderBy(one => one.Id)
                .AsEnumerable()
                .Select(StoredLine)
                .ToArray());

        protected string[] VersionsStored()
            => Read(context => context.Set<WorkTrackingSystemConnection>().AsNoTracking().OrderBy(one => one.Id).AsEnumerable().Select(one => $"{one.ConcurrencyToken}").ToArray());

        protected int SignInsStored() => Read(context => context.Set<OAuthCredential>().Count());

        // --- Behind the steps ---

        private T Read<T>(Func<LighthouseAppContext, T> read)
        {
            using var scope = TheHarness.NewScope();
            return read(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }

        private static string StoredLine(WorkTrackingSystemConnection one)
            => $"{one.Id} {one.Name} ({one.WorkTrackingSystem}) by {one.AuthenticationMethodKey} [{InOrder(one.Options.Select(StoredOption))}] fields [{InOrder(one.AdditionalFieldDefinitions.Select(field => field.DisplayName))}] mappings [{one.WriteBackMappingDefinitions.Count}]";

        private static string StoredOption(WorkTrackingSystemConnectionOption option)
        {
            var value = option.IsSecret ? $"<{Opened(option.Value)}, {(IsSealed(option.Value) ? "sealed" : "readable by anyone")}>" : option.Value;
            return $"{option.Key}{(option.IsOptional ? "?" : "")}={value}";
        }

        private static string InOrder(IEnumerable<string> texts) => string.Join(", ", texts.Order(StringComparer.Ordinal));

        private static bool IsSealed(string stored) => stored.StartsWith(Seal, StringComparison.Ordinal);

        private static string Opened(string stored) => IsSealed(stored) ? Encoding.UTF8.GetString(Convert.FromBase64String(stored[Seal.Length..])) : stored;

        /// <summary>Changes a text when it seals it, so a secret stored as it was typed can be told from a sealed one.</summary>
        private sealed class VisiblySealed : ICryptoService
        {
            public string Encrypt(string plainText) => Sealed(plainText);

            public string Encrypt(string plainText, EncryptionKey key) => Sealed(plainText);

            public string Decrypt(string cipherText) => Opened(cipherText);

            public SecretReadResult Read(string storedValue)
                => IsSealed(storedValue)
                    ? new SecretReadResult(SecretState.Envelope, Opened(storedValue), "the-key-in-use")
                    : new SecretReadResult(SecretState.LegacyPlaintext, storedValue, null);
        }

        /// <summary>Stands in for every tracker: keeps what it was asked with, secrets opened, and answers what the scenario says.</summary>
        private protected sealed class TrackerWithMadeUpAnswers : IWorkTrackingConnectorFactory
        {
            private readonly ConcurrentQueue<string> questions = [];

            private readonly TaskCompletionSource asked = new(TaskCreationOptions.RunContinuationsAsynchronously);

            private readonly TaskCompletionSource<ConnectionValidationResult> late = new(TaskCreationOptions.RunContinuationsAsynchronously);

            public Func<WorkTrackingSystemConnection, Task<ConnectionValidationResult>> Answers { get; set; } = _ => Task.FromResult(ConnectionValidationResult.Success());

            public IReadOnlyCollection<string> Questions => questions;

            /// <summary>Done once the tracker was asked for the first time.</summary>
            public Task WasAsked => asked.Task;

            public static AdditionalFieldDefinition ItsOwnField() => new() { DisplayName = "The tracker's own", Reference = "own", IsPredefined = true };

            /// <summary>From now on the tracker answers only when it is let go.</summary>
            public void TakesItsTime() => Answers = _ => late.Task;

            public void LetGo() => late.TrySetResult(ConnectionValidationResult.Success());

            public IWorkTrackingConnector GetWorkTrackingConnector(WorkTrackingSystems workTrackingSystem) => new ConnectorOf(workTrackingSystem, this);

            private Task<ConnectionValidationResult> Ask(WorkTrackingSystems tracker, WorkTrackingSystemConnection connection)
            {
                questions.Enqueue($"#{connection.Id} {connection.WorkTrackingSystem}{(tracker == connection.WorkTrackingSystem ? "" : $" at the connector of {tracker}")} by {connection.AuthenticationMethodKey} [{InOrder(connection.Options.Select(option => $"{option.Key}={Opened(option.Value)}"))}] fields [{InOrder(connection.AdditionalFieldDefinitions.Select(field => field.DisplayName))}]");
                asked.TrySetResult();
                return Answers(connection);
            }

            private sealed class ConnectorOf(WorkTrackingSystems tracker, TrackerWithMadeUpAnswers answers) : IWorkTrackingConnector
            {
                public Task<ConnectionValidationResult> ValidateConnection(WorkTrackingSystemConnection connection) => answers.Ask(tracker, connection);

                public bool SupportsTransitionHistory(WorkTrackingSystemConnection connection) => false;

                public IReadOnlyList<AdditionalFieldDefinition> GetPredefinedAdditionalFields(WorkTrackingSystemConnection connection) => [ItsOwnField()];

                public Task<IEnumerable<WorkItem>> GetWorkItemsForTeam(TeamOnItsConnection team, CancellationToken cancellationToken)
                    => throw new NotSupportedException("No scenario fetches work items.");

                public Task<ConnectionValidationResult> ValidateTeamSettings(TeamOnItsConnection team)
                    => throw new NotSupportedException("No scenario checks a unit.");

                public Task<ConnectionValidationResult> ValidatePortfolioSettings(PortfolioOnItsConnection portfolio)
                    => throw new NotSupportedException("No scenario checks a unit.");
            }
        }

        /// <summary>Renames the stored connections, either right away or in the moment before another save is written.</summary>
        private protected sealed class AnotherAdmin : SaveChangesInterceptor
        {
            public const string NameTheyGave = "Payments renamed by Sam";

            private int waiting;

            public static async Task SavesNow(ServicePortHarness harness)
            {
                using var scope = harness.NewScope();
                await Rename(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
            }

            public void SavesDuringTheNextSave() => Interlocked.Exchange(ref waiting, 1);

            public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
            {
                if (eventData.Context is { } context
                    && context.ChangeTracker.Entries<WorkTrackingSystemConnection>().Any(entry => entry.State == EntityState.Modified)
                    && Interlocked.Exchange(ref waiting, 0) == 1)
                {
                    await Rename(context);
                }

                return result;
            }

            private static Task<int> Rename(DbContext context)
                => context.Set<WorkTrackingSystemConnection>().ExecuteUpdateAsync(change => change
                    .SetProperty(one => one.Name, NameTheyGave)
                    .SetProperty(one => one.ConcurrencyToken, Guid.NewGuid()));
        }
    }
}
