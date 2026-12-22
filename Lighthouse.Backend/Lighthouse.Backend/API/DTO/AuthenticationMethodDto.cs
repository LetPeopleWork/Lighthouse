using Lighthouse.Backend.Modules.TrackerIntegration.Application;


namespace Lighthouse.Backend.API.DTO
{
    public class AuthenticationMethodDto
    {
        public required string Key { get; init; }

        public required string DisplayName { get; init; }

        public required List<AuthenticationMethodOptionDto> Options { get; init; }

        public bool IsPremium { get; init; }

        public static AuthenticationMethodDto FromSchema(AuthenticationMethod method)
        {
            return new AuthenticationMethodDto
            {
                Key = method.Key,
                DisplayName = method.DisplayName,
                IsPremium = method.IsPremium,
                Options = method.Options.Select(AuthenticationMethodOptionDto.FromSchema).ToList()
            };
        }
    }
}
