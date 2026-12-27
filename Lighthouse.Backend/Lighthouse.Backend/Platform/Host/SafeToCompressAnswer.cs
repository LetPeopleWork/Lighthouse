namespace Lighthouse.Backend.Platform.Host
{
    /// <summary>
    /// Among the features of a request when its answer holds only fields somebody vouched for. The request's method cannot
    /// say that, because GraphQL questions are posted. Without it a posted answer stays uncompressed.
    /// </summary>
    public sealed class SafeToCompressAnswer
    {
        public static readonly SafeToCompressAnswer Vouched = new();

        private SafeToCompressAnswer()
        {
        }
    }
}
