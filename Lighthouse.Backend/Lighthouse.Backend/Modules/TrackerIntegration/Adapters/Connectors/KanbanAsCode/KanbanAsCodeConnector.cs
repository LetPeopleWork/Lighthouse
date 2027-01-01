using System.Diagnostics;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;
using Lighthouse.Backend.Platform.Encryption;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// Reads work from a git repository or a folder that keeps one markdown file per item. It only reads: nothing is ever
    /// written there.
    /// </summary>
    public sealed class KanbanAsCodeConnector(ICardRepositoryReader repositories, ICardFolderReader folders, AllowedCardFolders allowedFolders, ICryptoService cryptoService) : IKanbanAsCodeWorkTrackingConnector, IFeatureSource, IUnreadableItemSource
    {
        public bool SupportsTransitionHistory(WorkTrackingSystemConnection connection) => true;

        public IReadOnlyList<AdditionalFieldDefinition> GetPredefinedAdditionalFields(WorkTrackingSystemConnection connection) => [];

        public async Task<IEnumerable<WorkItem>> GetWorkItemsForTeam(TeamOnItsConnection team, CancellationToken cancellationToken)
            => (await ReadLeafItems(team, [], cancellationToken)).Items;

        public async Task<List<Feature>> GetFeaturesForPortfolio(PortfolioOnItsConnection portfolio, CancellationToken cancellationToken)
            => [.. (await ReadUpperItems(portfolio, [], cancellationToken)).Items];

        public Task<ItemRead<WorkItem>> ReadLeafItems(TeamOnItsConnection unit, IReadOnlyCollection<string> storedIds, CancellationToken cancellationToken)
            => ReadItems(unit, storedIds, card => new WorkItem(CardItem.For(card, unit.Unit), unit.Team), cancellationToken);

        public Task<ItemRead<Feature>> ReadUpperItems(PortfolioOnItsConnection unit, IReadOnlyCollection<string> storedIds, CancellationToken cancellationToken)
            => ReadItems(unit, storedIds, card => new Feature(CardItem.For(card, unit.Unit), DependencySourceSelector.TheTrackersOwnLinksOnly(card.Dependencies)), cancellationToken);

        public Task<ConnectionValidationResult> ValidateConnection(WorkTrackingSystemConnection connection) => VerdictOf(async () =>
        {
            var (_, workflows) = await Read(connection, CancellationToken.None);
            _ = UsableIn(workflows, connection);
        });

        public Task<ConnectionValidationResult> ValidateTeamSettings(TeamOnItsConnection team) => VerdictOf(() => FolderOf(team, CancellationToken.None));

        public Task<ConnectionValidationResult> ValidatePortfolioSettings(PortfolioOnItsConnection portfolio)
            => VerdictOf(() => FolderOf(portfolio, CancellationToken.None));

        public async Task<IEnumerable<Board>> GetBoards(WorkTrackingSystemConnection workTrackingSystemConnection)
        {
            var (_, workflows) = await Read(workTrackingSystemConnection, CancellationToken.None);
            return UsableIn(workflows, workTrackingSystemConnection).Select(file => new Board { Id = file.Path, Name = $"{file.Path} ({file.Key})" });
        }

        public async Task<BoardInformation> GetBoardInformation(WorkTrackingSystemConnection workTrackingSystemConnection, string boardId)
        {
            var (_, workflows) = await Read(workTrackingSystemConnection, CancellationToken.None);
            var workflow = TheFileAt(boardId, workflows);
            return new BoardInformation
            {
                DataRetrievalValue = workflow.Path,
                ToDoStates = NamesIn(StateCategories.ToDo),
                DoingStates = NamesIn(StateCategories.Doing),
                DoneStates = NamesIn(StateCategories.Done),
            };

            IEnumerable<string> NamesIn(StateCategories category)
                => workflow.States.Where(state => state.Category == category).Select(state => state.Name);
        }

        private async Task<ItemRead<TItem>> ReadItems<TItem>(UnitOnItsConnection unit, IReadOnlyCollection<string> storedIds, Func<Card, TItem> onItsLevel, CancellationToken cancellationToken)
        {
            var folder = await FolderOf(unit, cancellationToken);
            var kept = folder.KeptAmong(storedIds, [.. unit.Unit.AllStates]);
            return new ItemRead<TItem>(
                [.. kept.CardsToStore.Select(onItsLevel)],
                kept.Ids,
                [.. folder.Unreadable.Select(card => new UnreadableItem(card.Name, card.Reason))],
                kept.FilesInDoubt);
        }

        private async Task<CardFolder> FolderOf(UnitOnItsConnection unit, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(unit.Unit.DataRetrievalValue))
            {
                throw KanbanAsCodeReadException.NoPathEntered(PlaceOf(unit.Connection));
            }

            var (markdownFiles, workflows) = await Read(unit.Connection, cancellationToken);
            var workflow = TheFileAt(unit.Unit.DataRetrievalValue, workflows);
            return CardFolder.From(markdownFiles.Where(file => workflow.HasCardAt(file.Path)), workflow) switch
            {
                CardFolderVerdict.Read read => read.Folder,
                CardFolderVerdict.Refused refused => throw KanbanAsCodeReadException.ChosenFileRefused(refused.Message),
                var other => throw new UnreachableException($"No answer is written for {other}."),
            };
        }

        private static async Task<ConnectionValidationResult> VerdictOf(Func<Task> read)
        {
            try
            {
                await read();
                return ConnectionValidationResult.Success();
            }
            catch (KanbanAsCodeReadException refused)
            {
                return refused.Verdict;
            }
        }

        private static IReadOnlyList<WorkflowFile> UsableIn(WorkflowFiles workflows, WorkTrackingSystemConnection connection) => workflows switch
        {
            { Usable.Count: > 0 } => workflows.Usable,
            { Mistakes.Count: > 0 } => throw KanbanAsCodeReadException.WorkflowFileRefused(string.Join(" ", workflows.Mistakes)),
            _ => throw KanbanAsCodeReadException.NoWorkflowFile(PlaceOf(connection)),
        };

        private static WorkflowFile TheFileAt(string path, WorkflowFiles workflows) => workflows.At(path) switch
        {
            WorkflowFileVerdict.Usable usable => usable.File,
            WorkflowFileVerdict.Refused refused => throw KanbanAsCodeReadException.ChosenFileRefused(refused.Message),
            var other => throw new UnreachableException($"No answer is written for {other}."),
        };

        private Task<(IReadOnlyList<CardFile> MarkdownFiles, WorkflowFiles Workflows)> Read(WorkTrackingSystemConnection connection, CancellationToken cancellationToken)
            => IsAFolder(connection) ? ReadTheFolder(connection, cancellationToken) : ReadTheRepository(connection, cancellationToken);

        private async Task<(IReadOnlyList<CardFile> MarkdownFiles, WorkflowFiles Workflows)> ReadTheRepository(WorkTrackingSystemConnection connection, CancellationToken cancellationToken)
        {
            var branch = ValueOf(connection, CardRepositoryOptionNames.Branch).Trim();
            var address = CardRepositoryAddress.From(ValueOf(connection, CardRepositoryOptionNames.Address), TokenOf(connection));
            return WithItsWorkflows(await repositories.ReadAsync(address, branch, cancellationToken), branch);
        }

        private async Task<(IReadOnlyList<CardFile> MarkdownFiles, WorkflowFiles Workflows)> ReadTheFolder(WorkTrackingSystemConnection connection, CancellationToken cancellationToken)
            => await allowedFolders.Judge(ValueOf(connection, CardRepositoryOptionNames.Folder), cancellationToken) switch
            {
                AllowedFolderVerdict.Allowed allowed => WithItsWorkflows(new CardRepositoryFiles(await folders.ReadAsync(allowed.Folder, cancellationToken)), branch: null),
                AllowedFolderVerdict.Refused refused => throw KanbanAsCodeReadException.FolderRefused(refused.Message),
                var other => throw new UnreachableException($"No answer is written for {other}."),
            };

        private static (IReadOnlyList<CardFile> MarkdownFiles, WorkflowFiles Workflows) WithItsWorkflows(CardRepositoryFiles files, string? branch)
            => (files.MarkdownFiles, WorkflowFiles.From(files.MarkdownFiles, branch));

        private static bool IsAFolder(WorkTrackingSystemConnection connection) => connection.AuthenticationMethodKey == AuthenticationMethodKeys.KanbanAsCodeFolder;

        private static string PlaceOf(WorkTrackingSystemConnection connection) => IsAFolder(connection) ? "folder" : "repository";

        // A token left over from another way to sign in must not travel with a connection that says it has none.
        private string? TokenOf(WorkTrackingSystemConnection connection)
            => connection.AuthenticationMethodKey == AuthenticationMethodKeys.KanbanAsCodeToken
                && ValueOf(connection, CardRepositoryOptionNames.AccessToken) is { Length: > 0 } sealedToken
                    ? cryptoService.Decrypt(sealedToken)
                    : null;

        private static string ValueOf(WorkTrackingSystemConnection connection, string key)
            => connection.Options.Find(option => option.Key == key)?.Value ?? string.Empty;
    }
}
