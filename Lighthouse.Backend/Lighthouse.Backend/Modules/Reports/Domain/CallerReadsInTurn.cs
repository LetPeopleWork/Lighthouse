namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>
    /// Lets the lookups about whoever asks run one after another. Fields of one request are answered at the same moment,
    /// and these lookups use the request's one database context, which allows only one use at a time.
    /// </summary>
    public sealed class CallerReadsInTurn : IDisposable
    {
        private readonly SemaphoreSlim turn = new(1, 1);

        public async Task<T> Run<T>(Func<Task<T>> read, CancellationToken cancellationToken)
        {
            await turn.WaitAsync(cancellationToken);
            try
            {
                return await read();
            }
            finally
            {
                turn.Release();
            }
        }

        public void Dispose() => turn.Dispose();
    }
}
