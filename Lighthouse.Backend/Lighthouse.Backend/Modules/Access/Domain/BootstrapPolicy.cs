using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Modules.Access.Domain
{
    /// <summary>
    /// Whether anyone who signs in may make themselves the first System Admin. Configured emergency admins are System
    /// Admins from the start, so nobody may take the role by being first.
    /// </summary>
    public sealed class BootstrapPolicy(bool emergencyAdminIsConfigured, bool systemAdminIsStored)
    {
        public bool IsOpen => !emergencyAdminIsConfigured && !systemAdminIsStored;

        public RbacOperationResult Claim()
        {
            return IsOpen
                ? RbacOperationResult.Success()
                : RbacOperationResult.Failure(RbacOperationErrorCodes.AlreadyBootstrapped, "A System Admin already exists.");
        }
    }
}
