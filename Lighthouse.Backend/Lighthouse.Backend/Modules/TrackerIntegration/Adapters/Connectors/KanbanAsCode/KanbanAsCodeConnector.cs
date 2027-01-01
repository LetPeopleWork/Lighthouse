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
    /// Reads work from a git repository that keeps one markdown file per item. It only reads: nothing is ever written to the
    /// repository.
    /// </summary>
    public sealed class KanbanAsCodeConnector(ICardRepositoryReader repositories, ICryptoService cryptoService) : IKanbanAsCodeWorkTrackingConnector, IFeatureSource, IUnreadableItemSource
    {
        public bool SupportsTransitionHistory(WorkTrackingSystemConnection connection) => true;

        public IReadOnlyList<AdditionalFieldDefinition> GetPredefinedAdditionalFields(WorkTrackingSystemConnection connection) => [];

        public async Task<IEnumerable<WorkItem>> GetWorkItemsForTeam(TeamOnItsConnection team, CancellationToken cancellationToken)
            => (await ReadLeafItems(team, [], cancellationToken)).Items;

        public async Task<List<Feature>> GetFeaturesForPortfolio(PortfolioOnItsConnection portfolio, CancellationToken cancellationToken)
            => [.. (await ReadUpperItems(portfolio, [], cancellationToken)).Items];

        public async Task<LeafItemRead> ReadLeafItems(TeamOnItsConnection unit, IReadOnlyCollection<string> storedIds, CancellationToken cancellationToken)
        {
            var (kept, unreadable) = await CardsFor(unit, storedIds, cancellationToken);
            return new LeafItemRead([.. kept.CardsToStore.Select(card => new WorkItem(CardItem.For(card, unit.Team), unit.Team))], kept.Ids, unreadable, kept.FilesInDoubt);
        }

        public async Task<UpperItemRead> ReadUpperItems(PortfolioOnItsConnection unit, IReadOnlyCollection<string> storedIds, CancellationToken cancellationToken)
        {
            var (kept, unreadable) = await CardsFor(unit, storedIds, cancellationToken);
            return new UpperItemRead([.. kept.CardsToStore.Select(card => new Feature(CardItem.For(card, unit.Portfolio)))], kept.Ids, unreadable, kept.FilesInDoubt);
        }

        public Task<ConnectionValidationResult> ValidateConnection(WorkTrackingSystemConnection connection) => VerdictOf(async () =>
        {
            var (_, workflows) = await Read(connection, CancellationToken.None);
            _ = UsableIn(workflows);
        });

        public Task<ConnectionValidationResult> ValidateTeamSettings(TeamOnItsConnection team) => VerdictOf(() => FolderOf(team, CancellationToken.None));

        public Task<ConnectionValidationResult> ValidatePortfolioSettings(PortfolioOnItsConnection portfolio)
            => VerdictOf(() => FolderOf(portfolio, CancellationToken.None));

        public async Task<IEnumerable<Board>> GetBoards(WorkTrackingSystemConnection workTrackingSystemConnection)
        {
            var (_, workflows) = await Read(workTrackingSystemConnection, CancellationToken.None);
            return UsableIn(workflows).Select(file => new Board { Id = file.Path, Name = $"{file.Path} ({file.Key})" });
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

        private async Task<(KeptItems Kept, IReadOnlyList<UnreadableItem> Unreadable)> CardsFor(UnitOnItsConnection unit, IReadOnlyCollection<string> storedIds, CancellationToken cancellationToken)
        {
            var folder = await FolderOf(unit, cancellationToken);
            return (folder.KeptAmong(storedIds, [.. unit.Unit.AllStates]), [.. folder.Unreadable.Select(card => new UnreadableItem(card.Name, card.Reason))]);
        }

        private async Task<CardFolder> FolderOf(UnitOnItsConnection unit, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(unit.Unit.DataRetrievalValue))
            {
                throw KanbanAsCodeReadException.NoPathEntered();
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

        private static IReadOnlyList<WorkflowFile> UsableIn(WorkflowFiles workflows) => workflows switch
        {
            { Usable.Count: > 0 } => workflows.Usable,
            { Mistakes.Count: > 0 } => throw KanbanAsCodeReadException.WorkflowFileRefused(string.Join(" ", workflows.Mistakes)),
            _ => throw KanbanAsCodeReadException.NoWorkflowFile(),
        };

        private static WorkflowFile TheFileAt(string path, WorkflowFiles workflows) => workflows.At(path) switch
        {
            WorkflowFileVerdict.Usable usable => usable.File,
            WorkflowFileVerdict.Refused refused => throw KanbanAsCodeReadException.ChosenFileRefused(refused.Message),
            var other => throw new UnreachableException($"No answer is written for {other}."),
        };

        private async Task<(IReadOnlyList<CardFile> MarkdownFiles, WorkflowFiles Workflows)> Read(WorkTrackingSystemConnection connection, CancellationToken cancellationToken)
        {
            var branch = ValueOf(connection, CardRepositoryOptionNames.Branch).Trim();
            var address = CardRepositoryAddress.From(ValueOf(connection, CardRepositoryOptionNames.Address), TokenOf(connection));
            var files = await repositories.ReadAsync(address, branch, cancellationToken);
            return (files.MarkdownFiles, WorkflowFiles.From(files.MarkdownFiles, branch));
        }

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
