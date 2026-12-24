namespace Lighthouse.Backend.Modules.Access.Domain
{
    public class ApiKeyValidationResult
    {
        public bool IsValid { get; set; }

        public int? ApiKeyId { get; set; }

        public ApiKeyOwnerResolutionState OwnerResolutionState { get; set; } = ApiKeyOwnerResolutionState.Unlinked;

        public string? OwnerSubject { get; set; }

        public string? OwnerDisplayName { get; set; }

        public string? OwnerEmail { get; set; }

        /// <summary>Set only when the key was not checked because too many were: how long to wait before sending it again.</summary>
        public TimeSpan? RetryAfter { get; private init; }

        public static ApiKeyValidationResult TooManyAttempts(TimeSpan wait) => new() { IsValid = false, RetryAfter = wait };
    }
}
