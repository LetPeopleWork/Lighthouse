using System.Globalization;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// A card repository or a folder with cards could not be read. It is thrown rather than answering fewer files, because a refresh removes what it does
    /// not find. Every message is written here: what a server says may hold a secret, so it is never repeated.
    /// </summary>
    public sealed class KanbanAsCodeReadException : WorkTrackingReadException
    {
        private const string TheWayOut = "If the cards share the repository with other files, keep them on a branch of their own and name that branch in the connection.";

        private const string TheSmallerFolder = "Choose the folder that holds only the cards.";

        // The box of the unit's form in which its workflow file is entered.
        private const string PathField = "DataRetrievalValue";

        private KanbanAsCodeReadException(string code, string message, string? fieldName = null)
            : base(ConnectionValidationResult.Failure(code, message, fieldName: fieldName))
        {
        }

        public static KanbanAsCodeReadException NoWebAddress()
            => new("invalid_address", "Enter the address of the repository as a web address that starts with https://.");

        public static KanbanAsCodeReadException SignInInTheAddress()
            => new("invalid_address", "Enter the address without a user name or password. An access token has a field of its own.");

        public static KanbanAsCodeReadException MoreThanAnAddress()
            => new("invalid_address", "Enter the address of the repository without the part that starts with ? or #.");

        public static KanbanAsCodeReadException TokenWithoutEncryption()
            => new("token_needs_https", "An access token is only sent over https. Enter an address that starts with https://.");

        public static KanbanAsCodeReadException NotFoundOrNoAccess()
            => new("repository_not_found", "The repository was not found, or the token has no access to it.");

        public static KanbanAsCodeReadException Moved(string newAddress)
            => new("repository_moved", $"The repository has another address now. Enter {newAddress} instead.");

        public static KanbanAsCodeReadException NotARepository()
            => new("not_a_repository", "This address is not a git repository.");

        public static KanbanAsCodeReadException ServerError(string host, int status)
            => new("server_error", $"The server {host} answered with the error {status.ToString(CultureInfo.InvariantCulture)}. Try again later.");

        public static KanbanAsCodeReadException NotReached(string host)
            => new("server_not_reached", $"The server {host} could not be reached, or the connection to it broke off. Check the address and try again.");

        public static KanbanAsCodeReadException NotTrusted(string host)
            => new("certificate_not_trusted", $"No secure connection to {host} is possible, because Lighthouse does not trust its certificate.");

        public static KanbanAsCodeReadException TookTooLong(TimeSpan limit)
            => new("too_slow", $"Reading the repository was not finished after {limit.TotalSeconds.ToString(CultureInfo.InvariantCulture)} seconds, so Lighthouse stopped. {TheWayOut}");

        public static KanbanAsCodeReadException TooLarge(long limitInBytes)
            => new("too_large", $"Reading the repository needs more than {(limitInBytes / 1_000_000d).ToString(CultureInfo.InvariantCulture)} MB, so Lighthouse stopped. {TheWayOut}");

        public static KanbanAsCodeReadException NoCommit()
            => new("no_commit", "The default branch of this repository has no commit yet.");

        public static KanbanAsCodeReadException NoSuchBranch(string branch)
            => new("no_such_branch", $"There is no branch '{branch}' in this repository.");

        /// <param name="sentence">Why the folder on this machine may not or cannot be read.</param>
        public static KanbanAsCodeReadException FolderRefused(string sentence) => new("folder_not_readable", sentence);

        public static KanbanAsCodeReadException FolderTookTooLong()
            => new("too_slow", $"Reading the folder took too long, so Lighthouse stopped. {TheSmallerFolder}");

        public static KanbanAsCodeReadException FolderTooLarge()
            => new("too_large", $"Reading the folder needs too much memory, so Lighthouse stopped. {TheSmallerFolder}");

        /// <param name="place">What the connection reads: a repository or a folder.</param>
        public static KanbanAsCodeReadException NoWorkflowFile(string place)
            => new("no_workflow_file", $"No workflow file found in this {place}.");

        /// <param name="place">What the connection reads: a repository or a folder.</param>
        public static KanbanAsCodeReadException NoPathEntered(string place)
            => new("no_workflow_file_chosen", $"Enter the path of a workflow file in the {place}, for example features/workflow.md.", PathField);

        public static KanbanAsCodeReadException WorkflowFileRefused(string reason) => new("workflow_file_refused", reason);

        /// <summary>The file a unit names cannot be used, which is put right in the unit's form or in the file.</summary>
        public static KanbanAsCodeReadException ChosenFileRefused(string reason) => new("workflow_file_refused", reason, PathField);

        public static KanbanAsCodeReadException NotUnderstood()
            => new("not_understood", "The repository could not be read, because the server did not answer the way git expects.");
    }
}
