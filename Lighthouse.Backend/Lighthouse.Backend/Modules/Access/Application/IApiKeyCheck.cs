using Lighthouse.Backend.Modules.Access.Domain;

namespace Lighthouse.Backend.Modules.Access.Application
{
    public interface IApiKeyCheck
    {
        /// <summary>
        /// Validates a plaintext API key and returns owner resolution details for authentication.
        /// </summary>
        Task<ApiKeyValidationResult> ValidateApiKeyWithOwnerAsync(string plainTextKey);
    }
}
