using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.API.DTO
{
    public class WorkTrackingSystemConnectionOptionDto
    {
        public WorkTrackingSystemConnectionOptionDto()
        {            
        }

        public WorkTrackingSystemConnectionOptionDto(WorkTrackingSystemConnectionOption option)
            : this(ListedConnectionOption.Of(option))
        {
        }

        public WorkTrackingSystemConnectionOptionDto(ListedConnectionOption option)
        {
            Key = option.Key;
            IsSecret = option.IsSecret;
            Value = option.Value;
            IsOptional = option.IsOptional;
            SecretState = option.SecretState;
        }

        public string Key { get; set; }

        public string Value { get; set; }

        public bool IsSecret { get; set; }

        public bool IsOptional { get; set; }

        public SecretState? SecretState { get; set; }
    }
}
