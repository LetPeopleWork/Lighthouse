using HotChocolate;
using Lighthouse.Backend.Modules.Access.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>Why nothing was stored.</summary>
    /// <param name="Message">A sentence that is shown as it stands.</param>
    public sealed record ConnectionRefusal(ConnectionRefusalReason Reason, string Message)
    {
        public static ConnectionRefusal ChangedMeanwhile { get; } = new(ConnectionRefusalReason.ChangedMeanwhile, "This connection was changed by someone else since you opened it. Reload to get the latest values, then re-apply your change.");

        public static ConnectionRefusal SecretNeeded { get; } = new(ConnectionRefusalReason.SecretNeeded, "Enter the secret again to save this connection.");

        public static ConnectionRefusal NotPremium { get; } = new(ConnectionRefusalReason.NotPremium, "Your current plan does not include this change.");

        public static ConnectionRefusal FieldInUse(string sentence) => new(ConnectionRefusalReason.FieldInUse, sentence);

        public static ConnectionRefusal NotAccepted(IEnumerable<string> reasons) => new(ConnectionRefusalReason.NotAccepted, string.Join(" ", reasons));

        internal static GraphQLException NoSuchConnection()
            => new(ErrorBuilder.New().SetMessage("No such connection.").SetCode(UnitRefusalCodes.NotFound).Build());

        /// <summary>Answers a save that someone else's save overtook, between reading the connection and writing it.</summary>
        internal static async Task<T> WhenOvertaken<T>(Func<Task<T>> save, Func<ConnectionRefusal, T> refused)
        {
            try
            {
                return await save();
            }
            catch (DbUpdateConcurrencyException)
            {
                return refused(ChangedMeanwhile);
            }
        }
    }
}
