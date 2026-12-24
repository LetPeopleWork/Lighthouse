namespace Lighthouse.Backend.Configuration
{
    public class FixedWindowPolicyConfiguration
    {
        public int PermitLimit { get; set; }

        public int WindowSeconds { get; set; }

        public int QueueLimit { get; set; }
    }
}
