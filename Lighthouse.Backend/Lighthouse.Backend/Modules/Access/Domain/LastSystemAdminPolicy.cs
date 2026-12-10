using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Modules.Access.Domain
{
    /// <summary>The last System Admin stays. A person who holds the role in two rows is still one System Admin.</summary>
    public sealed class LastSystemAdminPolicy(IEnumerable<int> userIdOfEachSystemAdminRow)
    {
        private readonly HashSet<int> systemAdmins = [.. userIdOfEachSystemAdminRow];

        public RbacOperationResult Removing(int userId)
        {
            return systemAdmins.SetEquals([userId])
                ? RbacOperationResult.Failure(RbacOperationErrorCodes.LastSystemAdmin, "Cannot remove the last System Admin.")
                : RbacOperationResult.Success();
        }
    }
}
