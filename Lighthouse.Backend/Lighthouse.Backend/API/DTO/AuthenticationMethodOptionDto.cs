using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.API.DTO
{
    public class AuthenticationMethodOptionDto
    {
        public required string Key { get; init; }

        public required string DisplayName { get; init; }

        public required bool IsSecret { get; init; }

        public bool IsOptional { get; init; }

        public static AuthenticationMethodOptionDto FromSchema(AuthenticationMethodOption option)
        {
            return new AuthenticationMethodOptionDto
            {
                Key = option.Key,
                DisplayName = option.DisplayName,
                IsSecret = option.IsSecret,
                IsOptional = option.IsOptional
            };
        }
    }
}
