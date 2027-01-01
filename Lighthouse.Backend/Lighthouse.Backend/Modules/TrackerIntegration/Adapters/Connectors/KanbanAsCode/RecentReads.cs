using Microsoft.Extensions.Caching.Memory;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// Keeps what was read of a commit for a while, in memory only, and lets reads of the same commit share one download. It can
    /// only be asked with a <see cref="NewestCommit"/>, so nobody gets cards of a repository whose server did not admit them in
    /// this very read.
    /// </summary>
    internal sealed class RecentReads(CardRepositoryReadSettings settings, TimeProvider clock) : IDisposable
    {
        private const int MostDownloadsAtOnce = 2;

        // Looking for a kept read, joining a download and starting one are a single step, and so are keeping a download and taking
        // it out of the running ones. Otherwise somebody could slip through in between and download the same commit again.
        private readonly Lock gate = new();

        // What does not fit is not kept. Nothing else is dropped for it.
        private readonly MemoryCache kept = new(new MemoryCacheOptions { SizeLimit = settings.MostBytesKept, CompactionPercentage = 0 });

        // A reason such as "the token has no access" can be true for one token only, so only reads with the same token share one.
        private readonly Dictionary<(CardRepositoryAddress AddressAndToken, ObjectId Commit), Task<CardRepositoryFiles>> downloads = [];

        // Holds nothing that has to be given back, and a download that is just ending may still use it.
        private readonly SemaphoreSlim places = new(MostDownloadsAtOnce);

        private readonly CancellationTokenSource closing = new();

        /// <param name="newest">The commit, as the server has just named it to this connection.</param>
        /// <param name="download">
        /// Downloads that commit. It belongs to nobody who waits for it, so the token it gets ends only when Lighthouse stops, and
        /// it has to limit its time by itself. That time does not begin before it is called, which can take until a place is free.
        /// </param>
        /// <param name="cancellationToken">Stops waiting. A download that runs goes on and is kept for the next one.</param>
        public async Task<CardRepositoryFiles> ReadAsync(NewestCommit newest, Func<CancellationToken, Task<CardRepositoryFiles>> download, CancellationToken cancellationToken)
        {
            Task<CardRepositoryFiles>? running;
            lock (gate)
            {
                if (KeptOf(newest) is { } files)
                {
                    return files;
                }

                if (!downloads.TryGetValue((newest.Address, newest.Id), out running))
                {
                    running = Task.Run(() => RunAsync(newest, download), CancellationToken.None);
                    downloads.Add((newest.Address, newest.Id), running);
                }
            }

            return await running.WaitAsync(cancellationToken);
        }

        public void Dispose()
        {
            if (closing.IsCancellationRequested)
            {
                return;
            }

            closing.Cancel();
            lock (gate)
            {
                kept.Clear();
                kept.Dispose();
            }

            closing.Dispose();
        }

        private CardRepositoryFiles? KeptOf(NewestCommit newest)
        {
            if (!kept.TryGetValue(KeyOf(newest), out KeptRead? read))
            {
                return null;
            }

            read!.Timer.Change(settings.KeptFor, Timeout.InfiniteTimeSpan);
            return read.Files;
        }

        private async Task<CardRepositoryFiles> RunAsync(NewestCommit newest, Func<CancellationToken, Task<CardRepositoryFiles>> download)
        {
            CardRepositoryFiles? files = null;
            try
            {
                files = await InAFreePlaceAsync(download);
                return files;
            }
            finally
            {
                lock (gate)
                {
                    downloads.Remove((newest.Address, newest.Id));
                    if (files is not null)
                    {
                        Keep(newest, files);
                    }
                }
            }
        }

        private async Task<CardRepositoryFiles> InAFreePlaceAsync(Func<CancellationToken, Task<CardRepositoryFiles>> download)
        {
            var stop = closing.Token;
            await places.WaitAsync(stop);
            try
            {
                return await download(stop);
            }
            finally
            {
                places.Release();
            }
        }

        private void Keep(NewestCommit newest, CardRepositoryFiles files)
        {
            var key = KeyOf(newest);
            if (closing.IsCancellationRequested || kept.TryGetValue(key, out _))
            {
                return;
            }

            // The cache drops something old only when somebody uses it. The timer does it on time, and starts again at every use.
            var timer = clock.CreateTimer(_ => Drop(key), state: null, settings.KeptFor, Timeout.InfiniteTimeSpan);
            kept.Set(key, new KeptRead(files, timer), new MemoryCacheEntryOptions { Size = ReadAllowance.SizeOf(files) }
                .RegisterPostEvictionCallback((_, _, _, _) => timer.Dispose()));
        }

        private void Drop(Key key)
        {
            lock (gate)
            {
                if (!closing.IsCancellationRequested)
                {
                    kept.Remove(key);
                }
            }
        }

        // Anybody can set up a server that names the commit of a repository they may not see, so the ID alone is not enough.
        private static Key KeyOf(NewestCommit newest) => new(newest.Address.ToString(), newest.Id);

        private sealed record Key(string Address, ObjectId Commit);

        private sealed record KeptRead(CardRepositoryFiles Files, ITimer Timer);
    }
}
