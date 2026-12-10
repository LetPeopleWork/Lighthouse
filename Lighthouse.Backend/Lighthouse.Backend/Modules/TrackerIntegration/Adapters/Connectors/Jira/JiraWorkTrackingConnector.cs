using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Dependencies;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain;
using Lighthouse.Backend.Models.DeliverySources;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Models.Validation;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lighthouse.Backend.Extensions;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira
{
    public class JiraWorkTrackingConnector(
        IIssueFactory issueFactory,
        ILogger<JiraWorkTrackingConnector> logger,
        IWorkTrackingAuthStrategyFactory authStrategyFactory,
        Backend.Cache.Cache<string, object> processWideCache,
        IDescriptionBlockMerger forecastBlockRenderer,
        TimeProvider timeProvider,
        HttpMessageHandler? httpMessageHandlerForTesting = null)
        : IJiraWorkTrackingConnector
    {
        private readonly HttpMessageHandler? _httpMessageHandlerForTesting = httpMessageHandlerForTesting;

        private static readonly ConcurrentDictionary<int, ConcurrentDictionary<string, string>> FieldNames = new();

        private const string DefaultFlaggedFieldReference = "customfield_10001";

        private const string BoardsEndpoint = "rest/agile/latest/board";

        private const string InvalidUrlCode = "invalid_url";

        private const string LinkTypesProperty = "issueLinkTypes";

        private const string InwardLabelProperty = "inward";

        private const string OutwardLabelProperty = "outward";

        private const string AllFields = "*all";

        private const string OrderByKeyword = "ORDER BY";

        // Phase 1 reads identity and the change stamp and nothing else - the changelog alone is the bulk of an issue.
        private const string SweepFields = "key,updated";

        /// <summary>
        /// Both deployments are searched with the parameters in a json body, which is the only way to ask for a
        /// query longer than a request line holds: Data Center's bundled Tomcat refuses a request line over 8 KB
        /// with a bare 400, and Jira Cloud answers 414. The two bodies still differ in shape. Data Center reads
        /// expand as a list and Cloud reads it as one comma-joined string, and Cloud is paged by token where
        /// Data Center is paged by offset.
        /// </summary>
        private static readonly string DataCenterSearchPath = JiraRestRoutes.For(JiraDeployment.DataCenter).Search;

        private static readonly string CloudSearchPath = JiraRestRoutes.For(JiraDeployment.Cloud).Search;

        private static readonly string[] TheChangelogAsWell = ["changelog"];

        private const string CloudChangelogExpansion = "changelog";

        // A first page has no token and a sweep wants no expansion. Leaving both out of the body, rather than
        // sending null, is what Cloud accepts on every page.
        private static readonly JsonSerializerOptions CloudSearchBodyOptions =
            new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

        private const int MaxCloudSearchPages = 100;

        private const int ReferenceIdsPerQuery = 200;

        private const string DeploymentNotKnownYet =
            "Lighthouse has not reached this Jira instance yet, so it does not know which kind of Jira it is.";

        private static readonly SocketsHttpHandler SharedHandler = new()
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(10),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
            MaxConnectionsPerServer = 100,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            EnableMultipleHttp2Connections = true,
            KeepAlivePingPolicy = HttpKeepAlivePingPolicy.Always,
            KeepAlivePingDelay = TimeSpan.FromSeconds(30),
            KeepAlivePingTimeout = TimeSpan.FromSeconds(10)
        };

        private static readonly ConcurrentDictionary<string, HttpClient> ClientCache = new();
        private static readonly ConcurrentDictionary<string, JiraDeployment> DeploymentCache = new();
        private static readonly ConcurrentDictionary<string, string> CloudIdCache = new();

        /// <summary>
        /// What this connection answered about its issue link types, and whether the credential behind that
        /// answer was accepted. Both are kept for as long as this connector lives, which is one refresh -
        /// it is built per scope and a refresh is a scope - and neither may outlive that: an administrator
        /// who renames a link type to make the override match it has no way to know something remembered
        /// the old name, and no way to clear it.
        /// </summary>
        private readonly ConcurrentDictionary<int, IssueLinkTypeListing> linkTypesReadThisRefresh = new();

        private readonly ConcurrentDictionary<int, bool> connectionsWhoseCredentialWasAccepted = new();

        /// <summary>
        /// The status and issue type lists each connection has answered this refresh, and which connections
        /// have already had a list read a second time. They are kept per connection because one connector
        /// can serve several Jira instances, and the same id (10001, say) names different things on each.
        /// </summary>
        private readonly ConcurrentDictionary<int, JiraOriginalNames> statusNamesReadThisRefresh = new();

        private readonly ConcurrentDictionary<int, JiraOriginalNames> issueTypeNamesReadThisRefresh = new();

        private readonly ConcurrentDictionary<int, bool> connectionsWhoseStatusListWasReadAgain = new();

        private readonly ConcurrentDictionary<int, bool> connectionsWhoseIssueTypeListWasReadAgain = new();

        /// <summary>
        /// The Portfolios already told this refresh that their Dependency Field names a phrase several link
        /// types share. A refresh reads a Portfolio's Features in more than one download, and the same
        /// sentence once per download would only bury it.
        /// </summary>
        private readonly ConcurrentDictionary<int, bool> portfoliosToldTheirDependencyFieldIsShared = new();

        public bool SupportsTransitionHistory(WorkTrackingSystemConnection connection) => true;

        /// <summary>
        /// Yes for any instance Lighthouse has already reached, because the sweep needs to know which kind of
        /// Jira it is talking to - Cloud and Data Center page their search results in completely different ways.
        /// This cannot block on a round trip to go and find out, so an instance never reached answers no, and
        /// that cycle downloads everything instead. Slower, but never wrong.
        /// </summary>
        public bool SupportsIncrementalSync(WorkTrackingSystemConnection connection)
            => SearchTransportOf(connection) is not JiraDeployment.Unknown;

        /// <summary>
        /// Phase 1 of the two-phase fetch: the very query <see cref="GetWorkItemsForTeam(Team)"/> issues,
        /// narrowed to identity plus the change stamp. Removal is "stored minus swept", so reporting a
        /// half-walked query would delete whatever the missing pages held - a rejected page throws instead,
        /// and the caller falls back to the whole query.
        /// </summary>
        public Task<IReadOnlyList<RemoteRecordStamp>> SweepWorkItemsForTeam(TeamOnItsConnection team, CancellationToken cancellationToken)
            => SweepIdentities(team, [PrepareQuery(team.Team)], $"Team {team.Team.Name}", cancellationToken);

        /// <summary>
        /// The one sweep every caller goes through: walk each query in full, keep identity and the change stamp,
        /// and refuse to answer at all when a page was rejected - a half-walked query reported as whole puts every
        /// record on the missing pages into "stored minus swept", which deletes them.
        ///
        /// The two deployments page their search results differently and neither endpoint exists on the other,
        /// so the transport has to be settled before the first request goes out.
        /// </summary>
        private async Task<IReadOnlyList<RemoteRecordStamp>> SweepIdentities(
            UnitOnItsConnection owner, IEnumerable<string> sweepQueries, string sweptDescription, CancellationToken cancellationToken)
        {
            var connection = owner.Connection;
            var transport = SearchTransportOf(connection);

            if (transport is JiraDeployment.Unknown)
            {
                throw new NotSupportedException(DeploymentNotKnownYet);
            }

            var client = await GetJiraRestClientAsync(connection);
            var pageLimit = ResolveIssuesPerRequest(connection);
            var stamps = new List<RemoteRecordStamp>();

            foreach (var sweepQuery in sweepQueries)
            {
                var rejection = await WalkSweep(client, transport, sweepQuery, pageLimit, CollectStamp, cancellationToken);

                if (rejection is not null)
                {
                    LogTheRefusal(sweepQuery, rejection);
                    throw new InvalidOperationException($"Jira rejected a page of the identity sweep for {sweptDescription}.");
                }
            }

            return stamps;

            Task CollectStamp(JsonElement jsonIssue)
            {
                stamps.Add(ReadStamp(jsonIssue));
                return Task.CompletedTask;
            }
        }

        /// <summary>
        /// Parsed exactly the way <see cref="IssueFactory"/> parses it, because the swept stamp is compared
        /// against the stored one record by record, with nothing else in between - a second reading of the
        /// same string would report every record as moved, forever. A record with no readable stamp still
        /// belongs in the sweep: leaving it out would put it in "stored minus swept" and delete it, where an
        /// unmatchable stamp merely re-downloads it.
        /// </summary>
        private static RemoteRecordStamp ReadStamp(JsonElement jsonIssue)
        {
            var referenceId = jsonIssue.GetProperty(JiraFieldNames.KeyPropertyName).GetString() ?? string.Empty;

            if (!jsonIssue.TryGetProperty(JiraFieldNames.FieldsFieldName, out var fields))
            {
                return new RemoteRecordStamp(referenceId, default);
            }

            var updated = fields.GetFieldValue(JiraFieldNames.UpdatedFieldName);

            return DateTimeOffset.TryParse(updated, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var changedAt)
                ? new RemoteRecordStamp(referenceId, changedAt.UtcDateTime)
                : new RemoteRecordStamp(referenceId, default);
        }

        // Jira contributes exactly one system-owned (predefined) additional field: the flagged/impediment
        // field. Its Reference is resolved WITHOUT a live Jira call — from the connection's already-discovered
        // flagged field mapping when present, otherwise the stable Jira Cloud default. This keeps the field
        // deterministic and its Reference immutable across syncs.
        public IReadOnlyList<AdditionalFieldDefinition> GetPredefinedAdditionalFields(WorkTrackingSystemConnection connection)
        {
            return
            [
                new AdditionalFieldDefinition
                {
                    DisplayName = JiraFieldNames.FlaggedName,
                    Reference = ResolveFlaggedFieldReference(connection.Id),
                    IsPredefined = true,
                },
            ];
        }

        private static string ResolveFlaggedFieldReference(int workTrackingSystemConnectionId)
        {
            if (FieldNames.TryGetValue(workTrackingSystemConnectionId, out var mapping)
                && mapping.TryGetValue(JiraFieldNames.FlaggedName, out var flaggedReference)
                && !string.IsNullOrEmpty(flaggedReference))
            {
                return flaggedReference;
            }

            return DefaultFlaggedFieldReference;
        }

        // Idempotent get-or-create of the connector's predefined additional field(s) on the connection's
        // in-memory definitions — mirrors WorkTrackingSystemConnectionController.EnsurePredefinedAdditionalFieldsRegistered
        // (minus persistence, which the sync path neither owns nor needs). Matching on IsPredefined keeps the
        // resolved Reference authoritative across syncs and prevents a duplicate when a stale default-Reference
        // definition was persisted before the flagged field key was first resolved.
        private void EnsurePredefinedAdditionalFieldsRegistered(WorkTrackingSystemConnection connection)
        {
            foreach (var predefined in GetPredefinedAdditionalFields(connection))
            {
                var existing = connection.AdditionalFieldDefinitions
                    .FirstOrDefault(field => field.IsPredefined && field.DisplayName == predefined.DisplayName);

                if (existing is null)
                {
                    connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition
                    {
                        DisplayName = predefined.DisplayName,
                        Reference = predefined.Reference,
                        IsPredefined = true,
                    });
                }
                else
                {
                    existing.Reference = predefined.Reference;
                }
            }
        }

        public async Task<IEnumerable<WorkItem>> GetWorkItemsForTeam(TeamOnItsConnection team, CancellationToken cancellationToken)
        {
            var workItems = new List<WorkItem>();

            logger.LogDebug("Updating Work Items for Team {TeamName}", team.Team.Name);

            var query = PrepareQuery(team.Team);
            var issues = await GetIssuesByQuery(team, query, cancellationToken);

            workItems.AddRange(await CreateWorkItemsFromIssues(team, issues));

            return workItems;
        }

        /// <summary>
        /// The download half of the two-phase fetch: full payloads for the named records and for nothing else.
        /// The team's own filter is deliberately not re-applied - the sweep already decided what belongs to
        /// the query, and a second cutoff evaluation could drop an item the sweep just reported as changed.
        /// </summary>
        public async Task<IEnumerable<WorkItem>> GetWorkItemsForTeam(TeamOnItsConnection team, IReadOnlyCollection<string> referenceIds, CancellationToken cancellationToken)
        {
            if (referenceIds.Count == 0)
            {
                return [];
            }

            logger.LogDebug("Updating {Count} Work Item(s) by reference id for Team {TeamName}", referenceIds.Count, team.Team.Name);

            var issues = new List<Issue>();

            // A changed set can run to thousands of keys. The query rides in the body on both deployments, so
            // the chunk only bounds how much one round trip asks for and hands back.
            foreach (var chunk in referenceIds.Chunk(ReferenceIdsPerQuery))
            {
                // Chunking is paging by another name - each chunk is its own round trip - so it is a
                // checkpoint for the same reason the offset loop is.
                cancellationToken.ThrowIfCancellationRequested();
                issues.AddRange(await GetIssuesByQuery(team, PrepareIssueKeyQuery(chunk), cancellationToken));
            }

            return await CreateWorkItemsFromIssues(team, issues);
        }

        private async Task<List<WorkItem>> CreateWorkItemsFromIssues(TeamOnItsConnection team, IEnumerable<Issue> issues)
        {
            // The Jira flag flows into a work item ONLY through the predefined additional field.
            // GetWorkItemsForTeam does not pass through the controller, so the predefined field must be
            // registered on the connection here — after GetIssuesByQuery has resolved the flagged field key
            // (SetStoredFieldKeys) — so PopulateAdditionalFieldValues picks it up with the resolved Reference.
            EnsurePredefinedAdditionalFieldsRegistered(team.Connection);

            var resolution = await ResolveTheAdditionalFieldReferences(team.Connection, LinkTypesMayAnswer.WhatAnAdministratorTyped);

            var ownParentFieldName = TheFieldBehindTheListedOwnParent(team, JiraFieldNames.EpicLinkFieldName);

            var workItems = new List<WorkItem>();

            foreach (var issue in issues)
            {
                var workItem = CreateWorkItemFromJiraIssue(issue, team, resolution.References, ownParentFieldName, ParentNarrowing.Narrow);

                workItems.Add(new WorkItem(workItem, team.Team)
                {
                    RefreshFindings = WhatReadingTheParentSourcesFound(team, workItem.ParentReadings, resolution.LinkTypes),
                });
            }

            return workItems;
        }

        public async Task<List<Feature>> GetFeaturesForPortfolio(PortfolioOnItsConnection portfolio, CancellationToken cancellationToken)
        {
            logger.LogInformation("Getting Features of Type {WorkItemTypes} and Query '{Query}'", string.Join(", ", portfolio.Portfolio.WorkItemTypes), portfolio.Portfolio.DataRetrievalValue);

            var query = PrepareQuery(portfolio.Portfolio);
            var issues = await GetIssuesByQuery(portfolio, query, cancellationToken);
            var (features, theDependencyField) = await ReadFeaturesFromIssues(portfolio, issues);

            ReportLinksThatMeantNothingHere(portfolio, issues, features, theDependencyField);

            return features;
        }

        /// <summary>
        /// The download half of the two-phase fetch: full payloads for the named Features and for nothing else.
        /// The portfolio's own filter is deliberately not re-applied - the sweep already decided what belongs to
        /// the query, and a second cutoff evaluation could drop a Feature the sweep just reported as changed.
        /// </summary>
        public async Task<List<Feature>> GetFeaturesForPortfolio(PortfolioOnItsConnection portfolio, IReadOnlyCollection<string> referenceIds, CancellationToken cancellationToken)
        {
            if (referenceIds.Count == 0)
            {
                return [];
            }

            logger.LogDebug("Updating {Count} Feature(s) by reference id for Portfolio {PortfolioName}", referenceIds.Count, portfolio.Portfolio.Name);

            var issues = new List<Issue>();

            // Chunked exactly like the by-key Work Item fetch, to bound how much one round trip asks for and
            // hands back.
            foreach (var chunk in referenceIds.Chunk(ReferenceIdsPerQuery))
            {
                cancellationToken.ThrowIfCancellationRequested();
                issues.AddRange(await GetIssuesByQuery(portfolio, PrepareIssueKeyQuery(chunk), cancellationToken));
            }

            return await CreateFeaturesFromIssues(portfolio, issues);
        }

        /// <summary>
        /// The sweep half of the two-phase fetch: the very query <see cref="GetFeaturesForPortfolio(Portfolio)"/>
        /// issues, narrowed to identity plus the change stamp.
        /// </summary>
        public Task<IReadOnlyList<RemoteRecordStamp>> SweepFeaturesForPortfolio(PortfolioOnItsConnection portfolio, CancellationToken cancellationToken)
            => SweepIdentities(portfolio, [PrepareQuery(portfolio.Portfolio)], $"Portfolio {portfolio.Portfolio.Name}", cancellationToken);

        public async Task<List<Feature>> GetParentFeaturesDetails(PortfolioOnItsConnection portfolio, IEnumerable<string> parentFeatureIds, CancellationToken cancellationToken)
        {
            var keys = parentFeatureIds.ToList();
            logger.LogInformation("Getting Parent Features Details for Project {ProjectName} with Feature IDs {FeatureIds}", portfolio.Portfolio.Name, string.Join(", ", keys));

            var issues = new List<Issue>();

            // Chunked like the sweep half, and for more reason: this fetch also asks for the changelog, so an
            // unsplit list would be the largest answer the connector asks for in one round trip.
            foreach (var chunk in keys.Chunk(ReferenceIdsPerQuery))
            {
                cancellationToken.ThrowIfCancellationRequested();

                issues.AddRange(await GetIssuesByQuery(portfolio, PrepareIssueKeyQuery(chunk), cancellationToken));
            }

            return await CreateFeaturesFromIssues(portfolio, issues);
        }

        /// <summary>
        /// Phase 1 for the parent Features: the very keys <see cref="GetParentFeaturesDetails"/> asks for,
        /// chunked the same way, narrowed to identity plus the change stamp.
        /// </summary>
        public Task<IReadOnlyList<RemoteRecordStamp>> SweepParentFeatures(PortfolioOnItsConnection portfolio, IEnumerable<string> parentFeatureIds, CancellationToken cancellationToken)
            => SweepIdentities(
                portfolio,
                parentFeatureIds.Chunk(ReferenceIdsPerQuery).Select(PrepareIssueKeyQuery),
                $"the parent Features of Portfolio {portfolio.Portfolio.Name}",
                cancellationToken);

        public async Task<ConnectionValidationResult> ValidateConnection(WorkTrackingSystemConnection connection)
        {
            // Asked rather than demanded, for the reason recorded on the Azure DevOps connector: a missing
            // option row on a stored connection threw past this method's guard and out of the request.
            var url = connection.FindWorkTrackingSystemConnectionOptionByKey(JiraWorkTrackingOptionNames.Url);
            if (!Uri.TryCreate(url, UriKind.Absolute, out _))
            {
                return ConnectionValidationResult.Failure(
                    InvalidUrlCode,
                    "The Jira URL appears to be invalid.",
                    "Provide a full URL, for example https://your-domain.atlassian.net.",
                    JiraWorkTrackingOptionNames.Url);
            }

            try
            {
                var client = await GetJiraRestClientAsync(connection);
                var response = await client.GetAsync(JiraRestRoutes.Myself);
                if (!response.IsSuccessStatusCode)
                {
                    var responseBody = await response.Content.ReadAsStringAsync();
                    logger.LogInformation(
                        "Authentication is not valid for {Connection}. Jira returned {StatusCode} {Reason} at {RequestUri}. Body: {Body}",
                        connection.Name,
                        (int)response.StatusCode,
                        response.ReasonPhrase,
                        response.RequestMessage?.RequestUri,
                        responseBody);

                    return ConnectionValidationResult.Failure(
                        "authentication_failed",
                        "Authentication failed for Jira. Check all of this connection's sign-in details.",
                        $"Jira returned {(int)response.StatusCode} {response.ReasonPhrase}.",
                        JiraWorkTrackingOptionNames.ApiToken);
                }

                connectionsWhoseCredentialWasAccepted[connection.Id] = true;

                var resolution = await ResolveTheAdditionalFieldReferences(connection, LinkTypesMayAnswer.EveryReferenceLeftUnresolved);
                var referencesThatResolvedToNothing = ReferencesThatResolvedToNothing(resolution.References);
                if (referencesThatResolvedToNothing.Count > 0)
                {
                    return TheVerdictOnReferencesThatResolvedToNothing(referencesThatResolvedToNothing, resolution.LinkTypes);
                }

                return ConnectionValidationResult.Success();
            }
            catch (WorkTrackingReadException refusal)
            {
                return refusal.Verdict;
            }
            catch (HttpRequestException ex)
            {
                logger.LogInformation(ex, "Jira endpoint validation failed for connection {ConnectionName}", connection.Name);

                return ConnectionValidationResult.Failure(
                    "connection_failed",
                    "Could not reach Jira with the provided URL.",
                    ex.Message,
                    JiraWorkTrackingOptionNames.Url);
            }
            catch (UriFormatException ex)
            {
                logger.LogInformation(ex, "Jira URL parsing failed for connection {ConnectionName}", connection.Name);

                return ConnectionValidationResult.Failure(
                    InvalidUrlCode,
                    "The Jira URL appears to be invalid.",
                    ex.Message,
                    JiraWorkTrackingOptionNames.Url);
            }
            catch (Exception exception)
            {
                logger.LogInformation(exception, "Error during Validation of Connection {ConnectionName}", connection.Name);

                return ConnectionValidationResult.Failure(
                    "validation_failed",
                    "Connection validation failed due to an unexpected error.",
                    exception.Message);
            }
        }

        public async Task<IEnumerable<Board>> GetBoards(WorkTrackingSystemConnection workTrackingSystemConnection)
        {
            try
            {
                logger.LogInformation("Getting Boards for System {ConnectionName}", workTrackingSystemConnection.Name);
                var client = await GetJiraRestClientAsync(workTrackingSystemConnection);

                return await GetBoardsFromJira(workTrackingSystemConnection, client);
            }
            catch (WorkTrackingReadException)
            {
                throw;
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                logger.LogError(exception, "Jira could not be asked for the boards of {Connection}", workTrackingSystemConnection.Name);
                throw JiraReadException.BoardListUnreadable("no answer", $"{exception.GetType().Name}: no answer");
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Reading the boards of {Connection} failed unexpectedly", workTrackingSystemConnection.Name);
                throw JiraReadException.BoardListUnreadable("an answer Lighthouse could not read", $"{exception.GetType().Name}: an answer Lighthouse could not read");
            }
        }

        public async Task<BoardInformation> GetBoardInformation(WorkTrackingSystemConnection workTrackingSystemConnection, string boardId)
        {
            try
            {
                logger.LogInformation("Getting Board Information for Board {BoardId}", boardId);
                var client = await GetJiraRestClientAsync(workTrackingSystemConnection);

                var deployment = await GetDeploymentType(client, workTrackingSystemConnection);

                return await GetBoardInformationFromJira(client, deployment, workTrackingSystemConnection.Id, boardId);
            }
            catch (WorkTrackingReadException)
            {
                throw;
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                logger.LogError(exception, "Jira could not be asked for Board {BoardId} of {ConnectionName}", boardId, workTrackingSystemConnection.Name);
                throw JiraReadException.BoardUnreadable("no answer", $"{exception.GetType().Name}: no answer");
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Reading Board {BoardId} of {ConnectionName} failed unexpectedly", boardId, workTrackingSystemConnection.Name);
                throw JiraReadException.BoardUnreadable("an answer Lighthouse could not read", $"{exception.GetType().Name}: an answer Lighthouse could not read");
            }
        }

        public async Task<WriteBackResult> WriteFieldsToWorkItems(WorkTrackingSystemConnection connection, IReadOnlyList<WriteBackFieldUpdate> updates)
        {
            if (updates.Count == 0)
            {
                return new WriteBackResult();
            }

            var client = await GetJiraRestClientAsync(connection);
            var results = await UpdateItems(updates, client);

            return new WriteBackResult { ItemResults = results };
        }

        private async Task<List<WriteBackItemResult>> UpdateItems(IReadOnlyList<WriteBackFieldUpdate> updates, HttpClient client)
        {
            var results = new List<WriteBackItemResult>();

            var additionalFieldReferences = await GetCustomFieldMappings(client,
                [JiraFieldNames.NamePropertyName, JiraFieldNames.IdPropertyName, JiraFieldNames.KeyPropertyName],
                updates.Select(f => f.TargetFieldReference));

            foreach (var issueUpdates in updates.GroupBy(update => update.WorkItemId))
            {
                results.AddRange(await UpdateIssue(client, issueUpdates.Key, [.. issueUpdates], additionalFieldReferences));
            }

            return results;
        }

        /// <summary>
        /// One PUT carrying every changed field on the issue. Jira rejects a mixed-validity
        /// `fields` object whole — measured, not assumed — so a rejected batch is re-sent field by field:
        /// the valid ones land and the offending one fails alone, which is the isolation the per-field
        /// calls used to give for free.
        /// </summary>
        private async Task<List<WriteBackItemResult>> UpdateIssue(HttpClient client, string issueKey,
            IReadOnlyList<WriteBackFieldUpdate> updates, Dictionary<string, string> additionalFieldReferences)
        {
            var batch = await TryWriteFields(client, issueKey, updates, additionalFieldReferences);

            if (batch.Succeeded)
            {
                return [.. updates.Select(update => WriteBackItemResult.Written(update, batch.Suppression))];
            }

            // A single field is already as isolated as it gets; re-sending it would only repeat the failure.
            if (updates.Count == 1)
            {
                return [WriteBackItemResult.Refused(updates[0], batch.ErrorMessage, batch.Suppression)];
            }

            var results = new List<WriteBackItemResult>();

            foreach (var update in updates)
            {
                var single = await TryWriteFields(client, issueKey, [update], additionalFieldReferences);
                results.Add(single.Succeeded
                    ? WriteBackItemResult.Written(update, single.Suppression)
                    : WriteBackItemResult.Refused(update, single.ErrorMessage, single.Suppression));
            }

            return results;
        }

        /// <summary>
        /// One attempt to write a set of fields, plus what it learned about staying quiet. The 403 retry
        /// lives here rather than in <see cref="UpdateIssue"/> so the two degradations compose: dropping
        /// suppression keeps the batch, and dropping the batch keeps the suppression request.
        /// </summary>
        private async Task<WriteAttempt> TryWriteFields(HttpClient client, string issueKey,
            IReadOnlyList<WriteBackFieldUpdate> updates, Dictionary<string, string> additionalFieldReferences)
        {
            try
            {
                var fields = new Dictionary<string, object>();
                foreach (var update in updates)
                {
                    var fieldReference = ResolveFieldReference(update, additionalFieldReferences);

                    // Two mappings can name the same Jira field by different routes - one by display name,
                    // one by reference - and dedup upstream keys on the target as configured, not as
                    // resolved. Silently keeping the last would report both as written.
                    // Stryker disable all: diagnostic log text is not behaviour — the staged value below is
                    if (fields.ContainsKey(fieldReference))
                    {
                        logger.LogWarning(
                            "Two write-back mappings resolve to the same Jira field {FieldReference} on issue {IssueKey}; keeping the last value staged.",
                            fieldReference, issueKey);
                    }
                    // Stryker restore all

                    fields[fieldReference] = CoerceFieldValue(update);
                }

                var payload = JsonSerializer.Serialize(new { fields });

                var suppressed = await Put(client, issueKey, payload, updates.Count, silently: true);

                if (suppressed.Succeeded)
                {
                    // Stryker disable once String: an ErrorMessage on a success path is never read — Written() does not carry one
                    return new WriteAttempt(true, string.Empty, NotificationSuppression.Suppressed);
                }

                if (suppressed.StatusCode != HttpStatusCode.Forbidden)
                {
                    return new WriteAttempt(false, suppressed.ErrorMessage, NotificationSuppression.Unknown);
                }

                // A 403 on the suppressed attempt is not yet a diagnosis: Jira answers the same way when
                // the credential cannot edit the issue at all. The retry's outcome is what tells the two
                // apart, so nothing is reported as a suppression problem until it comes back.
                var audible = await Put(client, issueKey, payload, updates.Count, silently: false);

                // Stryker disable once String: an ErrorMessage on a success path is never read — Written() does not carry one
                return audible.Succeeded
                    ? new WriteAttempt(true, string.Empty, NotificationSuppression.NotSuppressed)
                    : new WriteAttempt(false, audible.ErrorMessage, NotificationSuppression.Unknown);
            }
            // Cancellation is how shutdown reaches us; reporting it as a write failure would both lose the
            // signal and blame the tracker for a decision we made.
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Failed to write {FieldCount} field(s) to issue {IssueKey}", updates.Count, issueKey);
                return new WriteAttempt(false, ex.Message, NotificationSuppression.Unknown);
            }
        }

        private async Task<PutOutcome> Put(HttpClient client, string issueKey, string payload, int fieldCount, bool silently)
        {
            var content = AsJson(payload);

            // Mirrors what Azure DevOps has always done (`suppressNotifications: true`): a value Lighthouse
            // recalculated is not news anyone needs mailed. Needs Administer Jira, or Administer Projects
            // on that project — hence the caller's retry.
            var url = JiraRestRoutes.Issue(issueKey, silently);

            var response = await client.PutAsync(url, content);

            if (response.IsSuccessStatusCode)
            {
                // Stryker disable once String: an ErrorMessage on a success path is never read
                return new PutOutcome(true, response.StatusCode, string.Empty);
            }

            var errorBody = await response.Content.ReadAsStringAsync();

            // Stryker disable all: diagnostic log text is not behaviour — the returned message below is
            logger.LogDebug("Jira write-back failed for {IssueKey}, {FieldCount} field(s), notifications {Notifications}: {StatusCode} - {ErrorBody}",
                issueKey, fieldCount, silently ? "suppressed" : "allowed", response.StatusCode, errorBody);
            // Stryker restore all

            return new PutOutcome(false, response.StatusCode,
                $"Jira returned {(int)response.StatusCode} {response.ReasonPhrase}: {errorBody}");
        }

        private sealed record WriteAttempt(bool Succeeded, string ErrorMessage, NotificationSuppression Suppression);

        private sealed record PutOutcome(bool Succeeded, HttpStatusCode StatusCode, string ErrorMessage);

        /// <summary>
        /// GetCustomFieldMappings always adds an entry, using an empty string for a field it could not
        /// resolve — so an unresolved mapping used to be written as `{"fields":{"": value}}`. Fall back to
        /// the reference we were given, which is what a field already stored by reference needs anyway.
        /// </summary>
        private static string ResolveFieldReference(WriteBackFieldUpdate update, Dictionary<string, string> additionalFieldReferences)
            => additionalFieldReferences.TryGetValue(update.TargetFieldReference, out var reference) && !string.IsNullOrEmpty(reference)
                ? reference
                : update.TargetFieldReference;

        private static object CoerceFieldValue(WriteBackFieldUpdate update)
            => double.TryParse(update.Value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var numericValue)
                ? numericValue
                : update.Value;

        private async Task<BoardInformation> GetBoardInformationFromJira(HttpClient client, JiraDeployment deployment, int connectionId, string boardId)
        {
            var boardInformation = new BoardInformation();

            var response = await client.GetAsync($"{BoardsEndpoint}/{boardId}/configuration");

            if (!response.IsSuccessStatusCode)
            {
                var answer = StatusLineOf(response);
                logger.LogError(
                    "Jira refused the configuration of Board {BoardId}: {Answer} at {RequestUri}",
                    boardId, answer, response.RequestMessage?.RequestUri);

                throw JiraReadException.BoardUnreadable(answer, $"GET {BoardsEndpoint}/{boardId}/configuration answered {answer}.");
            }

            var boardConfigResponseBody = await response.Content.ReadAsStringAsync();
            var boardConfigJson = JsonDocument.Parse(boardConfigResponseBody);

            var jqlTask = ExtractJqlFromBoardConfiguration(boardConfigJson, client);
            var workItemTypesTask = GetItemTypesForBoard(client, deployment, connectionId, boardId);
            var statusMappingTask = GetStateMappingForBoard(boardConfigJson, client, deployment, connectionId);

            // Awaited together, so that no failure is left unobserved while another one is thrown.
            await Task.WhenAll(jqlTask, workItemTypesTask, statusMappingTask);

            boardInformation.WorkItemTypes = await workItemTypesTask;

            var (toDoStates, doingStates, doneStates) = await statusMappingTask;
            boardInformation.ToDoStates = toDoStates;
            boardInformation.DoingStates = doingStates;
            boardInformation.DoneStates = doneStates;
            boardInformation.DataRetrievalValue = await jqlTask;

            return boardInformation;
        }

        private static string StatusLineOf(HttpResponseMessage response)
            => $"{(int)response.StatusCode} {response.ReasonPhrase ?? response.StatusCode.ToString()}";

        private static JiraReadException TheBoardFailureFor(JiraReadException refused)
        {
            var answer = refused.AnsweredWithStatus is null or HttpStatusCode.OK
                ? "an answer Lighthouse could not read"
                : refused.HowJiraAnswered.Replace(" (", " ", StringComparison.Ordinal).TrimEnd(')');

            return JiraReadException.BoardUnreadable(answer, refused.Verdict.TechnicalDetails ?? string.Empty);
        }

        private async
            Task<(IEnumerable<string> toDoStates, IEnumerable<string> doingStates, IEnumerable<string> doneStates)>
            GetStateMappingForBoard(JsonDocument boardsJson, HttpClient client, JiraDeployment deployment, int connectionId)
        {
            var root = boardsJson.RootElement;
            var distinctStatusIds = root
                .GetProperty("columnConfig")
                .GetProperty("columns")
                .EnumerateArray()
                .SelectMany(column =>
                    column.GetProperty("statuses").EnumerateArray()
                )
                .Select(status => status.GetProperty("id").GetString() ?? string.Empty)
                .Where(s => !string.IsNullOrEmpty(s))
                .Distinct()
                .ToList();

            return await MapStatusToCategory(client, deployment, connectionId, distinctStatusIds);
        }

        private async
            Task<(IEnumerable<string> toDoStates, IEnumerable<string> doingStates, IEnumerable<string> doneStates)>
            MapStatusToCategory(HttpClient client, JiraDeployment deployment, int connectionId, List<string> statusIds)
        {
            JiraOriginalNames names;
            IReadOnlyList<string> missingIds;

            try
            {
                (names, missingIds) = await StatusNamesAndTheIdsStillMissing(client, deployment, connectionId, statusIds);
            }
            catch (JiraReadException refused)
            {
                throw TheBoardFailureFor(refused);
            }

            foreach (var missingId in missingIds)
            {
                logger.LogWarning(
                    "Jira's list of statuses does not hold the status with id {StatusId} of this board, even after reading it again, so that status is left out of the states.",
                    missingId);
            }

            var todoStatuses = new List<string>();
            var inProgressStatuses = new List<string>();
            var doneStatuses = new List<string>();

            foreach (var id in statusIds.Except(missingIds))
            {
                var name = names.StatusNameFor(id, string.Empty);

                if (name is null)
                {
                    continue;
                }

                var (categoryKey, categoryName) = names.StatusCategoryOf(id);

                switch (categoryKey ?? categoryName)
                {
                    case "new" or "To Do":
                        AddOnceIgnoringCase(todoStatuses, name);
                        break;
                    case "indeterminate" or "In Progress":
                        AddOnceIgnoringCase(inProgressStatuses, name);
                        break;
                    case "done" or "Done":
                        AddOnceIgnoringCase(doneStatuses, name);
                        break;
                }
            }

            return (todoStatuses, inProgressStatuses, doneStatuses);
        }

        /// <summary>
        /// Data Center does not translate, so its list is read as it comes. Every other instance goes through
        /// the lists this connector remembers, read again once when an id is missing from them.
        /// </summary>
        private async Task<(JiraOriginalNames Names, IReadOnlyList<string> MissingIds)> StatusNamesAndTheIdsStillMissing(
            HttpClient client, JiraDeployment deployment, int connectionId, List<string> statusIds)
        {
            const JiraReadException.ReadFor readFor = JiraReadException.ReadFor.Validation;

            if (deployment == JiraDeployment.DataCenter)
            {
                using var list = await ReadList(client, JiraRestRoutes.Status, JiraReadException.StatusListRefused, readFor, CancellationToken.None);
                var names = JiraOriginalNames.FromStatusList(list.RootElement);

                return (names, names.StatusIdsItDoesNotKnow(statusIds));
            }

            var (known, missingStatusIds, _) = await NamesAndTheIdsStillMissing(client, deployment, connectionId, readFor, new IdsToLookUp(statusIds, []), CancellationToken.None, OriginalNameLists.Statuses);

            return (known, missingStatusIds);
        }

        private static void AddOnceIgnoringCase(List<string> names, string name)
        {
            if (!names.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                names.Add(name);
            }
        }

        private async Task<IEnumerable<string>> GetItemTypesForBoard(HttpClient client, JiraDeployment deployment, int connectionId, string boardId)
        {
            var response = await client.GetAsync($"{BoardsEndpoint}/{boardId}/issue?maxResults=1000");

            if (!response.IsSuccessStatusCode)
            {
                var answer = StatusLineOf(response);
                logger.LogError("Jira refused the work items of Board {BoardId}: {Answer}", boardId, answer);

                throw JiraReadException.BoardUnreadable(answer, $"GET {BoardsEndpoint}/{boardId}/issue answered {answer}.");
            }

            var json = await response.Content.ReadAsStringAsync();
            var data = JsonDocument.Parse(json);

            var boardIssues = IssueTypesOfBoardIssues(data.RootElement);

            JiraOriginalNames names;
            IReadOnlyList<string> missingIds;

            try
            {
                (names, _, missingIds) = await NamesAndTheIdsStillMissing(
                    client, deployment, connectionId, JiraReadException.ReadFor.Validation, new IdsToLookUp([], boardIssues.Select(issue => issue.Id).ToList()),
                    CancellationToken.None, OriginalNameLists.IssueTypes);
            }
            catch (JiraReadException refused)
            {
                throw TheBoardFailureFor(refused);
            }

            foreach (var missingId in missingIds)
            {
                logger.LogWarning(
                    "Jira's list of work item types does not hold the type with id {IssueTypeId} of this board, even after reading it again, so that type is left out of the work item types.",
                    missingId);
            }

            return OriginalIssueTypeNames(boardIssues, names);
        }

        private static List<(string? Id, string Name)> IssueTypesOfBoardIssues(JsonElement boardIssuesResponse)
            => boardIssuesResponse
                .GetProperty(JiraFieldNames.IssuesFieldName)
                .EnumerateArray()
                .Select(issue => issue.GetProperty("fields").GetProperty("issuetype"))
                .Select(issueType => (
                    Id: issueType.TryGetProperty(JiraFieldNames.IdPropertyName, out var id) && id.ValueKind == JsonValueKind.String ? id.GetString() : null,
                    Name: issueType.GetProperty("name").GetString() ?? string.Empty))
                .ToList();

        private static List<string> OriginalIssueTypeNames(IEnumerable<(string? Id, string Name)> boardIssueTypes, JiraOriginalNames names)
        {
            var issueTypeNames = new List<string>();

            foreach (var (typeId, name) in boardIssueTypes)
            {
                var original = names.IssueTypeNameFor(typeId, name);

                if (original is not null)
                {
                    AddOnceIgnoringCase(issueTypeNames, original);
                }
            }

            return issueTypeNames;
        }

        /// <summary>
        /// Each half of a board's scope brackets itself before the two are joined. Neither half arrives as a
        /// self-contained expression, so a filter reading <c>a OR b</c> beside a sub-filter reading <c>c</c>
        /// joined as written means <c>a OR (b AND c)</c> - a query Jira accepts, and which quietly selects
        /// work items the board never showed.
        /// </summary>
        private async Task<string> ExtractJqlFromBoardConfiguration(JsonDocument boardsJson, HttpClient client)
        {
            var root = boardsJson.RootElement;

            var filter = await ExtractFilterQuery(root, client);
            var subQuery = RemoveOrderByClause(ExtractSubQuery(root));

            var presentHalves = new[] { filter, subQuery }
                .Where(half => !string.IsNullOrWhiteSpace(half))
                .Select(half => $"({half})");

            return string.Join(" AND ", presentHalves);
        }

        /// <summary>
        /// A board's sub-filter is returned as it was written, with no conjunction attached. Whether it belongs
        /// next to the board's saved filter at all is the caller's decision, and only the caller can see whether
        /// that filter turned out to be readable - joining the two here produced a query starting with a bare
        /// <c>AND</c> whenever it was not, which Jira rejects outright.
        /// </summary>
        private static string ExtractSubQuery(JsonElement root)
        {
            if (!root.TryGetProperty("subQuery", out var subQueryElement) ||
                !subQueryElement.TryGetProperty("query", out var query))
            {
                return string.Empty;
            }

            return query.GetString() ?? string.Empty;
        }

        private async Task<string> ExtractFilterQuery(JsonElement root, HttpClient client)
        {
            if (!root.TryGetProperty("filter", out var filterProperty) ||
                !filterProperty.TryGetProperty("id", out var id))
            {
                return string.Empty;
            }

            return await GetFilterQueryById(client, id.ToString());
        }

        /// <summary>
        /// The board's saved filter with its ordering clause taken off, which can leave nothing at all - and
        /// nothing is a real answer: a board ordered by rank and filtered by nothing really does mean every
        /// work item in the instance, and the board's own sub-filter is then the whole of its scope.
        ///
        /// A filter we could not read is not that, and reporting both as an empty string is what let a board
        /// whose filter the connection's account may not see hand a team the entire Jira instance, with
        /// nothing anywhere saying so.
        /// </summary>
        private async Task<string> GetFilterQueryById(HttpClient client, string filterId)
        {
            var response = await client.GetAsync(JiraRestRoutes.Filter(filterId));

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Could not read Jira filter {FilterId} behind a board: Jira answered {StatusCode} ({ReasonPhrase}).",
                    filterId, (int)response.StatusCode, response.ReasonPhrase);

                throw JiraReadException.BoardFilterRefused(filterId, response.StatusCode);
            }

            var filterResponseBody = await response.Content.ReadAsStringAsync();
            var filterJson = JsonDocument.Parse(filterResponseBody);

            if (!filterJson.RootElement.TryGetProperty("jql", out var jqlQuery))
            {
                logger.LogWarning(
                    "Jira filter {FilterId} behind a board came back without a query in it: {ResponseBody}",
                    filterId, filterResponseBody);

                throw JiraReadException.BoardFilterCarriedNoQuery(filterId, response.StatusCode);
            }

            return RemoveOrderByClause(jqlQuery.GetString() ?? string.Empty);
        }

        private static string RemoveOrderByClause(string jql)
        {
            if (string.IsNullOrWhiteSpace(jql))
            {
                return string.Empty;
            }

            var orderByIndex = IndexOfOrderByClause(jql);

            return orderByIndex < 0 ? jql : jql[..orderByIndex].TrimEnd();
        }

        /// <summary>
        /// Where the query's ordering clause begins, or -1 when it has none. The words have to stand on their own
        /// and sit outside quotes to count: an operator searching for <c>summary ~ "reorder by priority"</c> or for
        /// <c>summary ~ "ORDER BY"</c> has written no ordering at all, and cutting the query there leaves a filter
        /// Jira still accepts - one that quietly returns the wrong work items and feeds a wrong forecast.
        ///
        /// They also have to sit outside brackets. The caller cuts everything from here onwards, so an ordering
        /// found inside a bracketed group would take the group's closing bracket away with it and hand Jira a
        /// query it cannot parse. A query carrying an ordering there was already malformed; it is left whole
        /// rather than cut into.
        /// </summary>
        private static int IndexOfOrderByClause(string jql)
        {
            var index = 0;
            var bracketDepth = 0;

            while (index < jql.Length)
            {
                if (jql[index] is '"' or '\'')
                {
                    index = EndOfQuotedValue(jql, index);
                    continue;
                }

                if (jql[index] == '(')
                {
                    bracketDepth++;
                }
                else if (jql[index] == ')')
                {
                    bracketDepth--;
                }
                else if (bracketDepth == 0 && StartsOrderByClauseAt(jql, index))
                {
                    return index;
                }

                index++;
            }

            return -1;
        }

        /// <summary>
        /// One past the quote closing the value that opens at <paramref name="openingQuote"/>, or the end of the
        /// query when nothing closes it - an unbalanced quote is left whole rather than cut into.
        /// </summary>
        private static int EndOfQuotedValue(string jql, int openingQuote)
        {
            var closingQuote = jql.IndexOf(jql[openingQuote], openingQuote + 1);

            return closingQuote < 0 ? jql.Length : closingQuote + 1;
        }

        private static bool StartsOrderByClauseAt(string jql, int index)
        {
            if (!jql.AsSpan(index).StartsWith(OrderByKeyword, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (index > 0 && !char.IsWhiteSpace(jql[index - 1]))
            {
                return false;
            }

            var afterKeyword = index + OrderByKeyword.Length;

            return afterKeyword < jql.Length && char.IsWhiteSpace(jql[afterKeyword]);
        }

        private async Task<IEnumerable<Board>> GetBoardsFromJira(WorkTrackingSystemConnection workTrackingSystemConnection, HttpClient client)
        {
            const int maxResults = 50;
            var startAt = 0;
            var isLast = false;
            var boards = new List<Board>();

            while (!isLast)
            {
                var response = await client.GetAsync($"{BoardsEndpoint}?startAt={startAt}&maxResults={maxResults}");

                if (!response.IsSuccessStatusCode)
                {
                    var failBody = await response.Content.ReadAsStringAsync();
                    var answer = StatusLineOf(response);
                    logger.LogError(
                        "Jira refused the board list for {Connection}: {Answer} at {RequestUri}. Body: {Body}",
                        workTrackingSystemConnection.Name,
                        answer,
                        response.RequestMessage?.RequestUri,
                        failBody);
                    throw JiraReadException.BoardListUnreadable(answer, $"GET {BoardsEndpoint} answered {answer}.");
                }

                var boardsResponseBody = await response.Content.ReadAsStringAsync();
                using var boardsJson = JsonDocument.Parse(boardsResponseBody);

                var parsedBoards = ParseJiraBoards(boardsJson);
                boards.AddRange(parsedBoards);

                isLast = CheckIfIsLast(boardsJson, maxResults);
                startAt += maxResults;
            }

            return boards;
        }

        private static bool CheckIfIsLast(JsonDocument boardsJson, int maxResults)
        {
            bool isLast;
            if (boardsJson.RootElement.TryGetProperty("isLast", out var isLastElement))
            {
                isLast = isLastElement.GetBoolean();
            }
            else
            {
                var currentPageSize = boardsJson.RootElement.TryGetProperty("values", out var values)
                    ? values.GetArrayLength()
                    : 0;
                isLast = currentPageSize < maxResults;
            }

            return isLast;
        }

        private static List<Board> ParseJiraBoards(JsonDocument boardsJson)
        {
            var boards = new List<Board>();

            var root = boardsJson.RootElement;

            if (!root.TryGetProperty("values", out var valuesElement) || valuesElement.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException("The board list answer carries no 'values' array.");
            }

            foreach (var boardElement in valuesElement.EnumerateArray())
            {
                var board = new Board
                {
                    Id = boardElement.GetProperty("id").GetInt32().ToString(),
                    Name = boardElement.GetProperty("name").GetString()
                };

                boards.Add(board);
            }

            return boards;
        }

        /// <summary>
        /// A reference that resolved to nothing has four very different causes, and each needs the
        /// administrator somewhere else. A misspelling is corrected by reading the instance's real link type
        /// names off this message. A credential Jira will not show link types to is not corrected in the field
        /// configuration at all - and Jira reports that by answering the link type list with 200 and nothing in
        /// it rather than by refusing, so an empty list must never be printed as "this instance defines none",
        /// which blames the administrator for somebody else's problem. A list Jira turned down outright is a
        /// case where nothing was established either way, so saying the reference could not be found would
        /// send someone to correct a configuration that may well be right. So is a reply that arrived without
        /// a refusal in a shape this code cannot read, and that one must be said in its own words: reading it
        /// as an empty list sends someone to revoke and reissue a token that was never the problem.
        /// </summary>
        private static ConnectionValidationResult TheVerdictOnReferencesThatResolvedToNothing(
            List<string> referencesThatResolvedToNothing, IssueLinkTypeListing linkTypes)
        {
            var references = string.Join(", ", referencesThatResolvedToNothing);

            if (linkTypes.RefusedWith is { } refusal)
            {
                return ConnectionValidationResult.Failure(
                    "issue_link_types_unreadable",
                    $"Jira refused {JiraRestRoutes.IssueLinkType} with {(int)refusal} ({refusal}), so a reference naming an issue link type could not be checked at all. The references waiting on it are: {references}.",
                    "Give the credential in use permission to read issue link types, or check whether a proxy in front of Jira is turning that endpoint down. Nothing about the additional field configuration is known to be wrong.",
                    JiraWorkTrackingOptionNames.ApiToken);
            }

            if (linkTypes.WasNotUnderstood)
            {
                return ConnectionValidationResult.Failure(
                    "issue_link_types_not_understood",
                    $"Jira answered {JiraRestRoutes.IssueLinkType} without refusing, but the reply was not in a form Lighthouse could read, so a reference naming an issue link type could not be checked at all. The references waiting on it are: {references}.",
                    "Lighthouse reads that endpoint as an object carrying an issueLinkTypes array, and this instance answered something else. Nothing about the additional field configuration or the sign-in is known to be wrong. Reporting what this endpoint answers on this deployment is what gets it read.");
            }

            var names = linkTypes.Names;

            if (names.Count == 0)
            {
                return ConnectionValidationResult.Failure(
                    "additional_fields_invalid",
                    $"Some additional fields could not be found: {references}. Jira listed no issue link types at all, which usually means the credential in use is not allowed to read them rather than that this Jira defines none, so a reference naming an issue link type could not be checked.",
                    "Jira answers a credential it does not accept with an empty issue link type list instead of an error. Check that the credential is still valid and may read issue link types before changing anything about the additional fields.",
                    JiraWorkTrackingOptionNames.ApiToken);
            }

            return ConnectionValidationResult.Failure(
                "additional_fields_invalid",
                $"Some additional fields could not be found: {references}. This Jira defines no field and no issue link type of that name. The issue link types it does define are: {string.Join(", ", names)}.",
                "Verify field names or references in Jira and update the additional field configuration.",
                JiraReadException.AdditionalFieldsFieldName);
        }

        public async Task<ConnectionValidationResult> ValidateTeamSettings(TeamOnItsConnection team)
        {
            try
            {
                logger.LogInformation("Validating Team Settings for Team {TeamName} and Query {Query}", team.Team.Name, team.Team.DataRetrievalValue);

                var workItemsQuery = PrepareQuery(team.Team);
                var issues = await GetIssuesByQuery(team, workItemsQuery, CancellationToken.None, 10);
                var totalItems = issues.Count();

                logger.LogInformation("Found a total of {NumberOfWorkItems} Issues with specified Query settings", totalItems);

                if (totalItems == 0)
                {
                    return ConnectionValidationResult.Failure(
                        "no_work_items_found",
                        "No work items were found for this team configuration.",
                        "Check your JQL query, selected issue types, and mapped states.",
                        "DataRetrievalValue");
                }

                return ConnectionValidationResult.Success();
            }
            catch (WorkTrackingReadException refusal)
            {
                return refusal.Verdict;
            }
            catch (JiraQueryRejectedException rejection)
            {
                return QueryWasRejected(rejection);
            }
            catch (Exception exception)
            {
                logger.LogInformation(exception, "Error during Validation of Team Settings for Team {TeamName}", team.Team.Name);
                return ConnectionValidationResult.Failure(
                    "validation_failed",
                    "Team validation failed due to an unexpected error.",
                    exception.Message);
            }
        }

        public async Task<ConnectionValidationResult> ValidatePortfolioSettings(PortfolioOnItsConnection portfolio)
        {
            try
            {
                logger.LogInformation("Validating Project Settings for Project {ProjectName} and Query {Query}", portfolio.Portfolio.Name, portfolio.Portfolio.DataRetrievalValue);

                var query = PrepareQuery(portfolio.Portfolio);
                var issues = await GetIssuesByQuery(portfolio, query, CancellationToken.None, 10);
                var totalFeatures = issues.Count();

                logger.LogInformation("Found a total of {NumberOfFeature} Features with the specified Query", totalFeatures);

                if (totalFeatures == 0)
                {
                    return ConnectionValidationResult.Failure(
                        "no_features_found",
                        "No portfolio features were found for this configuration.",
                        "Check your JQL query, selected issue types, and mapped states.",
                        "DataRetrievalValue");
                }

                return ConnectionValidationResult.Success();
            }
            catch (WorkTrackingReadException refusal)
            {
                return refusal.Verdict;
            }
            catch (JiraQueryRejectedException rejection)
            {
                return QueryWasRejected(rejection);
            }
            catch (Exception exception)
            {
                logger.LogInformation(exception, "Error during Validation of Project Settings for Project {ProjectName}", portfolio.Portfolio.Name);
                return ConnectionValidationResult.Failure(
                    "validation_failed",
                    "Portfolio validation failed due to an unexpected error.",
                    exception.Message);
            }
        }

        /// <summary>
        /// A query Jira refused is not an unexpected error - we know exactly what went wrong, because Jira
        /// said so. The headline is what a user reads first, so it has to name the query rather than blame
        /// something unnamed, and Jira's own sentence goes underneath it where the detail belongs. The throw
        /// site has already written the query and the whole response body to the log.
        /// </summary>
        private static ConnectionValidationResult QueryWasRejected(JiraQueryRejectedException rejection)
            => ConnectionValidationResult.Failure(
                "query_rejected",
                "Jira could not run this query.",
                rejection.Message,
                "DataRetrievalValue");

        private async Task<List<Feature>> CreateFeaturesFromIssues(PortfolioOnItsConnection portfolio, IEnumerable<Issue> issues)
            => (await ReadFeaturesFromIssues(portfolio, issues)).Features;

        private async Task<(List<Feature> Features, ResolvedReference TheDependencyField)> ReadFeaturesFromIssues(PortfolioOnItsConnection portfolio, IEnumerable<Issue> issues)
        {
            var features = new List<Feature>();

            var resolution = await ResolveTheAdditionalFieldReferences(portfolio.Connection, LinkTypesMayAnswer.WhatAnAdministratorTyped);
            var customFieldReferences = resolution.References;
            var ownParentFieldName = TheFieldBehindTheListedOwnParent(portfolio, JiraFieldNames.ParentLinkFieldName);

            var theDependencyField = WhatTheNamedAdditionalFieldResolvedTo(
                portfolio, portfolio.DependencyOverrideAdditionalFieldDefinitionId, customFieldReferences);
            StopUnlessTheDependencyFieldCouldBeLookedUp(portfolio, theDependencyField, resolution.LinkTypes);
            WarnWhenTheDependencyFieldNamesAPhraseSeveralLinkTypesShare(portfolio, theDependencyField, resolution.LinkTypes);
            var dependencyFieldFindings = WhatReadingTheDependencyFieldFound(portfolio, theDependencyField);

            foreach (var issue in issues)
            {
                var workItem = CreateWorkItemFromJiraIssue(issue, portfolio, customFieldReferences, ownParentFieldName, ParentNarrowing.DoNotNarrow);

                var estimatedSize = GetEstimatedSize(portfolio, workItem);
                var owningTeam = GetOwningTeam(portfolio, workItem);

                var feature = new Feature(workItem, TheIssuesItWaitsOn(portfolio, workItem, issue, theDependencyField))
                {
                    EstimatedSize = estimatedSize,
                    OwningTeam = owningTeam,
                    RefreshFindings = [.. dependencyFieldFindings, .. WhatReadingTheParentSourcesFound(portfolio, workItem.ParentReadings, resolution.LinkTypes)],
                };

                features.Add(feature);
            }

            return (features, theDependencyField);
        }

        /// <summary>
        /// A Dependency Field naming something that is not a field can only be read once the link types are
        /// known. With that list refused, or answered in a form that cannot be read, the name stays
        /// unresolved, every Feature would be read as waiting on nothing, and each Feature handed back
        /// overwrites the dependencies stored for it. Stopping the refresh leaves those as they were until
        /// the list can be read again. A Portfolio that ignores dependencies has none to lose, and stopping
        /// it would only freeze its Features and forecasts.
        /// </summary>
        private void StopUnlessTheDependencyFieldCouldBeLookedUp(
            PortfolioOnItsConnection portfolio, ResolvedReference theDependencyField, IssueLinkTypeListing linkTypes)
        {
            var named = TheDefinitionNamed(portfolio, portfolio.DependencyOverrideAdditionalFieldDefinitionId);

            if (portfolio.Portfolio.IgnoreDependencies
                || named is null
                || named.IsPredefined
                || !theDependencyField.ResolvedToNothing
                || WhatTheLinkTypeListAnswered(linkTypes) is not { } answer)
            {
                return;
            }

            logger.LogWarning(
                "The refresh of Portfolio {PortfolioName} was stopped: its Dependency Field names '{Reference}', which is not a field, "
                + "and Jira answered the issue link type list with {Answer}, so whether it names a link type could not be told. "
                + "Its stored dependencies were left as they were.",
                portfolio.Portfolio.Name,
                named.Reference,
                answer);

            throw new JiraReadException(ConnectionValidationResult.Failure(
                "issue_link_types_unreadable",
                $"The Dependency Field of {portfolio.Portfolio.Name} names '{named.Reference}', which is not a field, and Jira answered "
                + $"its issue link type list with {answer}, so the refresh was stopped. Nothing Lighthouse already holds was changed.",
                $"GET {JiraRestRoutes.IssueLinkType} answered {answer}.",
                JiraReadException.AdditionalFieldsFieldName));
        }

        /// <summary>
        /// A phrase two link types both answer to reads nothing, which looks exactly like a Portfolio with no
        /// dependencies. Naming the types that share it tells the administrator which phrase to type instead.
        /// </summary>
        private void WarnWhenTheDependencyFieldNamesAPhraseSeveralLinkTypesShare(
            PortfolioOnItsConnection portfolio, ResolvedReference theDependencyField, IssueLinkTypeListing linkTypes)
        {
            var named = TheDefinitionNamed(portfolio, portfolio.DependencyOverrideAdditionalFieldDefinitionId);

            if (named is null || named.IsPredefined || !theDependencyField.ResolvedToNothing)
            {
                return;
            }

            var sharingTypes = linkTypes.Types.FindAll(linkType => linkType.AnswersTo(named.Reference));

            if (sharingTypes.Count < 2 || !portfoliosToldTheirDependencyFieldIsShared.TryAdd(portfolio.Portfolio.Id, true))
            {
                return;
            }

            logger.LogWarning(
                "Portfolio {PortfolioName}: its Dependency Field names '{Reference}', which more than one Jira link type uses ({LinkTypes}). "
                + "Name a phrase only one of them uses.",
                portfolio.Portfolio.Name,
                named.Reference,
                string.Join(", ", sharingTypes.Select(linkType => linkType.Name)));
        }

        /// <summary>
        /// How Jira answered the link type list when that answer settles nothing: a refusal, or a reply that
        /// arrived without one but could not be read. Nothing when the list was read.
        /// </summary>
        private static string? WhatTheLinkTypeListAnswered(IssueLinkTypeListing linkTypes)
            => linkTypes switch
            {
                { RefusedWith: { } status } => $"{(int)status} ({status})",
                { WasNotUnderstood: true } => "a reply Lighthouse could not read",
                _ => null,
            };

        /// <summary>A finding about the Dependency Field, naming what an administrator typed into it.</summary>
        private static RefreshFinding ADependencyFieldFinding(PortfolioOnItsConnection portfolio, RefreshFindingKind kind, IReadOnlyList<string> seen)
        {
            var named = TheDefinitionNamed(portfolio, portfolio.DependencyOverrideAdditionalFieldDefinitionId)?.Reference ?? string.Empty;

            return new RefreshFinding(kind, RefreshFindingSetting.DependencyField, named, seen);
        }

        private static string GetOwningTeam(PortfolioOnItsConnection portfolio, WorkItemBase workItem)
        {
            var owningTeam = workItem.GetAdditionalFieldValue(portfolio.FeatureOwnerAdditionalFieldDefinitionId) ?? string.Empty;

            return owningTeam;
        }

        /// <summary>
        /// What one issue waits on. Jira supplies what it read off the issue's own links; which of that is
        /// used, and what a Portfolio reading a field of its own gets instead, is not this tracker's
        /// decision to make. A Dependency Field that names a link type rather than a field is read off
        /// the links the issue already carries, so it costs the instance no request of its own. A name that
        /// points both ways cannot say which end waits, and guessing would invent dependencies in both
        /// directions, so it reads nothing at all.
        /// </summary>
        private static List<FeatureDependencyReference> TheIssuesItWaitsOn(
            PortfolioOnItsConnection portfolio, WorkItemBase workItem, Issue issue, ResolvedReference theDependencyField)
        {
            List<string>? fromTheNamedLinkType = theDependencyField switch
            {
                { NamesALinkTypeWhoseWaitingEndIsUnclear: true } => [],
                { NamesALinkType: true } => issue.Fields.ExtractDependencyReferencesFromLinksOfType(theDependencyField.LinkTypeName, theDependencyField.DependencyDirection),
                _ => null,
            };

            return DependencySourceSelector.TheDependenciesOf(
                portfolio, workItem, issue.Fields.ExtractDependencyReferences(), fromTheNamedLinkType);
        }

        /// <summary>
        /// A Dependency Field that read nothing because what it names points both ways looks, from the
        /// outside, exactly like a Portfolio with no dependencies. Saying so, with the two phrases the
        /// administrator can choose between, is what turns that silence into something they can fix.
        /// </summary>
        private static List<RefreshFinding> WhatReadingTheDependencyFieldFound(PortfolioOnItsConnection portfolio, ResolvedReference theDependencyField)
        {
            if (!theDependencyField.NamesALinkTypeWhoseWaitingEndIsUnclear)
            {
                return [];
            }

            return [ADependencyFieldFinding(portfolio, RefreshFindingKind.NamedLinkPointsBothWays, theDependencyField.PhrasesOfItsEnds)];
        }

        /// <summary>
        /// A Jira administrator can rename the inward link name Lighthouse reads, and a Lighthouse
        /// administrator can mistype the link a Dependency Field names. Either looks from the outside
        /// exactly like a Portfolio with no dependencies at all. Naming the inward links that were seen
        /// turns a silent nothing into something an administrator can act on: in the log when Lighthouse
        /// reads its own "is blocked by", and as a finding on the refresh when the Dependency Field named
        /// the link, because that is a setting the administrator can go and fix.
        ///
        /// Nothing is said when some link did match, or when the Portfolio carries no links that could
        /// have matched: having no dependencies is the ordinary case, and warning about it would train the reader
        /// to skip the line that matters. One line or finding for the whole refresh, never one per issue.
        ///
        /// Only the whole-query fetch asks this, and deliberately so. The incremental fetch downloads the
        /// handful of Features whose stamp moved, and "none of these three carries a link Lighthouse
        /// recognises" is an ordinary morning rather than evidence of anything. The trade is real and
        /// worth knowing: on an instance running incremental sync, a rename is reported the next time the
        /// whole query runs, not on the cycle that first read past it.
        /// </summary>
        private void ReportLinksThatMeantNothingHere(
            PortfolioOnItsConnection portfolio, IEnumerable<Issue> issues, List<Feature> features, ResolvedReference theDependencyField)
        {
            // A Portfolio reading a field of its own has deliberately stopped reading links, so telling it
            // its links are named wrong describes a decision it made on purpose, in the words of a mistake.
            // The check below cannot stand in for this one: it goes quiet as soon as anything is waiting on
            // anything, and the moment that bites is the one where the named field is still empty - which is
            // where an administrator setting the field up actually is. A link that points both ways has
            // already been reported as exactly that, and saying it also matched nothing would be noise.
            var namesALinkThatCanMatch = theDependencyField.NamesALinkTypeWhoseWaitingEndIsClear;

            if (!namesALinkThatCanMatch && !DependencySourceSelector.ReadsTheTrackersOwnLink(portfolio))
            {
                return;
            }

            if (features.Exists(feature => feature.DependsOnReferences.Count > 0))
            {
                return;
            }

            var namesSeen = TheLinkPhrasesSeen(issues, IssueExtensions.InwardLinkNames);

            // A Portfolio may hold only the end of its links that does not wait. Those links still exist, and
            // a named link that matched none of them is worth saying, in the words its Features carry.
            if (namesSeen.Count == 0 && namesALinkThatCanMatch)
            {
                namesSeen = TheLinkPhrasesSeen(issues, IssueExtensions.OutwardLinkNames);
            }

            if (namesSeen.Count == 0)
            {
                return;
            }

            if (namesALinkThatCanMatch)
            {
                var nothingMatched = ADependencyFieldFinding(portfolio, RefreshFindingKind.NamedLinkMatchedNothing, namesSeen);

                features.ForEach(feature => feature.RefreshFindings = [.. feature.RefreshFindings, nothingMatched]);
                return;
            }

            logger.LogWarning(
                "Portfolio {PortfolioName} has Features linked to others, but none of those links is called '{ExpectedLinkName}', "
                + "which is the one Lighthouse reads as waiting. The link names it did see are: {NamesSeen}",
                portfolio.Portfolio.Name,
                IssueExtensions.BlockedByLinkName,
                string.Join(", ", namesSeen));
        }

        private static List<string> TheLinkPhrasesSeen(IEnumerable<Issue> issues, Func<JsonElement, List<string>> phrasesOnOneIssue)
            => [.. issues
                .SelectMany(issue => phrasesOnOneIssue(issue.Fields))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.Ordinal)];

        private static int GetEstimatedSize(PortfolioOnItsConnection portfolio, WorkItemBase workItem)
        {
            var estimatedSizeRawValue = workItem.GetAdditionalFieldValue(portfolio.SizeEstimateAdditionalFieldDefinitionId);

            return ParseEstimatedSize(estimatedSizeRawValue);
        }

        private static int ParseEstimatedSize(string? estimateRawValue)
        {
            if (string.IsNullOrEmpty(estimateRawValue))
            {
                return 0;
            }

            // Try parsing double because for sure someone will have the brilliant idea to make this a decimal
            if (double.TryParse(estimateRawValue, out var estimateAsDouble))
            {
                return (int)estimateAsDouble;
            }

            return 0;
        }

        /// <summary>
        /// One issue's history, re-read on its own endpoint because the copy that came with the search
        /// result was truncated. This is a whole walk per issue, nested inside the page walk - a page of
        /// fifty long-lived issues is fifty of them - which is why the token has to reach in here. Without
        /// it a cancelled Cloud download still pays for every one before the page loop notices.
        /// </summary>
        private sealed record ChangelogReading(List<JsonElement> Entries, int? EntriesJiraReported);

        private async Task<ChangelogReading> GetAllChangelogEntriesForIssue(
            HttpClient jiraClient, string issueId, CancellationToken cancellationToken)
        {
            var allChangelogHistories = new List<JsonElement>();
            var startAt = 0;
            const int maxResults = 100; // Jira's max per page
            var isLast = false;
            var totalChangelogs = 0;
            int? entriesJiraReported = null;

            while (!isLast)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var changelogUrl = JiraRestRoutes.Changelog(issueId, startAt, maxResults);
                var changelogResponse = await jiraClient.GetAsync(changelogUrl, cancellationToken);
                changelogResponse.EnsureSuccessStatusCode();

                var changelogBody = await changelogResponse.Content.ReadAsStringAsync(cancellationToken);
                using var changelogJson = JsonDocument.Parse(changelogBody);

                // Try v3 format first (Cloud), then fall back to v2 format (Data Center)
                JsonElement historiesArray;
                if (changelogJson.RootElement.TryGetProperty(JiraFieldNames.ValuesFieldName, out var values))
                {
                    // v3 format (Cloud) - uses 'values' array
                    historiesArray = values;
                }
                else if (changelogJson.RootElement.TryGetProperty(JiraFieldNames.HistoriesFieldName, out var histories))
                {
                    // v2 format (Data Center) - uses 'histories' array
                    historiesArray = histories;
                }
                else
                {
                    // No changelog data found
                    break;
                }

                foreach (var changelogEntry in historiesArray.EnumerateArray())
                {
                    allChangelogHistories.Add(changelogEntry.Clone());
                }

                if (changelogJson.RootElement.TryGetProperty(JiraFieldNames.TotalFieldName, out var totalProp))
                {
                    totalChangelogs = totalProp.GetInt32();
                    entriesJiraReported = Math.Max(entriesJiraReported ?? 0, totalChangelogs);
                }

                // Check for 'isLast' (v3) or determine from pagination values (v2)
                if (changelogJson.RootElement.TryGetProperty(JiraFieldNames.IsLastFieldName, out var isLastProp))
                {
                    isLast = isLastProp.GetBoolean();
                }
                else
                {
                    // For v2 format, calculate if we're done
                    isLast = (startAt + maxResults) >= totalChangelogs;
                }

                startAt += maxResults;
            }

            logger.LogDebug("Retrieved {Count} of {Total} changelog entries for Issue {Key}", allChangelogHistories.Count, totalChangelogs, issueId);

            return new ChangelogReading(allChangelogHistories, entriesJiraReported);
        }

        // The re-read can end before it reaches the last entry, so the merged changelog keeps the total Jira
        // reported rather than the count read, which is what still marks such a history as partial.
        private static JsonElement MergeChangelogIntoIssueJson(JsonElement issueJson, List<JsonElement> changelogHistories, int entriesJiraReported)
        {
            var entriesInAll = Math.Max(entriesJiraReported, changelogHistories.Count);

            using var stream = new MemoryStream();
            using var writer = new Utf8JsonWriter(stream);

            writer.WriteStartObject();

            // Copy all properties from the original issue JSON
            foreach (var property in issueJson.EnumerateObject())
            {
                if (property.Name == JiraFieldNames.ChangelogFieldName)
                {
                    // Replace the changelog with our complete paginated data
                    writer.WritePropertyName(JiraFieldNames.ChangelogFieldName);
                    writer.WriteStartObject();

                    writer.WriteNumber(JiraFieldNames.StartAtFieldName, 0);
                    writer.WriteNumber(JiraFieldNames.MaxResultsFieldName, changelogHistories.Count);
                    writer.WriteNumber(JiraFieldNames.TotalFieldName, entriesInAll);

                    writer.WritePropertyName(JiraFieldNames.HistoriesFieldName);
                    writer.WriteStartArray();
                    foreach (var history in changelogHistories)
                    {
                        history.WriteTo(writer);
                    }
                    writer.WriteEndArray();

                    writer.WriteEndObject();
                }
                else
                {
                    property.WriteTo(writer);
                }
            }

            // If there was no changelog property, add it
            if (!issueJson.TryGetProperty(JiraFieldNames.ChangelogFieldName, out _))
            {
                writer.WritePropertyName(JiraFieldNames.ChangelogFieldName);
                writer.WriteStartObject();

                writer.WriteNumber(JiraFieldNames.StartAtFieldName, 0);
                writer.WriteNumber(JiraFieldNames.MaxResultsFieldName, changelogHistories.Count);
                writer.WriteNumber(JiraFieldNames.TotalFieldName, entriesInAll);

                writer.WritePropertyName(JiraFieldNames.HistoriesFieldName);
                writer.WriteStartArray();
                foreach (var history in changelogHistories)
                {
                    history.WriteTo(writer);
                }
                writer.WriteEndArray();

                writer.WriteEndObject();
            }

            writer.WriteEndObject();
            writer.Flush();

            return JsonDocument.Parse(stream.ToArray()).RootElement;
        }

        private async Task SetStoredFieldKeys(HttpClient client, int workTrackingSystemConnectionId)
        {
            // Several teams and portfolios sharing one connection refresh at the same time, so this
            // cache is read and written from more than one thread at once. Checking for the key and
            // then adding it left a window where two refreshes both added it, and a plain dictionary
            // can corrupt its own storage while two threads resize it - after which a lookup fails to
            // find a key that was written moments earlier.
            var connectionSpecificMapping = FieldNames.GetOrAdd(
                workTrackingSystemConnectionId,
                _ => new ConcurrentDictionary<string, string>
                {
                    [JiraFieldNames.FlaggedName] = string.Empty,
                    [JiraFieldNames.RankName] = string.Empty,
                    [JiraFieldNames.EpicLinkFieldName] = string.Empty,
                    [JiraFieldNames.ParentLinkFieldName] = string.Empty,
                });

            if (!string.IsNullOrEmpty(connectionSpecificMapping[JiraFieldNames.RankName]) &&
                !string.IsNullOrEmpty(connectionSpecificMapping[JiraFieldNames.FlaggedName]))
            {
                return;
            }

            var customFields = await GetCustomFieldMappings(client, [JiraFieldNames.NamePropertyName],
                [JiraFieldNames.RankName, JiraFieldNames.FlaggedName, JiraFieldNames.EpicLinkFieldName, JiraFieldNames.ParentLinkFieldName]);

            connectionSpecificMapping[JiraFieldNames.FlaggedName] = customFields[JiraFieldNames.FlaggedName];
            connectionSpecificMapping[JiraFieldNames.RankName] = customFields[JiraFieldNames.RankName];
            connectionSpecificMapping[JiraFieldNames.EpicLinkFieldName] = customFields[JiraFieldNames.EpicLinkFieldName];
            connectionSpecificMapping[JiraFieldNames.ParentLinkFieldName] = customFields[JiraFieldNames.ParentLinkFieldName];
        }

        private async Task<Dictionary<string, string>> GetCustomFieldMappings(HttpClient jiraClient, string[] propertyIdentifiers,
            IEnumerable<string> customFields)
        {
            const string url = JiraRestRoutes.Field;

            var response = await jiraClient.GetAsync(url);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw RefusedFieldList(new JiraRefusal(response.StatusCode, responseBody));
            }

            var jsonResponse = JsonDocument.Parse(responseBody);

            var customFieldMappings = new Dictionary<string, string>();

            foreach (var customField in customFields.Distinct())
            {
                var customFieldId = string.Empty;

                foreach (var propertyIdentifier in propertyIdentifiers)
                {
                    customFieldId = GetIdForCustomFieldByProperty(customField, propertyIdentifier, jsonResponse);

                    if (!string.IsNullOrEmpty(customFieldId))
                    {
                        break;
                    }
                }

                customFieldMappings.Add(customField, customFieldId);
            }

            return customFieldMappings;
        }

        private static string GetIdForCustomFieldByProperty(string customField, string propertyIdentifier, JsonDocument allFields)
        {
            // Jira Data Center's field list has no "key" on any field, so a field that simply does not
            // carry the property being read has to count as "no match here" - reading it as an error made
            // every unmatched field reference an unhandled exception on that deployment.
            var elements = allFields.RootElement.EnumerateArray()
                .Where(f => f.TryGetProperty(propertyIdentifier, out var propertyValue)
                    && string.Equals(
                        propertyValue.GetString(),
                        customField,
                        StringComparison.OrdinalIgnoreCase))
                .ToList();

            var element = new JsonElement();

            switch (elements.Count)
            {
                case 0:
                    // No Match - Return
                    return string.Empty;
                case 1:
                    // Exactly one match - yaaay
                    element = elements[0];
                    break;
                case > 1:
                    // Multiple matches - prefer non-plugin system types
                    var nonPluginField = elements.FirstOrDefault(f =>
                    {
                        if (!f.TryGetProperty("schema", out var schema) ||
                            !schema.TryGetProperty("custom", out var custom))
                        {
                            return false;
                        }

                        var customType = custom.GetString() ?? "";
                        return !customType.Contains("plugin.system.customfieldtypes");
                    });

                    element = nonPluginField.ValueKind != JsonValueKind.Undefined
                        ? nonPluginField
                        : elements[0];
                    break;
            }

            if (element.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            {
                return string.Empty;
            }

            if (element.TryGetProperty(JiraFieldNames.IdPropertyName, out var idProperty))
            {
                return idProperty.GetString() ?? string.Empty;
            }

            return string.Empty;
        }

        private static WorkItemBase CreateWorkItemFromJiraIssue(
            Issue issue, UnitOnItsConnection workItemQueryOwner, Dictionary<string, ResolvedReference> customFieldReferences, string ownParentFieldName, ParentNarrowing narrowing)
        {
            var state = issue.State
                ?? throw new InvalidOperationException($"Issue {issue.Key} reached the work item factory without a state.");

            var url = $"{SiteAddressOf(workItemQueryOwner.Connection)}/browse/{issue.Key}";

            var additionalFieldDefs = workItemQueryOwner.Connection.AdditionalFieldDefinitions;

            var workItem = new WorkItemBase
            {
                ReferenceId = issue.Key,
                Name = issue.Title,
                CreatedDate = issue.CreatedDate,
                LastChangedRemote = issue.Updated,
                ClosedDate = issue.ClosedDate,
                StartedDate = issue.StartedDate,
                Order = issue.Rank,
                Type = issue.IssueType,
                State = workItemQueryOwner.Unit.MapRawStateToMappedName(state),
                Url = url,
                Tags = issue.Labels,
                StateCategory = workItemQueryOwner.Unit.MapStateToStateCategory(state),
                SyncedTransitions = WorkItemStateTransitionMapper.MapToMappedStates(issue.StateTransitions, workItemQueryOwner.Unit),
                TransitionsAreItsWholeHistory = issue.HasItsWholeHistory,
            };

            PopulateAdditionalFieldValues(issue, workItem, additionalFieldDefs, customFieldReferences);

            workItem.ParentReadings = WhatEachParentSourceReads(issue, workItemQueryOwner, customFieldReferences, ownParentFieldName);

            ParentSourceSelector.HangUnder(workItem, workItem.ParentReadings, ParentSourceSelector.ChooseProvisionally(workItem.ParentReadings, narrowing));

            return workItem;
        }

        private static ParentReadings WhatEachParentSourceReads(
            Issue issue,
            UnitOnItsConnection workItemQueryOwner,
            Dictionary<string, ResolvedReference> customFieldReferences,
            string ownParentFieldName)
        {
            ParentReading WhatItReads(ParentSourceEntry entry)
                => entry.Kind == ParentSourceKind.TrackerParent
                    ? TheOwnParentReading(issue, ownParentFieldName)
                    : WhatTheAdditionalFieldReads(
                        issue, WhatTheNamedAdditionalFieldResolvedTo(workItemQueryOwner, entry.AdditionalFieldDefinitionId, customFieldReferences));

            var positions = workItemQueryOwner.TheEffectiveParentSources().Entries
                .Select(entry => new ParentReadingAt(entry, WhatItReads(entry)));

            return ParentReadings.Of([.. positions]);
        }

        /// <summary>
        /// The key Jira names, and when it names none, what the instance keeps in its parent field. Which
        /// deployment this is never enters into it: that field is looked up by name against the ordinary
        /// field list, so an instance of either kind that defines one under that name is read the same way.
        /// </summary>
        private static ParentReading TheOwnParentReading(Issue issue, string ownParentFieldName)
        {
            var key = string.IsNullOrEmpty(issue.ParentKey) ? issue.Fields.GetFieldValue(ownParentFieldName) : issue.ParentKey;

            return string.IsNullOrEmpty(key) ? ParentReading.NoValue : ParentReading.TrackersOwn(key);
        }

        /// <summary>
        /// An entry matching nothing on the instance reads like an empty field, which is ordinary, so it would
        /// go unnoticed unless it is said. Without an answer from the link type list a name no field carries may
        /// still be a link type, and saying it matched nothing would send somebody after a mistake that is not
        /// there.
        /// </summary>
        private static List<RefreshFinding> WhatReadingTheParentSourcesFound(
            UnitOnItsConnection workItemQueryOwner, ParentReadings readings, IssueLinkTypeListing linkTypes)
        {
            if (WhatTheLinkTypeListAnswered(linkTypes) is not null)
            {
                return [];
            }

            var lastPosition = readings.Positions.Count - 1;

            return
            [
                .. readings.Positions
                    .Select((position, index) => (position.Source, position.Reading.Kind, HadANextSource: index < lastPosition))
                    .Where(entry => entry.Kind == ParentReadingKind.CannotBeRead)
                    .Select(entry => new RefreshFinding(
                        RefreshFindingKind.ParentSourceMatchedNothing,
                        RefreshFindingSetting.ParentOverrideField,
                        AdditionalFieldDefinition.NameShownIn(workItemQueryOwner.Connection, entry.Source.AdditionalFieldDefinitionId),
                        [],
                        entry.HadANextSource)),
            ];
        }

        /// <summary>
        /// Links read as links even when none of them matched, because the field showing a link entry's key
        /// is found by that kind, and a record that lost its last link must stop showing the old key.
        /// </summary>
        private static ParentReading WhatTheAdditionalFieldReads(Issue issue, ResolvedReference reference)
        {
            if (reference.ResolvedToNothing)
            {
                return ParentReading.CannotBeRead;
            }

            if (reference.NamesALinkType)
            {
                return ParentReading.LinkCandidates(issue.Fields.ResolveParentFromLinks(reference.LinkTypeName, reference.Direction, issue.StandingLinks));
            }

            var value = issue.Fields.GetFieldValue(reference.FieldId);

            return string.IsNullOrEmpty(value) ? ParentReading.NoValue : ParentReading.FieldValue(value);
        }

        /// <summary>
        /// What the Additional Field a setting names - an entry of the parent sources, or a Portfolio's
        /// Dependency Field - turned out to be on this instance: a field, a link type, or nothing. Reading an issue is
        /// static and fetches nothing, so the resolution it needs travels in with the references it is
        /// already handed.
        /// </summary>
        private static ResolvedReference WhatTheNamedAdditionalFieldResolvedTo(
            UnitOnItsConnection workItemQueryOwner, int? namedDefinitionId, Dictionary<string, ResolvedReference> customFieldReferences)
        {
            var named = TheDefinitionNamed(workItemQueryOwner, namedDefinitionId);

            return named is not null && customFieldReferences.TryGetValue(named.Reference, out var resolved)
                ? resolved
                : ResolvedReference.Nothing;
        }

        private static AdditionalFieldDefinition? TheDefinitionNamed(UnitOnItsConnection workItemQueryOwner, int? namedDefinitionId)
            => workItemQueryOwner.Connection.AdditionalFieldDefinitions
                .Find(definition => definition.Id == namedDefinitionId);

        /// <summary>
        /// The resolved key of the field this instance keeps an item's parent in, for a list that holds the
        /// tracker's own parent. A Team and a Portfolio keep their parents in different fields. A list without
        /// the own parent never reads that parent, so the field is not looked up.
        /// </summary>
        private static string TheFieldBehindTheListedOwnParent(UnitOnItsConnection owner, string parentFieldName)
            => ParentSourceSelector.ReadsTheTrackersOwnParent(owner.TheEffectiveParentSources())
                ? FieldNames[owner.Connection.Id][parentFieldName]
                : string.Empty;

        private static void PopulateAdditionalFieldValues(Issue issue, WorkItemBase workItem, List<AdditionalFieldDefinition> additionalFieldDefs, Dictionary<string, ResolvedReference> customFields)
        {
            foreach (var fieldDef in additionalFieldDefs)
            {
                var resolved = customFields[fieldDef.Reference];

                // A reference naming a link type names no field, so there is no value on the issue to
                // carry - what it says is read off the issue's links instead.
                var value = resolved.NamesALinkType ? string.Empty : issue.Fields.GetFieldValue(resolved.FieldId);
                workItem.AdditionalFieldValues[fieldDef.Id] = value;
            }
        }

        /// <summary>
        /// Reading work items only needs what each reference resolved to. Validating a connection also has to
        /// say what the instance offered, so the link types read along the way are carried back out rather
        /// than asked for a second time.
        /// </summary>
        private async Task<AdditionalFieldResolution> ResolveTheAdditionalFieldReferences(
            WorkTrackingSystemConnection connection, LinkTypesMayAnswer mayAnswer)
        {
            var client = await GetJiraRestClientAsync(connection);
            var additionalFieldDefinitions = connection.AdditionalFieldDefinitions;

            var fieldIds = await GetCustomFieldMappings(client,
                [JiraFieldNames.NamePropertyName, JiraFieldNames.IdPropertyName, JiraFieldNames.KeyPropertyName],
                additionalFieldDefinitions.Select(x => x.Reference));

            var customFieldReferences = fieldIds.ToDictionary(
                resolved => resolved.Key,
                resolved => string.IsNullOrEmpty(resolved.Value)
                    ? ResolvedReference.Nothing
                    : ResolvedReference.AField(resolved.Value));

            var listing = await ResolveWhatTheFieldListMissedAgainstLinkTypes(connection, client, customFieldReferences, mayAnswer);

            return new AdditionalFieldResolution(customFieldReferences, listing);
        }

        /// <summary>
        /// An administrator can name an issue link type in the box that takes a field name. The field list
        /// is asked first and keeps precedence, so an instance defining both a field and a link type of one
        /// name behaves exactly as it did before and nothing already configured changes meaning underneath
        /// anybody. Only what the field list left unresolved is looked for here, which is also what keeps an
        /// instance with nothing unresolved from paying for a second call.
        /// </summary>
        private async Task<IssueLinkTypeListing> ResolveWhatTheFieldListMissedAgainstLinkTypes(
            WorkTrackingSystemConnection connection, HttpClient jiraClient,
            Dictionary<string, ResolvedReference> customFieldReferences, LinkTypesMayAnswer mayAnswer)
        {
            var referencesThatResolvedToNothing = ReferencesThatResolvedToNothing(customFieldReferences);

            if (mayAnswer == LinkTypesMayAnswer.WhatAnAdministratorTyped)
            {
                referencesThatResolvedToNothing.RemoveAll(reference => NobodyTypedTheReference(connection, reference));
            }

            if (referencesThatResolvedToNothing.Count == 0)
            {
                return IssueLinkTypeListing.NeverAsked;
            }

            await RefuseUnlessTheCredentialIsStillAccepted(connection, jiraClient);

            var listing = await TheIssueLinkTypesOf(connection, jiraClient);

            // Each type is asked once, whole, rather than each of its labels in turn. A stock Jira instance
            // ships a type reading "relates to" in both directions, and counting labels would make that one
            // type look like two candidates and go unresolved on a correct configuration. Two genuinely
            // different types answering is a tie that stays undecided: choosing either would quietly read
            // the wrong links.
            foreach (var reference in referencesThatResolvedToNothing)
            {
                var answeringTypes = listing.Types.FindAll(linkType => linkType.AnswersTo(reference));

                if (answeringTypes.Count == 1)
                {
                    var answeringType = answeringTypes[0];
                    customFieldReferences[reference] = ResolvedReference.ALinkType(
                        answeringType.Name,
                        answeringType.DirectionReadFrom(reference),
                        answeringType.DependencyDirectionReadFrom(reference),
                        [answeringType.Outward, answeringType.Inward]);
                }
            }

            return listing;
        }

        /// <summary>
        /// Stops the refresh when Jira has stopped accepting the credential it signs in with. It does not
        /// say so by refusing - it answers as it would answer a stranger, and a stranger is shown no issue
        /// link types - so an empty list would resolve every reference to nothing, every record would come
        /// back with no parent, and a record handed back overwrites the parent already stored for it. The
        /// hierarchy would be emptied by an expired token, and what was left would look exactly like
        /// correct data. Handing back nothing at all leaves the last good answer standing.
        /// </summary>
        private async Task RefuseUnlessTheCredentialIsStillAccepted(WorkTrackingSystemConnection connection, HttpClient jiraClient)
        {
            if (connectionsWhoseCredentialWasAccepted.ContainsKey(connection.Id))
            {
                return;
            }

            var response = await jiraClient.GetAsync(JiraRestRoutes.Myself);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Jira no longer accepts the credential for connection {ConnectionName} - {Endpoint} answered {StatusCode}. "
                    + "This refresh was stopped, because an issue link type list read without being signed in comes back empty "
                    + "and would have cleared every parent it could not see.",
                    connection.Name,
                    JiraRestRoutes.Myself,
                    (int)response.StatusCode);

                throw new JiraReadException(ConnectionValidationResult.Failure(
                    "credential_no_longer_accepted",
                    $"Jira no longer accepts the credential this connection signs in with, so the refresh was stopped "
                    + $"before it could read anything that depends on it. Jira answered {(int)response.StatusCode} "
                    + $"({response.StatusCode}). Nothing Lighthouse already holds was changed. Update the API token on "
                    + "this connection to start refreshing again.",
                    $"GET {JiraRestRoutes.Myself} answered {(int)response.StatusCode} {response.StatusCode}.",
                    JiraWorkTrackingOptionNames.ApiToken));
            }

            connectionsWhoseCredentialWasAccepted[connection.Id] = true;
        }

        /// <summary>
        /// What this instance calls its issue link types, read once however many fetches the refresh goes
        /// on to make. A connection using this feature has a reference the field list cannot resolve by
        /// definition, so without this every fetch of every cycle pays a round trip for an answer that
        /// changes about once a year.
        /// </summary>
        private async Task<IssueLinkTypeListing> TheIssueLinkTypesOf(WorkTrackingSystemConnection connection, HttpClient jiraClient)
        {
            if (linkTypesReadThisRefresh.TryGetValue(connection.Id, out var alreadyRead))
            {
                return alreadyRead;
            }

            var listing = await GetIssueLinkTypes(jiraClient);
            linkTypesReadThisRefresh[connection.Id] = listing;

            return listing;
        }

        private async Task<IssueLinkTypeListing> GetIssueLinkTypes(HttpClient jiraClient)
        {
            var response = await jiraClient.GetAsync(JiraRestRoutes.IssueLinkType);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                // Reading work items carries on with the reference unresolved, which is what it already was a
                // moment ago. Only validating a connection has anything to say about the refusal itself, so it
                // is carried back rather than thrown.
                logger.LogInformation(
                    "Jira refused the issue link type list with {StatusCode}. Body: {Body}",
                    response.StatusCode,
                    responseBody);

                return IssueLinkTypeListing.Refused(response.StatusCode);
            }

            var linkTypes = TheLinkTypesIn(responseBody);

            if (linkTypes is null)
            {
                logger.LogInformation(
                    "Jira answered the issue link type list with {StatusCode}, in a shape Lighthouse could not read. Body: {Body}",
                    response.StatusCode,
                    responseBody);

                return IssueLinkTypeListing.NotUnderstood;
            }

            return IssueLinkTypeListing.Of(linkTypes);
        }

        /// <summary>
        /// Nothing, rather than an empty list, when the reply is not the envelope this endpoint is expected to
        /// answer with. The two must not be confused: an empty list is read as an instance whose credential was
        /// shown nothing, and saying that about a reply nobody could parse sends an administrator to revoke a
        /// working token. Jira Data Center's answer here has never been seen - no instance was available to
        /// record it from - and its field list already differs from Cloud's, so an unrecognised body is the
        /// likeliest way this ever meets that deployment.
        /// </summary>
        private static List<JiraIssueLinkType>? TheLinkTypesIn(string responseBody)
        {
            JsonDocument answer;

            try
            {
                answer = JsonDocument.Parse(responseBody);
            }
            catch (JsonException)
            {
                return null;
            }

            using (answer)
            {
                if (answer.RootElement.ValueKind != JsonValueKind.Object
                    || !answer.RootElement.TryGetProperty(LinkTypesProperty, out var linkTypesElement)
                    || linkTypesElement.ValueKind != JsonValueKind.Array)
                {
                    return null;
                }

                var linkTypes = new List<JiraIssueLinkType>();

                foreach (var linkType in linkTypesElement.EnumerateArray())
                {
                    if (linkType.TryGetProperty(JiraFieldNames.NamePropertyName, out var name)
                        && name.GetString() is { Length: > 0 } linkTypeName)
                    {
                        linkTypes.Add(new JiraIssueLinkType(
                            linkTypeName,
                            LabelOf(linkType, InwardLabelProperty),
                            LabelOf(linkType, OutwardLabelProperty)));
                    }
                }

                return linkTypes;
            }
        }

        private static string LabelOf(JsonElement linkType, string labelProperty)
            => linkType.TryGetProperty(labelProperty, out var label)
                ? label.GetString() ?? string.Empty
                : string.Empty;

        private static List<string> ReferencesThatResolvedToNothing(Dictionary<string, ResolvedReference> references)
            => references
                .Where(reference => reference.Value.ResolvedToNothing)
                .Select(reference => reference.Key)
                .ToList();

        /// <summary>
        /// A reference nobody filled in anywhere. Lighthouse registers a field of its own on every Jira
        /// connection and works out that field's reference for itself, so an issue link type can never be
        /// what such a reference meant.
        /// </summary>
        private static bool NobodyTypedTheReference(WorkTrackingSystemConnection connection, string reference)
            => !connection.AdditionalFieldDefinitions.Exists(
                definition => !definition.IsPredefined && definition.Reference == reference);

        /// <summary>
        /// Which unresolved references are worth asking an instance for its issue link types about.
        /// Looking one up costs a round trip and, before it, a probe that stops the refresh outright when
        /// the token has expired - so a refresh asks only about references somebody typed, or a Team that
        /// configured nothing pays both on every cycle, and a dead credential breaks refreshes on
        /// instances that never touched any of this. An administrator pressing Validate is asking about
        /// every reference on the connection and is waiting for the answer, so that one call asks about
        /// all of them.
        /// </summary>
        private enum LinkTypesMayAnswer
        {
            WhatAnAdministratorTyped,
            EveryReferenceLeftUnresolved,
        }

        /// <summary>
        /// A link type shows an administrator three phrases - its name, and what a link reads as in each
        /// direction - and each of the three can be renamed on its own, so any of them is what someone
        /// might type where a field name goes.
        /// </summary>
        private sealed record JiraIssueLinkType(string Name, string Inward, string Outward)
        {
            public bool AnswersTo(string reference)
                => Reads(Name, reference) || Reads(Inward, reference) || Reads(Outward, reference);

            /// <summary>
            /// The phrase one end reads as says which way the parent lies; the name says nothing about it,
            /// and wins when it is also one of the phrases, because a type may be named the word its outward
            /// end reads, as Jira's stock Blocks type is ('blocks'). A phrase both ends share points nowhere
            /// either.
            /// </summary>
            public LinkDirection DirectionReadFrom(string reference)
            {
                var readsInward = Reads(Inward, reference);
                var readsOutward = Reads(Outward, reference);

                if (Reads(Name, reference) || readsInward == readsOutward)
                {
                    return LinkDirection.Both;
                }

                return readsInward ? LinkDirection.Inward : LinkDirection.Outward;
            }

            /// <summary>
            /// A Dependency Field has to say which end waits, and the both-ways finding tells the administrator
            /// to type one end's phrase. On Jira's stock Blocks type that phrase, 'blocks', is also the type's
            /// name, so letting the name win would send them straight back to the same finding. Here a phrase
            /// typed exactly as Jira writes it picks its end first; anything less exact is read as above.
            /// </summary>
            public LinkDirection DependencyDirectionReadFrom(string reference)
            {
                var typedAsTheInwardEndReads = ReadsExactly(Inward, reference);
                var typedAsTheOutwardEndReads = ReadsExactly(Outward, reference);

                if (typedAsTheInwardEndReads != typedAsTheOutwardEndReads)
                {
                    return typedAsTheInwardEndReads ? LinkDirection.Inward : LinkDirection.Outward;
                }

                return DirectionReadFrom(reference);
            }

            private static bool ReadsExactly(string label, string reference)
                => label.Length > 0 && string.Equals(label, reference, StringComparison.Ordinal);

            private static bool Reads(string label, string reference)
                => label.Length > 0 && string.Equals(label, reference, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// What the instance answered when asked for its link types. Four things reach this as an empty list -
        /// an instance that defines none, one that would not show them to this caller, one that refused the
        /// question, and one whose reply could not be read - and each sends the administrator somewhere else,
        /// so which of them happened is carried alongside rather than guessed at from the list being empty.
        /// </summary>
        private sealed record IssueLinkTypeListing(
            List<JiraIssueLinkType> Types, HttpStatusCode? RefusedWith, bool WasNotUnderstood)
        {
            public static IssueLinkTypeListing NeverAsked => new([], null, false);

            public static IssueLinkTypeListing NotUnderstood => new([], null, true);

            public static IssueLinkTypeListing Refused(HttpStatusCode status) => new([], status, false);

            public static IssueLinkTypeListing Of(List<JiraIssueLinkType> types) => new(types, null, false);

            public List<string> Names => Types.ConvertAll(linkType => linkType.Name);
        }

        /// <summary>
        /// What each Additional Field reference resolved to, alongside what the instance offered while
        /// resolving them. The listing is empty both when the instance named no link types and when nothing
        /// was left for the link types to answer, which is why only a resolution carrying a reference that
        /// resolved to nothing may read anything into it.
        /// </summary>
        private sealed record AdditionalFieldResolution(
            Dictionary<string, ResolvedReference> References,
            IssueLinkTypeListing LinkTypes);

        /// <summary>
        /// What one Additional Field reference turned out to name on this instance. The box takes a field
        /// name and an administrator may type a link type into it instead, and the two are read in
        /// entirely different places - so which of them arrived is carried here rather than left to be
        /// guessed from a bare string that looks the same either way. A link type is carried by its name,
        /// which loses the phrase that was typed, so which end that phrase pointed at travels beside it, and
        /// so do the phrases its two ends read as, which are what an administrator chooses between when the
        /// one typed points at neither. A parent and a dependency read that end by different rules, so each
        /// carries its own.
        /// </summary>
        private readonly record struct ResolvedReference(
            string FieldId, string LinkTypeName, LinkDirection Direction, LinkDirection DependencyDirection, IReadOnlyList<string> PhrasesOfItsEnds)
        {
            public static ResolvedReference Nothing => new(string.Empty, string.Empty, LinkDirection.Both, LinkDirection.Both, []);

            public static ResolvedReference AField(string fieldId) => new(fieldId, string.Empty, LinkDirection.Both, LinkDirection.Both, []);

            public static ResolvedReference ALinkType(
                string linkTypeName, LinkDirection direction, LinkDirection dependencyDirection, IReadOnlyList<string> phrasesOfItsEnds)
                => new(string.Empty, linkTypeName, direction, dependencyDirection, phrasesOfItsEnds);

            public bool NamesALinkTypeWhoseWaitingEndIsUnclear => NamesALinkType && DependencyDirection == LinkDirection.Both;

            public bool NamesALinkTypeWhoseWaitingEndIsClear => NamesALinkType && DependencyDirection != LinkDirection.Both;

            public bool NamesALinkType => LinkTypeName.Length > 0;

            public bool ResolvedToNothing => FieldId.Length == 0 && LinkTypeName.Length == 0;
        }

        private async Task<IEnumerable<Issue>> GetIssuesByQuery(UnitOnItsConnection workItemQueryOwner, string jqlQuery, CancellationToken cancellationToken, int? maxResultsOverride = null)
        {
            logger.LogDebug("Getting Issues by JQL Query: '{Query}'", jqlQuery);
            var client = await GetJiraRestClientAsync(workItemQueryOwner.Connection);

            var deployment = await GetDeploymentType(client, workItemQueryOwner.Connection);

            await SetStoredFieldKeys(client, workItemQueryOwner.Connection.Id);

            var readFor = ReadForOwnerOf(workItemQueryOwner, maxResultsOverride);
            var connectionId = workItemQueryOwner.Connection.Id;

            // A list Jira refuses has to stop the refresh before the first page of issues is asked for.
            await OriginalNamesOf(client, deployment, connectionId, readFor, cancellationToken);

            Task<JiraOriginalNames> NamesCovering(IReadOnlyList<JsonElement> page)
                => OriginalNamesCoveringOrThrow(client, deployment, connectionId, readFor, page, cancellationToken);

            if (deployment == JiraDeployment.Cloud)
            {
                return await GetIssuesByQueryFromCloud(client, workItemQueryOwner, jqlQuery, maxResultsOverride, NamesCovering, cancellationToken);
            }

            return await GetIssuesByQueryFromDataCenter(client, workItemQueryOwner, jqlQuery, maxResultsOverride, NamesCovering, cancellationToken);
        }

        /// <summary>
        /// The names to read a page of issues with. An id Jira reports but its lists lack may simply be newer
        /// than the lists were when they were read, so the lists are read once more; an id still missing after
        /// that stops the refresh, because the only name left to give it is a translated one.
        /// </summary>
        private async Task<JiraOriginalNames> OriginalNamesCoveringOrThrow(
            HttpClient client, JiraDeployment deployment, int connectionId, JiraReadException.ReadFor readFor, IReadOnlyList<JsonElement> page, CancellationToken cancellationToken)
        {
            var (names, missingStatusIds, missingIssueTypeIds) = await NamesAndTheIdsStillMissing(client, deployment, connectionId, readFor, page, cancellationToken);

            if (missingStatusIds.Count > 0)
            {
                throw LoggedAsError(JiraReadException.StatusIdNotInList(readFor, missingStatusIds[0]));
            }

            if (missingIssueTypeIds.Count > 0)
            {
                throw LoggedAsError(JiraReadException.IssueTypeIdNotInList(readFor, missingIssueTypeIds[0]));
            }

            return names;
        }

        private JiraReadException LoggedAsError(JiraReadException refused)
        {
            logger.LogError("{Detail}", refused.Verdict.TechnicalDetails);
            return refused;
        }

        /// <summary>
        /// Looks the page's status and type ids up, and when some are missing reads the list they are missing from
        /// again - each list at most once per connection for the life of this connector - before answering which ids are still missing.
        /// </summary>
        private async Task<(JiraOriginalNames Names, IReadOnlyList<string> MissingStatusIds, IReadOnlyList<string> MissingIssueTypeIds)> NamesAndTheIdsStillMissing(
            HttpClient client, JiraDeployment deployment, int connectionId, JiraReadException.ReadFor readFor, IReadOnlyList<JsonElement> page, CancellationToken cancellationToken)
        {
            var statusIds = page.Select(issue => IdOfField(issue, JiraFieldNames.StatusFieldName)).ToList();
            var issueTypeIds = page.Select(issue => IdOfField(issue, JiraFieldNames.IssueTypeFieldName)).ToList();

            return await NamesAndTheIdsStillMissing(client, deployment, connectionId, readFor, new IdsToLookUp(statusIds, issueTypeIds), cancellationToken);
        }

        private async Task<(JiraOriginalNames Names, IReadOnlyList<string> MissingStatusIds, IReadOnlyList<string> MissingIssueTypeIds)> NamesAndTheIdsStillMissing(
            HttpClient client, JiraDeployment deployment, int connectionId, JiraReadException.ReadFor readFor, IdsToLookUp ids, CancellationToken cancellationToken,
            OriginalNameLists lists = OriginalNameLists.Both)
        {
            var names = await OriginalNamesOf(client, deployment, connectionId, readFor, cancellationToken, lists);
            var missingStatusIds = names.StatusIdsItDoesNotKnow(ids.StatusIds);
            var missingIssueTypeIds = names.IssueTypeIdsItDoesNotKnow(ids.IssueTypeIds);

            var listsMissingAnId = (missingStatusIds.Count > 0 ? OriginalNameLists.Statuses : OriginalNameLists.None)
                | (missingIssueTypeIds.Count > 0 ? OriginalNameLists.IssueTypes : OriginalNameLists.None);

            var listsToReadAgain = ListsNotYetReadAgain(connectionId, lists) & listsMissingAnId;

            if (listsToReadAgain == OriginalNameLists.None)
            {
                return (names, missingStatusIds, missingIssueTypeIds);
            }

            ForgetForReadingAgain(connectionId, listsToReadAgain);

            names = await OriginalNamesOf(client, deployment, connectionId, readFor, cancellationToken, lists);

            return (names, names.StatusIdsItDoesNotKnow(ids.StatusIds), names.IssueTypeIdsItDoesNotKnow(ids.IssueTypeIds));
        }

        private OriginalNameLists ListsNotYetReadAgain(int connectionId, OriginalNameLists lists)
        {
            var notYetReadAgain = OriginalNameLists.None;

            if (lists.HasFlag(OriginalNameLists.Statuses) && !connectionsWhoseStatusListWasReadAgain.ContainsKey(connectionId))
            {
                notYetReadAgain |= OriginalNameLists.Statuses;
            }

            if (lists.HasFlag(OriginalNameLists.IssueTypes) && !connectionsWhoseIssueTypeListWasReadAgain.ContainsKey(connectionId))
            {
                notYetReadAgain |= OriginalNameLists.IssueTypes;
            }

            return notYetReadAgain;
        }

        private void ForgetForReadingAgain(int connectionId, OriginalNameLists lists)
        {
            if (lists.HasFlag(OriginalNameLists.Statuses))
            {
                connectionsWhoseStatusListWasReadAgain[connectionId] = true;
                statusNamesReadThisRefresh.TryRemove(connectionId, out _);
            }

            if (lists.HasFlag(OriginalNameLists.IssueTypes))
            {
                connectionsWhoseIssueTypeListWasReadAgain[connectionId] = true;
                issueTypeNamesReadThisRefresh.TryRemove(connectionId, out _);
            }
        }

        private static string? IdOfField(JsonElement jsonIssue, string fieldName)
            => jsonIssue.TryGetProperty(JiraFieldNames.FieldsFieldName, out var fields)
                && fields.ValueKind == JsonValueKind.Object
                && fields.TryGetProperty(fieldName, out var field)
                && field.ValueKind == JsonValueKind.Object
                && field.TryGetProperty(JiraFieldNames.IdPropertyName, out var id)
                && id.ValueKind == JsonValueKind.String
                    ? id.GetString()
                    : null;

        private static JiraReadException.ReadFor ReadForOwnerOf(UnitOnItsConnection owner, int? maxResultsOverride)
        {
            if (maxResultsOverride.HasValue)
            {
                return JiraReadException.ReadFor.Validation;
            }

            return owner is PortfolioOnItsConnection ? JiraReadException.ReadFor.PortfolioRefresh : JiraReadException.ReadFor.TeamRefresh;
        }

        /// <summary>
        /// Jira Cloud answers a search in the language of the account behind the token, while the status and
        /// type lists also carry the untranslated name. Data Center does not translate, so it is read as
        /// reported. An instance that could not be identified is read like Cloud, since it may be one. The
        /// answer is kept for as long as this connector lives, which is one refresh; a list that could not be
        /// read is not kept, so the next call asks again.
        /// </summary>
        private async Task<JiraOriginalNames> OriginalNamesOf(
            HttpClient client, JiraDeployment deployment, int connectionId, JiraReadException.ReadFor readFor, CancellationToken cancellationToken,
            OriginalNameLists lists = OriginalNameLists.Both)
        {
            if (deployment == JiraDeployment.DataCenter)
            {
                return JiraOriginalNames.AsReported;
            }

            switch (lists)
            {
                case OriginalNameLists.Statuses:
                    return await StatusNamesOf(client, connectionId, readFor, cancellationToken);
                case OriginalNameLists.IssueTypes:
                    return await IssueTypeNamesOf(client, connectionId, readFor, cancellationToken);
                default:
                    var statuses = await StatusNamesOf(client, connectionId, readFor, cancellationToken);
                    var issueTypes = await IssueTypeNamesOf(client, connectionId, readFor, cancellationToken);

                    return JiraOriginalNames.Combining(statuses, issueTypes);
            }
        }

        private async Task<JiraOriginalNames> StatusNamesOf(
            HttpClient client, int connectionId, JiraReadException.ReadFor readFor, CancellationToken cancellationToken)
        {
            if (statusNamesReadThisRefresh.TryGetValue(connectionId, out var known))
            {
                return known;
            }

            using var list = await ReadList(client, JiraRestRoutes.Status, JiraReadException.StatusListRefused, readFor, cancellationToken);

            return statusNamesReadThisRefresh[connectionId] = JiraOriginalNames.FromStatusList(list.RootElement);
        }

        private async Task<JiraOriginalNames> IssueTypeNamesOf(
            HttpClient client, int connectionId, JiraReadException.ReadFor readFor, CancellationToken cancellationToken)
        {
            if (issueTypeNamesReadThisRefresh.TryGetValue(connectionId, out var known))
            {
                return known;
            }

            using var list = await ReadList(client, JiraRestRoutes.IssueType, JiraReadException.IssueTypeListRefused, readFor, cancellationToken);

            return issueTypeNamesReadThisRefresh[connectionId] = JiraOriginalNames.FromIssueTypeList(list.RootElement);
        }

        private readonly record struct IdsToLookUp(IReadOnlyList<string?> StatusIds, IReadOnlyList<string?> IssueTypeIds);

        [Flags]
        private enum OriginalNameLists { None = 0, Statuses = 1, IssueTypes = 2, Both = Statuses | IssueTypes }

        private async Task<JsonDocument> ReadList(
            HttpClient client,
            string route,
            Func<JiraReadException.ReadFor, HttpStatusCode, string, JiraReadException> refusal,
            JiraReadException.ReadFor readFor,
            CancellationToken cancellationToken)
        {
            var response = await client.GetAsync(route, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            var list = response.IsSuccessStatusCode ? ParseAsNonEmptyArray(body) : null;

            if (list is null)
            {
                var refused = refusal(readFor, response.StatusCode, body);
                refused.HowJiraAnswered = $"{(int)response.StatusCode} ({response.ReasonPhrase})";
                refused.AnsweredWithStatus = response.StatusCode;
                logger.LogError("{Detail}", refused.Verdict.TechnicalDetails);
                throw refused;
            }

            return list;
        }

        private static JsonDocument? ParseAsNonEmptyArray(string body)
        {
            try
            {
                var document = JsonDocument.Parse(body);

                if (document.RootElement.ValueKind == JsonValueKind.Array && document.RootElement.GetArrayLength() > 0)
                {
                    return document;
                }

                document.Dispose();
                return null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        // The search answer carries fewer entries than the history holds, so the dates worked out from it
        // could miss the move into Doing or out of Done.
        private bool ShouldFetchFullChangelog(JsonElement jsonIssue, string issueKey, out int totalChangelogs)
        {
            totalChangelogs = 0;

            if (!jsonIssue.TryGetProperty(JiraFieldNames.ChangelogFieldName, out var changelog)
                || !changelog.TryGetProperty(JiraFieldNames.TotalFieldName, out var totalProp))
            {
                return false;
            }

            totalChangelogs = totalProp.GetInt32();
            var needsFullChangelog = IssueFactory.HoldsOnlyPartOfItsHistory(changelog);

            if (needsFullChangelog)
            {
                logger.LogDebug("Issue {Key} has {Total} changelog entries and the search answer holds fewer, fetching complete changelog", issueKey, totalChangelogs);
            }

            return needsFullChangelog;
        }

        private static async Task<ChangelogReading> GetWholeChangelogFromDataCenter(
            HttpClient client, string issueKey, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var response = await client.GetAsync(JiraRestRoutes.IssueWithItsWholeChangelog(issueKey), cancellationToken);
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            using var document = JsonDocument.Parse(body);

            if (!document.RootElement.TryGetProperty(JiraFieldNames.ChangelogFieldName, out var changelog)
                || !changelog.TryGetProperty(JiraFieldNames.HistoriesFieldName, out var histories))
            {
                return new ChangelogReading([], null);
            }

            var entries = histories.EnumerateArray().Select(history => history.Clone()).ToList();
            int? reported = changelog.TryGetProperty(JiraFieldNames.TotalFieldName, out var total) && total.TryGetInt32(out var count)
                ? count
                : null;

            return new ChangelogReading(entries, reported);
        }

        // Each deployment reads the whole history its own way; what to do with the answer is decided here once.
        private async Task<JsonElement> WithItsWholeHistory(
            JsonElement jsonIssue, Func<string, Task<ChangelogReading>> readWholeHistory)
        {
            var issueKey = jsonIssue.GetProperty(JiraFieldNames.KeyPropertyName).GetString() ?? string.Empty;

            if (!ShouldFetchFullChangelog(jsonIssue, issueKey, out var totalChangelogs))
            {
                logger.LogDebug("Found Issue {Key} with {ChangelogCount} changelog entries from initial query", issueKey, totalChangelogs);
                return jsonIssue;
            }

            var reading = await readWholeHistory(issueKey);
            var reported = reading.EntriesJiraReported ?? totalChangelogs;
            logger.LogDebug("Found Issue {Key} with {ChangelogCount} complete changelog entries", issueKey, reading.Entries.Count);

            // The merged changelog keeps the total Jira reported, so a read that is still partial leaves the
            // issue marked as not holding its whole history.
            var stillMissing = Math.Max(reported, totalChangelogs) > reading.Entries.Count;
            if (stillMissing)
            {
                logger.LogDebug("Issue {Key} still holds {Held} of {Total} changelog entries after the full read, so it is dated from the partial history it holds", issueKey, reading.Entries.Count, Math.Max(reported, totalChangelogs));
            }

            return MergeChangelogIntoIssueJson(jsonIssue, reading.Entries, reported);
        }

        private async Task<IEnumerable<Issue>> GetIssuesByQueryFromDataCenter(HttpClient client, UnitOnItsConnection owner, string jqlQuery, int? maxResultsOverride, Func<IReadOnlyList<JsonElement>, Task<JiraOriginalNames>> namesCovering, CancellationToken cancellationToken)
        {
            var issues = new List<Issue>();
            var startAt = 0;
            var maxResults = maxResultsOverride ?? ResolveIssuesPerRequest(owner.Connection);
            var isLast = false;

            while (!isLast)
            {
                // Nearly all of a refresh's wall-clock is spent inside this loop, so a cancel that only bit
                // between phases would, on the full-fetch path, not bite at all.
                cancellationToken.ThrowIfCancellationRequested();

                // No field is named, which is what asks Data Center for its default set. An empty list is a
                // different ask, and Jira answers that one with issues that carry no field at all.
                var payload = JsonSerializer.Serialize(new
                {
                    jql = jqlQuery,
                    startAt,
                    maxResults,
                    expand = TheChangelogAsWell,
                });

                var response = await client.PostAsync(DataCenterSearchPath, AsJson(payload), cancellationToken);
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    throw RefusedTheQuery(jqlQuery, new JiraRefusal(response.StatusCode, responseBody));
                }

                using var jsonResponse = JsonDocument.Parse(responseBody);

                var maxResultActual = jsonResponse.RootElement.GetProperty("maxResults").GetInt32();
                var totalResultsActual = jsonResponse.RootElement.GetProperty("total").GetInt32();

                maxResults = maxResultActual;
                startAt += maxResults;
                isLast = maxResultsOverride.HasValue || totalResultsActual < startAt;

                var rankFieldName = FieldNames[owner.Connection.Id][JiraFieldNames.RankName];

                var page = jsonResponse.RootElement.GetProperty(JiraFieldNames.IssuesFieldName).EnumerateArray().ToList();
                var originalNames = await namesCovering(page);

                foreach (var jsonIssue in page)
                {
                    var issueToProcess = await WithItsWholeHistory(
                        jsonIssue, issueKey => GetWholeChangelogFromDataCenter(client, issueKey, cancellationToken));

                    issues.Add(issueFactory.CreateIssueFromJson(issueToProcess, owner.Unit, originalNames, rankFieldName));
                }
            }

            return issues;
        }

        /// <summary>
        /// Cloud is asked once and answered once. The endpoint this used to retry on is one Jira Cloud has
        /// removed, and it now answers "this API is gone" to every call, valid query or not - so retrying it
        /// could only ever replace the sentence naming what was wrong with a notice about an endpoint the
        /// operator never chose to call.
        /// </summary>
        private async Task<IEnumerable<Issue>> GetIssuesByQueryFromCloud(HttpClient client, UnitOnItsConnection owner, string jqlQuery, int? maxResultsOverride, Func<IReadOnlyList<JsonElement>, Task<JiraOriginalNames>> namesCovering, CancellationToken cancellationToken)
        {
            var issues = new List<Issue>();
            var rankFieldName = FieldNames[owner.Connection.Id][JiraFieldNames.RankName];

            var request = new CloudSearchRequest(
                jqlQuery,
                AllFields,
                ExpandChangelog: true,
                maxResultsOverride ?? ResolveIssuesPerRequest(owner.Connection),
                SinglePage: maxResultsOverride.HasValue);

            var originalNames = JiraOriginalNames.AsReported;

            var rejection = await WalkCloudSearchPages(
                client,
                request,
                async jsonIssue => issues.Add(await CreateIssueWithCompleteChangelog(client, jsonIssue, owner.Unit, rankFieldName, originalNames, cancellationToken)),
                cancellationToken,
                async page => originalNames = await namesCovering(page));

            if (rejection is not null)
            {
                throw RefusedTheQuery(jqlQuery, rejection);
            }

            return issues;
        }

        /// <summary>What Jira answered when it would not do what was asked: the status alone never says why.</summary>
        private sealed record JiraRefusal(HttpStatusCode StatusCode, string ResponseBody);

        private static StringContent AsJson(string payload) => new(payload, Encoding.UTF8, "application/json");

        /// <summary>
        /// The query and the whole answer, at a level a support bundle actually carries. A query Jira refuses
        /// cannot be diagnosed from anything else, and reading it off a debug log means asking the user to
        /// reproduce the failure with logging turned up.
        /// </summary>
        private void LogTheRefusal(string jqlQuery, JiraRefusal rejection)
            => logger.LogWarning(
                "Jira refused the query '{Query}' with {StatusCode}. Jira answered: {ResponseBody}",
                jqlQuery,
                (int)rejection.StatusCode,
                rejection.ResponseBody);

        private JiraQueryRejectedException RefusedTheQuery(string jqlQuery, JiraRefusal rejection)
        {
            LogTheRefusal(jqlQuery, rejection);

            return new JiraQueryRejectedException(ExplanationIn(rejection, jqlQuery), jqlQuery, rejection.StatusCode);
        }

        /// <summary>
        /// Jira would not hand over the list of fields on the instance. Logging the whole answer is what
        /// tells the two causes apart afterwards: an account that cannot browse any project gets a refusal
        /// from Jira in JSON, while a proxy cutting off the largest response Lighthouse asks for answers
        /// with an HTML page of its own.
        /// </summary>
        private JiraReadException RefusedFieldList(JiraRefusal refusal)
        {
            logger.LogWarning(
                "Jira would not return the field list: {StatusCode} ({Status}). Jira answered: {ResponseBody}",
                (int)refusal.StatusCode,
                refusal.StatusCode,
                refusal.ResponseBody);

            return JiraReadException.FieldListRefused(refusal.StatusCode, ExplanationWithNoQueryToName(refusal));
        }

        /// <summary>
        /// A refusal of a query Lighthouse sent. When Jira does not explain itself, what is left to report is
        /// the one thing Lighthouse knows and the reader does not: the query it asked with.
        /// </summary>
        private static string ExplanationIn(JiraRefusal rejection, string rejectedQuery)
        {
            if (WhatJiraSaidAbout(rejection) is { } jirasOwnSentence)
            {
                return jirasOwnSentence;
            }

            var query = WorkTrackingRefusedException.ShortEnoughToReport(rejectedQuery);

            return $"{WhatJiraAnswered(rejection)} without saying why. Lighthouse asked: {query}";
        }

        /// <summary>
        /// A refusal of the field list, which is asked for without a query - so there is nothing to name
        /// beyond the status, and announcing a query this path cannot then produce would only mislead.
        /// </summary>
        private static string ExplanationWithNoQueryToName(JiraRefusal refusal)
            => WhatJiraSaidAbout(refusal) ?? $"{WhatJiraAnswered(refusal)}.";

        /// <summary>
        /// Jira puts the sentence a user can act on in one of two places, and which one depends on what it
        /// objected to. A complaint about the request as a whole - an unparseable query, a permission the
        /// account is short of - comes back as sentences in errorMessages. A complaint about one named thing
        /// - a project, a status or a field that does not exist on the instance - comes back under errors,
        /// keyed by the name, with errorMessages present and empty. Either one is the whole answer whenever
        /// there is one. Null means nothing came back through here that Jira wrote: either it was something
        /// in front of Jira turning the request away before the query was ever read, which is the failure
        /// hardest to place and the one a bare status helps with least, or Jira refused without saying why.
        /// </summary>
        private static string? WhatJiraSaidAbout(JiraRefusal refusal)
        {
            try
            {
                using var json = JsonDocument.Parse(refusal.ResponseBody);

                // A body that parses but is not an object - a bare array, a quoted string, which is what a
                // gateway in front of Jira can answer with - has no properties to ask after, and asking
                // anyway throws instead of answering.
                if (json.RootElement.ValueKind != JsonValueKind.Object)
                {
                    return null;
                }

                return WhatJiraSaidAboutTheRequest(json.RootElement)
                    ?? WhatJiraSaidAboutOneNamedThing(json.RootElement);
            }
            catch (JsonException)
            {
                // Not every refusal comes back as JSON - a proxy in front of Jira can answer with anything.
                return null;
            }
        }

        private static string? WhatJiraSaidAboutTheRequest(JsonElement refusal)
            => refusal.TryGetProperty("errorMessages", out var errorMessages) && errorMessages.ValueKind == JsonValueKind.Array
                ? EverySentenceIn(errorMessages.EnumerateArray())
                : null;

        private static string? WhatJiraSaidAboutOneNamedThing(JsonElement refusal)
            => refusal.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object
                ? EverySentenceIn(errors.EnumerateObject().Select(named => named.Value))
                : null;

        /// <summary>
        /// Jira names one problem per sentence and can name several at once, so dropping all but the first
        /// would hide work still to do. Anything here that is not a sentence - a nested object, a number -
        /// is passed over rather than printed as one, because what comes back from here is shown to an
        /// operator as Jira's own words.
        /// </summary>
        private static string? EverySentenceIn(IEnumerable<JsonElement> answers)
        {
            var sentences = answers
                .Where(answer => answer.ValueKind == JsonValueKind.String)
                .Select(answer => answer.GetString())
                .Where(sentence => !string.IsNullOrWhiteSpace(sentence))
                .ToList();

            return sentences.Count > 0 ? string.Join(" ", sentences) : null;
        }

        private static string WhatJiraAnswered(JiraRefusal refusal)
            => $"Jira answered {(int)refusal.StatusCode} {refusal.StatusCode}";

        private async Task<Issue> CreateIssueWithCompleteChangelog(
            HttpClient client, JsonElement jsonIssue, IWorkItemQueryOwner owner, string rankFieldName, JiraOriginalNames originalNames, CancellationToken cancellationToken)
        {
            var issueToProcess = await WithItsWholeHistory(
                jsonIssue, issueKey => GetAllChangelogEntriesForIssue(client, issueKey, cancellationToken));

            return issueFactory.CreateIssueFromJson(issueToProcess, owner, originalNames, rankFieldName);
        }

        private sealed record CloudSearchRequest(string Jql, string Fields, bool ExpandChangelog, int PageLimit, bool SinglePage);

        /// <summary>
        /// One query's worth of the sweep, over whichever search endpoint this instance actually has. Cloud pages
        /// by handing back a token for the next page; Data Center has no such token and is walked by offset. Each
        /// endpoint answers 404 on the other deployment, so this is not a detail that can be hidden any deeper.
        /// Answers what Jira said when it rejected a page, and null when every page came back.
        /// </summary>
        private static Task<JiraRefusal?> WalkSweep(
            HttpClient client, JiraDeployment transport, string sweepQuery, int pageLimit, Func<JsonElement, Task> onIssue, CancellationToken cancellationToken)
            => transport == JiraDeployment.Cloud
                ? WalkCloudSearchPages(
                    client,
                    new CloudSearchRequest(sweepQuery, SweepFields, ExpandChangelog: false, pageLimit, SinglePage: false),
                    onIssue,
                    cancellationToken)
                : WalkDataCenterSearchOffsets(client, OrderedForOffsetPaging(sweepQuery), SweepFields, pageLimit, onIssue, cancellationToken);

        /// <summary>
        /// The one token-paged walk over Jira Cloud's search endpoint. Both the whole-query download and the
        /// identity sweep go through it, which is what keeps the two enumerating the same result set.
        /// Answers what Jira said when it rejects a page, and null when every page came back.
        /// </summary>
        private static async Task<JiraRefusal?> WalkCloudSearchPages(HttpClient client, CloudSearchRequest request, Func<JsonElement, Task> onIssue, CancellationToken cancellationToken, Func<IReadOnlyList<JsonElement>, Task>? onPage = null)
        {
            string? nextPageToken = null;
            var pageCount = 0;

            do
            {
                // One check per page, so a refresh told to stop stops after the round trip it is already
                // in rather than after the whole result set, which on a large team is minutes away.
                cancellationToken.ThrowIfCancellationRequested();

                var payload = CloudSearchBody(request, nextPageToken);

                var response = await client.PostAsync(CloudSearchPath, AsJson(payload), cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    return new JiraRefusal(response.StatusCode, body);
                }

                using var json = JsonDocument.Parse(body);

                var page = json.RootElement.GetProperty(JiraFieldNames.IssuesFieldName).EnumerateArray().ToList();

                if (onPage is not null)
                {
                    await onPage(page);
                }

                foreach (var jsonIssue in page)
                {
                    await onIssue(jsonIssue);
                }

                nextPageToken = json.RootElement.TryGetProperty("nextPageToken", out var tokenEl) ? tokenEl.GetString() : null;
                pageCount++;
            }
            while (!request.SinglePage && !string.IsNullOrEmpty(nextPageToken) && pageCount < MaxCloudSearchPages);

            return null;
        }

        /// <summary>The json body of one Cloud search page, carrying the token for every page after the first.</summary>
        private static string CloudSearchBody(CloudSearchRequest request, string? nextPageToken)
            => JsonSerializer.Serialize(new
            {
                jql = request.Jql,
                fields = request.Fields.Split(','),
                expand = request.ExpandChangelog ? CloudChangelogExpansion : null,
                maxResults = request.PageLimit,
                nextPageToken,
            }, CloudSearchBodyOptions);

        /// <summary>
        /// The offset walk over Jira Data Center's search endpoint, which has no page token: the only way to
        /// reach the next page is to ask for the offset after the one just read, and to keep asking until the
        /// offset has passed the total the instance reports back. The caller names the fields it needs and
        /// nothing else - naming no field at all would make Data Center return every one of them, which is the
        /// whole cost the sweep exists to avoid. Answers what Jira said when it rejects a page, leaving the
        /// caller to decide between falling back and failing, and null when every page came back.
        /// </summary>
        private static async Task<JiraRefusal?> WalkDataCenterSearchOffsets(
            HttpClient client, string jql, string fields, int pageLimit, Func<JsonElement, Task> onIssue, CancellationToken cancellationToken)
        {
            var startAt = 0;
            var pageSize = pageLimit;
            var total = int.MaxValue;

            while (startAt < total)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var payload = JsonSerializer.Serialize(new
                {
                    jql,
                    fields = fields.Split(','),
                    startAt,
                    maxResults = pageSize,
                });

                var response = await client.PostAsync(DataCenterSearchPath, AsJson(payload), cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    return new JiraRefusal(response.StatusCode, body);
                }

                using var json = JsonDocument.Parse(body);

                // Jira decides the page size, not the caller, and an instance that answered zero would leave the
                // offset exactly where it is - the same page asked for forever.
                pageSize = Math.Max(1, json.RootElement.GetProperty("maxResults").GetInt32());
                total = json.RootElement.GetProperty("total").GetInt32();
                startAt += pageSize;

                foreach (var jsonIssue in json.RootElement.GetProperty(JiraFieldNames.IssuesFieldName).EnumerateArray())
                {
                    await onIssue(jsonIssue);
                }
            }

            return null;
        }

        /// <summary>
        /// Offset paging asks Jira for "the issues at positions 500 to 549 of this answer", which only holds
        /// together if the answer stays in the same order between pages. Jira's default ordering does not:
        /// someone editing an issue while the walk is running can slide a record onto a page already read, so
        /// the sweep never sees it - and because removal is "stored minus swept", that deletes live work. An
        /// issue's key never changes, so ordering on it is an order no edit can disturb. Cloud walks by page
        /// token rather than by offset and has no such exposure, and neither does the full download.
        /// </summary>
        private static string OrderedForOffsetPaging(string jql) => $"{jql.TrimEnd()} {OrderByKeyword} key ASC";

        /// <summary>Names issues by key and nothing else - shared by the parent lookup and by the download of what moved.</summary>
        private static string PrepareIssueKeyQuery(IEnumerable<string> referenceIds)
            => string.Join(" OR ", referenceIds.Select(id => $"key = \"{id}\""));

        /// <summary>
        /// The one query a team's or a portfolio's records are ever asked for. The sweep and the whole download
        /// both come through here, and that is what keeps the two enumerating the same set: removal is "stored
        /// minus swept", so a sweep built from a query of its own would report as removed whatever the two
        /// disagreed about.
        ///
        /// An ordering the operator wrote comes off first. Their query is wrapped in brackets and the type,
        /// state and cutoff filters are hung off it, so an ordering left in would end up in the middle of an
        /// expression - which Jira rejects, and the team or portfolio then fetches nothing at all. An ordering
        /// says nothing about what a query selects, so it costs nothing to drop, the same way it already comes
        /// off the JQL of a saved Jira filter.
        ///
        /// A configuration that narrows nothing is refused rather than asked. The settings API accepts empty
        /// type and state lists, and a restored database can carry them too, and with no query of the
        /// operator's either there is nothing left to select on. The cutoff does not count as narrowing: it
        /// only bounds how far back finished work is read, so a query made of nothing else still asks for the
        /// whole instance.
        /// </summary>
        private string PrepareQuery(IWorkItemQueryOwner owner)
        {
            var workItemsQuery = PrepareGenericQuery(owner.WorkItemTypes, JiraFieldNames.IssueTypeFieldName, "OR", "=");
            var stateQuery = PrepareGenericQuery(owner.AllStates, JiraFieldNames.StatusFieldName, "OR", "=");
            var configuredFilter = RemoveOrderByClause(owner.DataRetrievalValue);

            if (NothingNarrowsTheQuery(configuredFilter, workItemsQuery, stateQuery))
            {
                throw JiraReadException.NothingNarrowsTheQuery();
            }

            var cutoffDateFilter = PrepareCutoffDateFilter(owner.DoneItemsCutoffDays);
            var lighthousesOwnFilters = $"{workItemsQuery} {stateQuery} {cutoffDateFilter}";

            return string.IsNullOrWhiteSpace(configuredFilter)
                ? WithoutTheLeadingConjunction(lighthousesOwnFilters)
                : $"({configuredFilter}) {lighthousesOwnFilters}";
        }

        private static bool NothingNarrowsTheQuery(string configuredFilter, string workItemsQuery, string stateQuery)
            => string.IsNullOrWhiteSpace(configuredFilter)
                && string.IsNullOrWhiteSpace(workItemsQuery)
                && string.IsNullOrWhiteSpace(stateQuery);

        /// <summary>
        /// A query that is nothing but an ordering clause - valid JQL, and a plausible thing to find in a saved
        /// filter - has nothing left once the ordering comes off, and there is then no filter of the operator's
        /// to wrap. Wrapping it anyway writes an empty bracket pair, which Jira will not parse: a pair of
        /// brackets has to hold an expression, so the whole query comes back rejected and the team or portfolio
        /// fetches nothing at all. Leaving the pair out asks the question Lighthouse's own filters ask and
        /// nothing more, which at worst over-fetches.
        /// </summary>
        private static string WithoutTheLeadingConjunction(string filters)
        {
            const string conjunction = "AND ";
            var withoutLeadingSpace = filters.TrimStart();

            return withoutLeadingSpace.StartsWith(conjunction, StringComparison.Ordinal)
                ? withoutLeadingSpace[conjunction.Length..]
                : withoutLeadingSpace;
        }

        private string PrepareCutoffDateFilter(int cutOffDays)
        {
            if (cutOffDays <= 0)
            {
                return string.Empty;
            }

            // Bug #5567 decision 4: a tracker's history window is an instant offset, not a calendar day, and
            // the remote system has its own zone - so this stays UTC. An off-by-one here only over-fetches.
            var cutoffDate = timeProvider.GetUtcNow().UtcDateTime.AddDays(-cutOffDays);
            var cutoffDateString = cutoffDate.ToString("yyyy-MM-dd");

            return $"AND (resolved IS EMPTY OR resolved >= '{cutoffDateString}') ";
        }

        private static string PrepareGenericQuery(IEnumerable<string> options, string fieldName, string queryOperator, string queryComparison)
        {
            var conditions = options.Select(o => $"{fieldName} {queryComparison} \"{QuotedForJql(o)}\"").ToList();

            return conditions.Count == 0
                ? string.Empty
                : $"AND ({string.Join($" {queryOperator} ", conditions)}) ";
        }

        /// <summary>
        /// A state or a work item type is named by whoever configured Jira, and inside a quoted JQL string two
        /// of the characters they are free to use mean something to Jira: a double quote ends the string early,
        /// and a backslash escapes whatever follows it. Either one left as it stands makes the whole query
        /// unparseable, and Jira then refuses it outright - so the team or portfolio fetches nothing at all.
        /// The backslashes are doubled first, or the pass after this one would escape them again.
        /// </summary>
        private static string QuotedForJql(string name)
            => name
                .Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("\"", "\\\"", StringComparison.Ordinal);

        public static bool RoutesViaAtlassianCloudGateway(string authenticationMethodKey) =>
            authenticationMethodKey == AuthenticationMethodKeys.JiraScopedToken
            || authenticationMethodKey == AuthenticationMethodKeys.JiraOAuth;

        private const int DefaultIssuesPerRequest = 1000;

        private static int ResolveIssuesPerRequest(WorkTrackingSystemConnection connection)
        {
            var configured = connection.GetWorkTrackingSystemConnectionOptionByKey<int>(JiraWorkTrackingOptionNames.IssuesPerRequest);
            return configured is > 0 ? configured.Value : DefaultIssuesPerRequest;
        }

        private async Task<HttpClient> GetJiraRestClientAsync(WorkTrackingSystemConnection connection)
        {
            var requestTimeoutInSeconds =
                connection.GetWorkTrackingSystemConnectionOptionByKey<int>(JiraWorkTrackingOptionNames.RequestTimeoutInSeconds) ?? 100;

            var (baseUrl, cacheKey) = await ResolveBaseUrlAndCacheKeyAsync(connection);
            var client = GetOrCreateClient(cacheKey, baseUrl, requestTimeoutInSeconds);

            await SetAuthorizationHeader(client, connection);

            return client;
        }


        private async Task<(string BaseUrl, string CacheKey)> ResolveBaseUrlAndCacheKeyAsync(
            WorkTrackingSystemConnection connection)
        {
            if (RoutesViaAtlassianCloudGateway(connection.AuthenticationMethodKey))
            {
                var cloudId = await ResolveCloudIdAsync(SiteAddressOf(connection));
                var baseUrl = $"https://api.atlassian.com/ex/jira/{cloudId}/";
                return (baseUrl, $"{baseUrl}|conn:{connection.Id}");
            }

            var encryptedApiToken = connection.GetWorkTrackingSystemConnectionOptionByKey(JiraWorkTrackingOptionNames.ApiToken);
            var url = SiteAddressOf(connection);
            return (url, $"{url}|{encryptedApiToken}");
        }

        private static string SiteAddressOf(WorkTrackingSystemConnection connection)
            => JiraSiteAddress.Of(connection.GetWorkTrackingSystemConnectionOptionByKey(JiraWorkTrackingOptionNames.Url));

        private async Task<string> ResolveCloudIdAsync(string jiraUrl)
        {
            if (CloudIdCache.TryGetValue(jiraUrl, out var cachedCloudId))
            {
                logger.LogDebug("Resolved Cloud ID from cache for {Url}: {CloudId}", jiraUrl, cachedCloudId);
                return cachedCloudId;
            }

            logger.LogDebug("Fetching Cloud ID from {Url}/_edge/tenant_info", jiraUrl);

            var tenantInfoUrl = $"{jiraUrl}/_edge/tenant_info";
            using var tempClient = _httpMessageHandlerForTesting is null
                ? new HttpClient()
                : new HttpClient(_httpMessageHandlerForTesting, disposeHandler: false);
            var response = await tempClient.GetAsync(tenantInfoUrl);
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadAsStringAsync();
            using var json = TenantInfoFrom(body, tenantInfoUrl);

            var cloudId = json.RootElement.GetProperty("cloudId").GetString()
                ?? throw new InvalidOperationException(
                    $"Could not resolve Jira Cloud ID from {jiraUrl}/_edge/tenant_info. " +
                    "Ensure the URL points to a valid Jira Cloud instance.");

            CloudIdCache[jiraUrl] = cloudId;
            logger.LogDebug("Resolved Cloud ID for {Url}: {CloudId}", jiraUrl, cloudId);

            return cloudId;
        }

        /// <summary>
        /// A Cloud site asked for its cloud id anywhere but at its root answers with the Jira web page rather
        /// than JSON, and that is the usual result of pasting the browser's address with its /jira/ path.
        /// </summary>
        private static JsonDocument TenantInfoFrom(string body, string tenantInfoUrl)
        {
            try
            {
                return JsonDocument.Parse(body);
            }
            catch (JsonException notJson)
            {
                throw new JiraReadException(ConnectionValidationResult.Failure(
                    InvalidUrlCode,
                    "Use your site address, e.g. https://yourcompany.atlassian.net",
                    $"{tenantInfoUrl} did not answer with the site's cloud id: {notJson.Message}",
                    JiraWorkTrackingOptionNames.Url));
            }
        }

        private static Uri AsBaseAddress(string baseUrl)
            => new(baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/");

        private HttpClient GetOrCreateClient(string cacheKey, string baseUrl, int timeoutInSeconds)
        {
            if (_httpMessageHandlerForTesting is not null)
            {
                return new HttpClient(_httpMessageHandlerForTesting, disposeHandler: false)
                {
                    BaseAddress = AsBaseAddress(baseUrl),
                    Timeout = TimeSpan.FromSeconds(timeoutInSeconds)
                };
            }

            return ClientCache.GetOrAdd(cacheKey, _ => new HttpClient(SharedHandler)
            {
                BaseAddress = AsBaseAddress(baseUrl),
                Timeout = TimeSpan.FromSeconds(timeoutInSeconds)
            });
        }

        private async Task SetAuthorizationHeader(HttpClient client, WorkTrackingSystemConnection connection)
        {
            using var probeRequest = new HttpRequestMessage();
            var strategy = authStrategyFactory.Resolve(connection.AuthenticationMethodKey);
            await strategy.ApplyAsync(probeRequest, connection, CancellationToken.None);

            client.DefaultRequestHeaders.Authorization = probeRequest.Headers.Authorization;
        }

        /// <summary>
        /// Which of the two search endpoints this instance answers on, as far as that is known without calling
        /// Jira. Unknown covers both an instance Lighthouse has never reached and one it reached and could not
        /// identify; the work-item sweep cannot page the search of either, so both get the same answer here.
        /// </summary>
        private static JiraDeployment SearchTransportOf(WorkTrackingSystemConnection connection)
            => TryResolveKnownDeployment(connection, out var deployment) ? deployment : JiraDeployment.Unknown;

        /// <summary>
        /// The deployment as far as it is known without calling Jira: the Atlassian gateway can only be Cloud,
        /// and anything else has to have been discovered by an earlier <see cref="GetDeploymentType"/>. This is
        /// what lets the synchronous capability probe answer at all.
        /// </summary>
        private static bool TryResolveKnownDeployment(WorkTrackingSystemConnection connection, out JiraDeployment deployment)
        {
            if (RoutesViaAtlassianCloudGateway(connection.AuthenticationMethodKey))
            {
                deployment = JiraDeployment.Cloud;
                return true;
            }

            var baseUrl = SiteAddressOf(connection);

            return DeploymentCache.TryGetValue(baseUrl, out deployment);
        }

        /// <summary>
        /// Only an answer is remembered. A check that failed has said nothing about the instance, so the next
        /// call asks again rather than routing as if the instance could never be identified.
        /// </summary>
        private async Task<JiraDeployment> GetDeploymentType(HttpClient client, WorkTrackingSystemConnection connection)
        {
            if (TryResolveKnownDeployment(connection, out var known))
            {
                logger.LogDebug("Deployment Type already known - {DeploymentType}", known);
                return known;
            }

            var baseUrl = SiteAddressOf(connection);

            logger.LogDebug("Getting Deployment Type of Jira Instance for {Url}", baseUrl);

            try
            {
                var response = await client.GetAsync(JiraRestRoutes.ServerInfo);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogDebug("Could not determine deployment type");
                    return JiraDeployment.Unknown;
                }

                var body = await response.Content.ReadAsStringAsync();
                using var json = JsonDocument.Parse(body);

                if (json.RootElement.TryGetProperty("deploymentType", out var dep) && string.Equals(dep.GetString(), "Cloud", StringComparison.OrdinalIgnoreCase))
                {
                    logger.LogDebug("Found Deployment Type: {Type}", JiraDeployment.Cloud);
                    DeploymentCache[baseUrl] = JiraDeployment.Cloud;
                    return JiraDeployment.Cloud;
                }

                logger.LogDebug("Found Deployment Type: {Type}", JiraDeployment.DataCenter);
                DeploymentCache[baseUrl] = JiraDeployment.DataCenter;
                return JiraDeployment.DataCenter;
            }
            catch
            {
                return JiraDeployment.Unknown;
            }
        }

        // Delivery sources live on the connector rather than beside it: the authenticated HTTP path and the JQL
        // encoding that guards it are private to this class, so a sibling could never reach them.

        private const string FixVersionsFieldName = "fixVersions";

        // The membership search reads identity and which Releases carry it, and nothing else. It is a query of
        // its own rather than a widening of the identity sweep, which every refresh of every customer runs.
        private const string ReleaseMembershipFields = "key," + FixVersionsFieldName;

        private static readonly DeliverySourceDescriptor[] JiraSources =
            [new DeliverySourceDescriptor("jira-release", "Jira Release")];

        private const int ProjectPageSize = 100;

        private const int VersionPageSize = 50;

        // The picker is asked for unreleased Releases only, so a finished one is never offered (Cloud leaves it
        // out of the answer, and on Data Center, which cannot, it is dropped once it arrives). A
        // Release nobody dated is still listed and refused, because the reader can go and date it and come
        // straight back; archived and released both say the Release is finished with, and there is nothing
        // a reader could do about a row like that except wonder why it was offered.
        private const string OfferableVersionStatuses = "unreleased";

        // A refresh asks for every status instead. A Release is routinely archived or ticked as released
        // long after a Delivery bound to it, and leaving those out here would make a perfectly good binding
        // read as a Release that no longer exists - so ticking Release in Jira would quietly stop the
        // Delivery syncing. Hiding a Release from the picker and refusing to keep syncing one are separate
        // decisions, and only the first of them was made.
        private const string EveryVersionStatus = "archived,released,unreleased";

        // One call per project, so an instance with hundreds of them must not fire hundreds of requests at
        // once - and must not walk them one at a time either, which is what made the first measurement of
        // this seven times slower than it needed to be.
        private const int MaxParallelProjectReads = 8;

        private static readonly TimeSpan DeliverySourceOptionsLifetime = TimeSpan.FromMinutes(5);

        // The connector itself is built fresh for every request, so anything it remembers in a field of its
        // own is written and never read again. The cache this reads and writes is one instance for the whole
        // application, which is the only way a second request can find what the first one fetched.
        private const string DeliverySourceOptionsCacheArea = "jira-delivery-source-options";

        /// <summary>
        /// Every Jira connection offers the same single source today. It is still answered per connection
        /// rather than by a property on the connector, so that a connection which one day cannot offer its
        /// Releases can say so by returning nothing, without any other connection being affected.
        /// </summary>
        public IReadOnlyList<DeliverySourceDescriptor> AvailableSources(WorkTrackingSystemConnection connection)
        {
            return JiraSources;
        }

        /// <summary>
        /// Every Release on this connection, gathered from every project the credential can see. Jira has
        /// no way to ask for versions across projects in one call - the expanded project search does not
        /// carry them - so it is one call to list the projects and then one per project, run a few at a
        /// time rather than one after another, and remembered for a few minutes so that a picker being
        /// typed into does not re-ask Jira on every keystroke. Only a complete answer is remembered:
        /// keeping a short list would make one project's momentary refusal outlast itself.
        ///
        /// The source key is checked against what this connection actually offers before anything is
        /// fetched, so a hand-written request cannot make Lighthouse call Jira for a source that does not
        /// exist and then report the resulting HTTP failure as if Jira were unwell.
        /// </summary>
        public async Task<IReadOnlyList<DeliverySourceOption>> GetOptions(WorkTrackingSystemConnection connection, string sourceKey)
        {
            RejectSourceTheConnectionDoesNotOffer(sourceKey);

            var cacheKey = $"{DeliverySourceOptionsCacheArea}|{connection.Id}|{sourceKey}";
            if (processWideCache.Get(cacheKey) is IReadOnlyList<DeliverySourceOption> remembered)
            {
                return remembered;
            }

            var (_, options, sawEveryRelease) = await SweepReleasesWithoutThrowing(
                connection, OfferableVersionStatuses, DeliverySourceSweepPurpose.Picker);

            // A sweep that lost a project is worth showing once and never worth keeping. The reader is
            // looking at a list with Releases missing from it, and the one thing they will try - close
            // the picker and open it again - would otherwise hand them the same short list for another
            // five minutes, with nothing on screen to say why.
            if (sawEveryRelease)
            {
                processWideCache.Store(cacheKey, options, DeliverySourceOptionsLifetime);
            }

            return options;
        }

        /// <summary>
        /// Every Release the credential can see with the statuses asked for, each carrying the project it
        /// came from: one call to list the projects and then one per project, a few at a time.
        ///
        /// Whether the sweep saw everything travels back with it, because the picker and the resolving of
        /// bound Releases want opposite things from a sweep that did not. The picker would rather show most
        /// of the Releases than none, so a project it may not read is simply left out. Resolving may not be
        /// so relaxed: a Release missing because a page went unread looks exactly like a Release somebody
        /// deleted, and only deletion may retire a binding.
        /// </summary>
        private async Task<(IReadOnlyList<DeliverySourceOption> Releases, bool SawEverything)> SweepReleases(
            HttpClient client, JiraRestRoutes routes, string statuses, JiraReleaseSweepTally tally)
        {
            var (projects, listedEveryProject) = await ReadVisibleProjects(client, routes);

            tally.ProjectCount = projects.Count;

            var readsByProject = new (IReadOnlyList<DeliverySourceOption> Releases, bool SawEverything)[projects.Count];

            await Parallel.ForAsync(
                0,
                projects.Count,
                new ParallelOptions { MaxDegreeOfParallelism = MaxParallelProjectReads },
                async (index, _) => readsByProject[index] = await ReadReleasesOf(client, routes, projects[index], statuses, tally));

            IReadOnlyList<DeliverySourceOption> releases = [.. readsByProject.SelectMany(read => read.Releases)];
            var sawEverything = listedEveryProject && Array.TrueForAll(readsByProject, read => read.SawEverything);

            return (releases, sawEverything);
        }

        /// <summary>
        /// The projects the credential can see. A credential that may not run this at all answers with no
        /// projects rather than throwing, for the same reason one unreadable project does not fail the
        /// list: a picker that comes up empty tells the reader something, and one that fails mid-request
        /// tells them nothing.
        /// </summary>
        private async Task<(IReadOnlyList<DeliverySourceProject> Projects, bool SawEverything)> ReadVisibleProjects(
            HttpClient client, JiraRestRoutes routes)
        {
            if (routes.PagedProjectSearch is not { } searchRoute)
            {
                return await ReadProjectList(client, routes.Deployment);
            }

            var (projects, refusal, isReadable) = await ReadProjectSearchPages(client, searchRoute);

            // Only Cloud serves the paged search. Data Center reads "search" as a project key and answers that no
            // such project exists, so a Jira that would not say which kind it is gets the plain list instead.
            if (routes.FallsBackToProjectListWhenSearchIsMissing && refusal == HttpStatusCode.NotFound)
            {
                return await ReadProjectList(client, routes.Deployment);
            }

            if (refusal is { } status)
            {
                LogTheProjectListWasRefused(searchRoute, routes.Deployment, status);

                return (projects, false);
            }

            if (!isReadable)
            {
                LogTheProjectListWasUnreadable(searchRoute, routes.Deployment);
            }

            return (projects, isReadable);
        }

        private static async Task<(List<DeliverySourceProject> Projects, HttpStatusCode? Refusal, bool IsReadable)> ReadProjectSearchPages(
            HttpClient client, string route)
        {
            var projects = new List<DeliverySourceProject>();

            while (true)
            {
                var response = await client.GetAsync($"{route}?startAt={projects.Count}&maxResults={ProjectPageSize}");

                if (!response.IsSuccessStatusCode)
                {
                    return (projects, response.StatusCode, true);
                }

                var (page, isLastPage, isReadable) = JiraReleaseVersionReader.ReadProjectPage(await response.Content.ReadAsStringAsync());
                projects.AddRange(page);

                if (!isReadable || isLastPage || page.Count == 0)
                {
                    return (projects, null, isReadable);
                }
            }
        }

        /// <summary>
        /// The plain project list: every project in one answer, with no paging and no envelope. It is the only
        /// project list Data Center serves.
        /// </summary>
        private async Task<(IReadOnlyList<DeliverySourceProject> Projects, bool SawEverything)> ReadProjectList(
            HttpClient client, JiraDeployment deployment)
        {
            var response = await client.GetAsync(JiraRestRoutes.ProjectList);

            if (!response.IsSuccessStatusCode)
            {
                LogTheProjectListWasRefused(JiraRestRoutes.ProjectList, deployment, response.StatusCode);

                return ([], false);
            }

            var (projects, isReadable) = JiraReleaseVersionReader.ReadProjectList(await response.Content.ReadAsStringAsync());

            if (!isReadable)
            {
                LogTheProjectListWasUnreadable(JiraRestRoutes.ProjectList, deployment);
            }

            return (projects, isReadable);
        }

        /// <summary>
        /// A Warning rather than the Information a single unreadable project gets: without the project list no
        /// Release at all can be offered, and a 404 here means the route does not exist on this Jira, which is a
        /// fault to fix rather than a permission somebody chose.
        /// </summary>
        private void LogTheProjectListWasRefused(string route, JiraDeployment deployment, HttpStatusCode status)
            => logger.LogWarning(
                "Jira answered {StatusCode} when asked for the projects at {Route} on this {Deployment} connection - no Releases can be offered",
                status, route, deployment);

        private void LogTheProjectListWasUnreadable(string route, JiraDeployment deployment)
            => logger.LogWarning(
                "Jira answered the request for the projects at {Route} on this {Deployment} connection with something that is not a project list - no Releases can be offered",
                route, deployment);

        /// <summary>
        /// One project's Releases, counted into the tally once the read comes back, whole or not. A failure
        /// the read does not expect escapes uncounted, because that project was never finished.
        /// </summary>
        private async Task<(IReadOnlyList<DeliverySourceOption> Releases, bool SawEverything)> ReadReleasesOf(
            HttpClient client, JiraRestRoutes routes, DeliverySourceProject project, string statuses, JiraReleaseSweepTally tally)
        {
            var read = await ReadReleasesWithoutThrowing(client, routes, project, statuses, tally);

            tally.CountProjectRead(read.Releases.Count, read.SawEverything);

            return read;
        }

        /// <summary>
        /// A project the credential can list but whose versions it may not read contributes nothing rather
        /// than failing the whole list. On a large instance a single such project would otherwise take the
        /// entire picker away from a reader who has perfectly good projects to choose from. The same goes for
        /// a project whose answer never arrived or could not be read.
        /// </summary>
        private async Task<(IReadOnlyList<DeliverySourceOption> Releases, bool SawEverything)> ReadReleasesWithoutThrowing(
            HttpClient client, JiraRestRoutes routes, DeliverySourceProject project, string statuses, JiraReleaseSweepTally tally)
        {
            var releases = new List<DeliverySourceOption>();

            try
            {
                return (releases, await WalkReleasePages(client, routes, project, statuses, releases, tally));
            }
            catch (Exception exception) when (JiraCouldNotBeAsked(exception))
            {
                logger.LogInformation(
                    exception,
                    "Could not read the Releases of project {ProjectKey} - offering the other projects without it",
                    project.Key);

                return (releases, false);
            }
        }

        /// <summary>Every page of one project's Releases into <paramref name="releases"/>, and whether all of them were read.</summary>
        private async Task<bool> WalkReleasePages(
            HttpClient client,
            JiraRestRoutes routes,
            DeliverySourceProject project,
            string statuses,
            List<DeliverySourceOption> releases,
            JiraReleaseSweepTally tally)
        {
            var startAt = 0;
            var wantedStatuses = statuses.Split(',');

            while (true)
            {
                var response = await client.GetAsync(routes.ProjectVersions(project.Key, startAt, VersionPageSize, statuses));

                if (!response.IsSuccessStatusCode)
                {
                    logger.LogInformation(
                        "Jira did not let us read the Releases of project {ProjectKey} ({StatusCode}) - offering the other projects without it",
                        project.Key, response.StatusCode);

                    return false;
                }

                var (page, isLastPage, isReadable) = JiraReleaseVersionReader.ReadOptionPage(await response.Content.ReadAsStringAsync(), project);

                if (!isReadable)
                {
                    logger.LogInformation(
                        "Jira answered for the Releases of project {ProjectKey} with something that is not a page of them - offering the other projects without it",
                        project.Key);

                    return false;
                }

                tally.CountVersionPage(page.Count);
                startAt += page.Count;
                releases.AddRange(routes.CanFilterVersionsByStatus
                    ? page
                    : page.Where(release => wantedStatuses.Contains(StatusOf(release))));

                if (isLastPage || page.Count == 0)
                {
                    return true;
                }
            }
        }

        /// <summary>The one status Jira grades a version as, in the words its status filter takes. Archiving outranks releasing.</summary>
        private static string StatusOf(DeliverySourceOption release)
        {
            if (release.IsRetiredAtSource)
            {
                return "archived";
            }

            return release.IsReleasedAtSource ? "released" : "unreleased";
        }

        /// <summary>
        /// Every bound Release in one pass. One sweep of the projects finds all of them at once and a single
        /// search asks Jira which work carries any of them - so a refresh costs a sweep and a search whether
        /// one Delivery is bound or fifty, rather than a read per Delivery. What comes back for a Release is
        /// a verdict rather than a value, because the caller has to be able to tell a Release Jira says is
        /// gone from a Jira that could not be asked.
        ///
        /// The sweep is made fresh rather than taken from what the picker remembered, because a refresh
        /// exists to notice that a date moved and would have nothing to report if it read a date from five
        /// minutes ago.
        /// </summary>
        public async Task<IReadOnlyDictionary<string, DeliverySourceResolution>> ResolveMany(
            WorkTrackingSystemConnection connection, string sourceKey, IReadOnlyList<string> sourceReferences,
            DeliverySourceSweepPurpose purpose)
        {
            RejectSourceTheConnectionDoesNotOffer(sourceKey);

            var resolutions = new Dictionary<string, DeliverySourceResolution>(StringComparer.Ordinal);

            if (sourceReferences.Count == 0)
            {
                return resolutions;
            }

            var (client, releases, sawEveryRelease) = await SweepReleasesWithoutThrowing(
                connection, EveryVersionStatus, purpose);

            var releasesById = releases
                .DistinctBy(release => release.Id, StringComparer.Ordinal)
                .ToDictionary(release => release.Id, StringComparer.Ordinal);

            var datedReleases = new List<(string SourceReference, string VersionId)>();

            foreach (var sourceReference in sourceReferences)
            {
                if (resolutions.ContainsKey(sourceReference))
                {
                    continue;
                }

                if (!releasesById.TryGetValue(sourceReference, out var release))
                {
                    resolutions[sourceReference] = sawEveryRelease
                        ? new DeliverySourceResolution.NotFound()
                        : TheReadCouldNotBeMade();

                    continue;
                }

                resolutions[sourceReference] = VerdictFor(release);

                if (release.Date.HasValue)
                {
                    datedReleases.Add((sourceReference, release.Id));
                }
            }

            if (client is not null && datedReleases.Count > 0)
            {
                await AddTheWorkThatCarriesTheRelease(client, connection, datedReleases, resolutions);
            }

            return resolutions;
        }

        private static void RejectSourceTheConnectionDoesNotOffer(string sourceKey)
        {
            if (!Array.Exists(JiraSources, source => source.Key == sourceKey))
            {
                throw new ArgumentException(
                    $"This Jira connection does not offer a delivery source called '{sourceKey}'.", nameof(sourceKey));
            }
        }

        /// <summary>
        /// A sweep that answers rather than throws, and the client it used so a caller that has more to ask
        /// need not acquire a second one. A Jira that could not be reached comes back as a sweep that saw
        /// nothing and knows it, which is what keeps a network blip from reading as a set of deleted Releases.
        ///
        /// Acquiring the client is inside the guard on purpose. Reaching a Jira Cloud tenant costs a request
        /// of its own before any Release is asked for, and that request failing outside the guard is the
        /// difference between a caller answering "could not be asked" and a caller throwing.
        /// </summary>
        private async Task<(HttpClient? Client, IReadOnlyList<DeliverySourceOption> Releases, bool SawEverything)>
            SweepReleasesWithoutThrowing(WorkTrackingSystemConnection connection, string statuses, DeliverySourceSweepPurpose purpose)
        {
            var tally = new JiraReleaseSweepTally();
            var startedAt = timeProvider.GetTimestamp();

            try
            {
                var client = await GetJiraRestClientAsync(connection);
                var routes = JiraRestRoutes.For(await GetDeploymentType(client, connection));
                tally.Deployment = routes.Deployment;
                var (releases, sawEverything) = await SweepReleases(client, routes, statuses, tally);
                tally.Complete = sawEverything;

                return (client, releases, sawEverything);
            }
            catch (Exception exception) when (JiraCouldNotBeAsked(exception))
            {
                logger.LogInformation(exception, "Could not read the Jira Releases on this connection");

                return (null, [], false);
            }
            finally
            {
                tally.ToCost(purpose, timeProvider.GetElapsedTime(startedAt)).WriteTo(logger);
            }
        }

        /// <summary>
        /// The ways a conversation with Jira ends without an answer: the request never arrived, it ran out
        /// of time, what came back was not the JSON it claimed to be, or the connection carries a url that
        /// is not a url. A caller that has to answer "could not be asked" rather than throw has to recognise
        /// all four, and a malformed url is the one that used to escape.
        /// </summary>
        private static bool JiraCouldNotBeAsked(Exception exception)
            => exception is HttpRequestException or TaskCanceledException or JsonException or UriFormatException;

        /// <summary>
        /// The answer when Jira could not be asked at all. Deliberately not the same answer as a Release Jira
        /// says is gone: only "gone" may ever retire a binding, and an instance that was briefly unreachable has
        /// said nothing whatsoever about whether the Release still exists. Merging the two arms into one catch
        /// would turn every network blip into a Delivery that quietly stopped syncing.
        /// </summary>
        private static DeliverySourceResolution.Unavailable TheReadCouldNotBeMade()
            => new(DeliverySourceUnavailableReason.SourceReadFailed);

        private static DeliverySourceResolution VerdictFor(DeliverySourceOption release)
            => release.Date is { } date
                ? new DeliverySourceResolution.Resolved(new DeliverySourceSnapshot(release.Name, date, []))
                : new DeliverySourceResolution.NoDate(release.Name);

        /// <summary>
        /// The single search that covers every dated Release at once. The version ids come out of Jira's own
        /// answer rather than out of the request that asked about them, and they go into the query unquoted:
        /// Jira reads a bare number as a version id and a quoted word as a version name, and two Releases on the
        /// same board are free to share a name.
        /// </summary>
        private async Task AddTheWorkThatCarriesTheRelease(
            HttpClient client,
            WorkTrackingSystemConnection connection,
            List<(string SourceReference, string VersionId)> datedReleases,
            Dictionary<string, DeliverySourceResolution> resolutions)
        {
            var versionIds = datedReleases.Select(dated => dated.VersionId).Distinct(StringComparer.Ordinal).ToArray();
            var carriedWork = versionIds.ToDictionary(id => id, _ => new List<string>(), StringComparer.Ordinal);

            var query = $"fixVersion in ({string.Join(", ", versionIds)})";

            if (!await TryWalkReleaseMembership(client, connection, query, carriedWork))
            {
                foreach (var (sourceReference, _) in datedReleases)
                {
                    resolutions[sourceReference] = TheReadCouldNotBeMade();
                }

                return;
            }

            foreach (var (sourceReference, versionId) in datedReleases)
            {
                var resolved = (DeliverySourceResolution.Resolved)resolutions[sourceReference];

                resolutions[sourceReference] = resolved with
                {
                    Snapshot = resolved.Snapshot with { MemberReferenceIds = carriedWork[versionId] },
                };
            }
        }

        private async Task<bool> TryWalkReleaseMembership(
            HttpClient client,
            WorkTrackingSystemConnection connection,
            string query,
            Dictionary<string, List<string>> carriedWork)
        {
            try
            {
                var transport = await GetDeploymentType(client, connection);
                var pageLimit = ResolveIssuesPerRequest(connection);

                var rejection = transport == JiraDeployment.Cloud
                    ? await WalkCloudSearchPages(
                        client,
                        new CloudSearchRequest(query, ReleaseMembershipFields, ExpandChangelog: false, pageLimit, SinglePage: false),
                        issue => CollectCarriedWork(issue, carriedWork),
                        CancellationToken.None)
                    : await WalkDataCenterSearchOffsets(
                        client, OrderedForOffsetPaging(query), ReleaseMembershipFields, pageLimit,
                        issue => CollectCarriedWork(issue, carriedWork),
                        CancellationToken.None);

                if (rejection is not null)
                {
                    LogTheRefusal(query, rejection);
                    return false;
                }

                return true;
            }
            catch (Exception exception) when (JiraCouldNotBeAsked(exception))
            {
                logger.LogInformation(exception, "Could not find out which work carries the Releases asked about");

                return false;
            }
        }

        private static Task CollectCarriedWork(JsonElement issue, Dictionary<string, List<string>> carriedWork)
        {
            if (!issue.TryGetProperty(JiraFieldNames.KeyPropertyName, out var keyElement)
                || keyElement.GetString() is not { Length: > 0 } reference
                || !issue.TryGetProperty(JiraFieldNames.FieldsFieldName, out var fields)
                || !fields.TryGetProperty(FixVersionsFieldName, out var fixVersions)
                || fixVersions.ValueKind != JsonValueKind.Array)
            {
                return Task.CompletedTask;
            }

            foreach (var fixVersion in fixVersions.EnumerateArray())
            {
                if (fixVersion.TryGetProperty(JiraFieldNames.IdPropertyName, out var id)
                    && id.GetString() is { } versionId
                    && carriedWork.TryGetValue(versionId, out var carried))
                {
                    carried.Add(reference);
                }
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Lighthouse's own floor, not Jira's ceiling: a live instance refused 32,768 with a named error
        /// and accepted this. Said in the message as ours for that reason - telling a reader Jira refused
        /// a description Jira would have taken sends them to argue with the wrong system.
        ///
        /// Checked before the write rather than after, because Jira reports going over its own limit as
        /// one more refusal, and an administrator sent to look at a permission for what is a length
        /// problem looks in the wrong place for as long as it takes them to give up. Counted in bytes and
        /// said in bytes: a description of emoji reaches this at half the characters, and a reader
        /// counting characters would conclude the message was wrong.
        /// </summary>
        private const int MaxVersionDescriptionBytes = 16384;

        /// <summary>
        /// Yes for every Jira connection, and the answer is not a claim about permission. The permission a
        /// Version write needs is held per project rather than per site, so no answer given here could be
        /// true of everything a connection touches - the credential may edit the Releases of one project
        /// and not of the one next to it. Refusing up front would take the feature away from the projects
        /// where it works; the refusal is an exception report on the write that was actually attempted.
        /// </summary>
        public bool SupportsDeliveryForecastPublishing(WorkTrackingSystemConnection connection) => true;

        /// <summary>
        /// Read the Release, merge the block into the description it already carries, and write the whole
        /// description back. Reading first is what makes the write idempotent: the merge replaces the block
        /// Lighthouse wrote last time and leaves every other word where its author put it.
        ///
        /// Nothing is suppressed here and nothing needs to be. Notification suppression is a parameter of
        /// the issue-edit endpoint because editing an issue mails its watchers; editing a version mails
        /// nobody, so there is no equivalent to pass and no noise to reintroduce.
        /// </summary>
        public async Task<DeliveryForecastPublishResult> PublishAsync(
            WorkTrackingSystemConnection connection, DeliveryForecastPublication publication)
        {
            ArgumentNullException.ThrowIfNull(publication);
            RejectSourceTheConnectionDoesNotOffer(publication.SourceKey);

            var client = await GetJiraRestClientAsync(connection);
            var deployment = await GetDeploymentType(client, connection);
            var versionUrl = JiraRestRoutes.For(deployment).Version(publication.SourceReference);

            var read = await client.GetAsync(versionUrl);

            if (await PublishVerdictFor(read) is { } refusedRead)
            {
                return refusedRead;
            }

            var (described, isReadable) = JiraReleaseVersionReader.ReadVersionDescription(await read.Content.ReadAsStringAsync());

            if (!isReadable)
            {
                throw new HttpRequestException(
                    $"Jira answered the read of Release {publication.SourceReference} with something that is not a Release; it is left alone until the next round");
            }

            var merged = forecastBlockRenderer.MergeInto(described, publication.BlockText);

            // A forecast that has not moved since the last round is already on the Release, so writing it
            // again would spend a request per Delivery per round to change nothing at all - on somebody
            // else's Jira, whose rate limit is the thing this feature can least afford to spend.
            if (string.Equals(merged, described, StringComparison.Ordinal))
            {
                return new DeliveryForecastPublishResult.Published();
            }

            if (Encoding.UTF8.GetByteCount(merged) > MaxVersionDescriptionBytes)
            {
                // Bytes rather than characters, and said that way: a description of emoji or of any
                // non-Latin script reaches the ceiling well before its character count suggests, and an
                // administrator counting characters would conclude the message was wrong.
                //
                // No word for what is being published, either. This sentence is stored and rendered
                // verbatim on screen, and the connector cannot reach the Terminology table - a tenant who
                // renamed Delivery to Launch would be shown "delivery" here and "Launch" everywhere else.
                return new DeliveryForecastPublishResult.Refused(
                    $"Lighthouse will not write a Release description over {MaxVersionDescriptionBytes:N0} bytes, and adding the forecast would take this one past it. Shorten the description, or switch publishing off.");
            }

            var payload = JsonSerializer.Serialize(new { description = merged });
            var write = await client.PutAsync(versionUrl, AsJson(payload));

            return await PublishVerdictFor(write) ?? new DeliveryForecastPublishResult.Published();
        }

        private static bool JiraIsNotAnsweringRightNow(HttpStatusCode status)
            => (int)status >= 500 || status is HttpStatusCode.TooManyRequests or HttpStatusCode.RequestTimeout;

        /// <summary>
        /// What a Jira answer means for a publish, or nothing when it means the write went through.
        ///
        /// A Release that is not there is told apart from every other refusal because the two send an
        /// administrator to fix completely different things - one to look at what happened to the Release,
        /// the other to look at a permission. Every other rejection is a refusal carrying Jira's own words,
        /// which already name what to fix in the reader's vocabulary. Jira was measured answering this
        /// refusal with a 400 rather than the 403 its API documents, so keying on either one alone would
        /// miss half of them.
        ///
        /// A server that failed rather than refused is deliberately not a verdict at all: it is thrown, so
        /// the caller treats it the way it treats a source it could not reach - as an attempt that told us
        /// nothing, rather than as an answer. So is a throttled or timed-out request, which has refused
        /// nothing: this pass publishes every broadcasting Delivery of a Portfolio one after another, so a
        /// Portfolio large enough to be throttled partway through would otherwise record a standing
        /// permission problem for every Delivery after the first and send an administrator to audit a
        /// permission that was never wrong.
        ///
        /// A rejection that names no reason is thrown for the same family of reasons: what the refusal
        /// report puts on screen is the remote's own sentence, and a rejection with no sentence is a
        /// malformed request - our defect - rather than something an administrator can go and fix.
        /// </summary>
        private static async Task<DeliveryForecastPublishResult?> PublishVerdictFor(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode)
            {
                return null;
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new DeliveryForecastPublishResult.TargetMissing();
            }

            var body = await response.Content.ReadAsStringAsync();

            if (JiraIsNotAnsweringRightNow(response.StatusCode))
            {
                throw new HttpRequestException(
                    $"Jira could not be asked to publish a forecast: {(int)response.StatusCode} {response.ReasonPhrase}");
            }

            if (JiraReleaseVersionReader.ReadRefusalMessage(body) is not { } whatJiraSaid)
            {
                throw new HttpRequestException(
                    $"Jira rejected the forecast without saying why: {(int)response.StatusCode} {response.ReasonPhrase}");
            }

            return new DeliveryForecastPublishResult.Refused(whatJiraSaid);
        }
    }
}