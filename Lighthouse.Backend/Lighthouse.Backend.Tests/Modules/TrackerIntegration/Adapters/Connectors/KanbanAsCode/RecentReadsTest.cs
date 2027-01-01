using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;
using Microsoft.Extensions.Time.Testing;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>Who gets a kept read, who shares a download, and when both end. The test ends every download by hand and moves the clock.</summary>
    [TestFixture]
    public class RecentReadsTest
    {
        private const string OneCommit = "1111111111111111111111111111111111111111";

        private const string AnotherCommit = "2222222222222222222222222222222222222222";

        private const string ThePath = "cards/LH1-1.md";

        // 200 bytes for a file, and two for each character of its path.
        private const int SizeOfOneRead = 200 + (2 * 14);

        private static readonly TimeSpan TenMinutes = TimeSpan.FromMinutes(10);

        private static readonly TimeSpan ASecond = TimeSpan.FromSeconds(1);

        // Only ends a test that would otherwise hang. No scenario takes this long.
        private static readonly TimeSpan LongEnough = TimeSpan.FromSeconds(30);

        private FakeTimeProvider clock = null!;

        private RecentReads reads = null!;

        [SetUp]
        public void SetUp()
        {
            clock = new FakeTimeProvider();
            reads = ReadsKeeping(CardRepositoryReadSettings.Default.MostBytesKept);
        }

        [TearDown]
        public void TearDown() => reads.Dispose();

        [TestCase("one token")]
        [TestCase("another token")]
        [TestCase(null)]
        public async Task ACommitThatWasJustRead_IsNotDownloadedAgain_WhateverTokenTheServerAdmits(string? token)
        {
            var files = await ReadNow(await Named(token: "one token"));

            Assert.That(await ReadNow(await Named(token: token)), Is.SameAs(files));
        }

        [Test]
        public async Task AnotherBranchWithTheSameCommit_IsNotDownloadedAgain()
        {
            using var server = new ScriptedServer().ThenNames("side-band-64k", $"{OneCommit} HEAD", $"{OneCommit} refs/heads/kanban");
            var files = await ReadNow(await Named());

            Assert.That(await ReadNow(await NewestCommit.AskAsync(server.Talk(), "kanban", CancellationToken.None)), Is.SameAs(files));
        }

        [TestCase("https://git.example.test/cards", AnotherCommit)]
        [TestCase("https://git.example.test/other", OneCommit)]
        [TestCase("https://git.example.test:8443/cards", OneCommit)]
        [TestCase("https://other.example.test/cards", OneCommit)]
        [TestCase("http://git.example.test/cards", OneCommit)]
        public async Task AnotherCommit_OrTheSameFromAnotherAddress_IsDownloadedByItself(string address, string commit)
        {
            var files = await ReadNow(await Named());

            Assert.That(await ReadNow(await Named(commit, address)), Is.Not.SameAs(files));
        }

        [Test]
        public async Task AReadIsKept_UntilTenMinutesAfterItsLastUse()
        {
            var newest = await Named();
            var files = await ReadNow(newest);

            clock.Advance(TenMinutes - ASecond);
            var used = await ReadNow(newest);
            clock.Advance(TenMinutes - ASecond);
            var usedAgain = await ReadNow(newest);
            clock.Advance(TenMinutes);
            var late = await ReadNow(newest);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(used, Is.SameAs(files));
            Assert.That(usedAgain, Is.SameAs(files));
            Assert.That(late, Is.Not.SameAs(files));
        }

        [TestCase(SizeOfOneRead, true)]
        [TestCase(SizeOfOneRead - 1, false)]
        public async Task AReadThatDoesNotFit_IsUsedButNotKept(int mostBytesKept, bool isKept)
        {
            reads.Dispose();
            reads = ReadsKeeping(mostBytesKept);
            var newest = await Named();

            var files = await ReadNow(newest);

            Assert.That(await ReadNow(newest), isKept ? Is.SameAs(files) : Is.Not.SameAs(files));
        }

        [Test]
        public async Task ThereIsRoomAgain_AsSoonAsAnotherReadIsDropped_WithoutAnybodyAskingForIt()
        {
            reads.Dispose();
            reads = ReadsKeeping(SizeOfOneRead);
            var (first, second) = (await Named(), await Named(AnotherCommit));
            var files = await ReadNow(first);
            var doesNotFit = await ReadNow(second);
            var firstIsStillKept = await ReadNow(first);

            clock.Advance(TenMinutes);
            var fits = await ReadNow(second);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(firstIsStillKept, Is.SameAs(files));
            Assert.That(fits, Is.Not.SameAs(doesNotFit));
            Assert.That(await ReadNow(second), Is.SameAs(fits));
        }

        [Test]
        public async Task ReadsAtTheSameMomentWithTheSameToken_ShareOneDownload()
        {
            var (first, second) = (new HandMadeDownload(), new HandMadeDownload());
            var one = reads.ReadAsync(await Named(token: "a token"), first.Run, CancellationToken.None);
            await first.Started.WaitAsync(LongEnough);
            var another = reads.ReadAsync(await Named(token: "a token"), second.Run, CancellationToken.None);

            first.EndWith(SomeFiles());

            using var _ = Assert.EnterMultipleScope();
            Assert.That(await another.WaitAsync(LongEnough), Is.SameAs(await one.WaitAsync(LongEnough)));
            Assert.That(second.Started.IsCompleted, Is.False);
        }

        [Test]
        public async Task SomebodyWithAnotherToken_GetsADownloadAndAReasonOfTheirOwn()
        {
            var (first, second) = (new HandMadeDownload(), new HandMadeDownload());
            var one = reads.ReadAsync(await Named(token: "a token"), first.Run, CancellationToken.None);
            var another = reads.ReadAsync(await Named(token: "another token"), second.Run, CancellationToken.None);
            await Task.WhenAll(first.Started, second.Started).WaitAsync(LongEnough);

            first.FailWith(KanbanAsCodeReadException.NotFoundOrNoAccess());
            var files = SomeFiles();
            second.EndWith(files);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(() => one.WaitAsync(LongEnough), Throws.TypeOf<KanbanAsCodeReadException>());
            Assert.That(await another.WaitAsync(LongEnough), Is.SameAs(files));
        }

        [Test]
        public async Task SomebodyWhoCancels_LeavesAtOnceAndChangesNothingForTheOthers()
        {
            using var cancelled = new CancellationTokenSource();
            var newest = await Named();
            var download = new HandMadeDownload();
            var one = reads.ReadAsync(newest, download.Run, cancelled.Token);
            var another = reads.ReadAsync(newest, download.Run, CancellationToken.None);

            await cancelled.CancelAsync();
            Assert.That(() => one.WaitAsync(LongEnough), Throws.InstanceOf<OperationCanceledException>());

            var files = SomeFiles();
            download.EndWith(files);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(await another.WaitAsync(LongEnough), Is.SameAs(files));
            Assert.That(download.Stop.IsCancellationRequested, Is.False);
        }

        [Test]
        public async Task ADownloadNobodyWaitsForAnyMore_GoesOnAndServesTheNextOne()
        {
            using var cancelled = new CancellationTokenSource();
            var newest = await Named();
            var download = new HandMadeDownload();
            var given = reads.ReadAsync(newest, download.Run, cancelled.Token);
            await download.Started.WaitAsync(LongEnough);
            await cancelled.CancelAsync();
            Assert.That(() => given.WaitAsync(LongEnough), Throws.InstanceOf<OperationCanceledException>());

            var next = reads.ReadAsync(newest, _ => throw new InvalidOperationException("A second download was started."), CancellationToken.None);
            var files = SomeFiles();
            download.EndWith(files);

            Assert.That(await next.WaitAsync(LongEnough), Is.SameAs(files));
        }

        [Test]
        public async Task ADownloadThatFails_IsToldToEverybodyWhoWaits_AndTheNextReadStartsANewOne()
        {
            var newest = await Named();
            var download = new HandMadeDownload();
            var one = reads.ReadAsync(newest, download.Run, CancellationToken.None);
            var another = reads.ReadAsync(newest, download.Run, CancellationToken.None);

            var reason = KanbanAsCodeReadException.NotReached("git.example.test");
            download.FailWith(reason);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(() => one.WaitAsync(LongEnough), Throws.Exception.SameAs(reason));
            Assert.That(() => another.WaitAsync(LongEnough), Throws.Exception.SameAs(reason));
            Assert.That(async () => await ReadNow(newest), Throws.Nothing);
        }

        [Test]
        public async Task TwoDownloadsRunAtOnce_AndNeverMore()
        {
            var (inside, most) = (0, 0);
            var gate = new Lock();
            var twoAreInside = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            async Task<CardRepositoryFiles> Download(CancellationToken stop)
            {
                lock (gate)
                {
                    inside++;
                    most = Math.Max(most, inside);
                    if (inside == 2)
                    {
                        twoAreInside.TrySetResult();
                    }
                }

                await twoAreInside.Task.WaitAsync(LongEnough, stop);
                for (var turn = 0; turn < 100; turn++)
                {
                    await Task.Yield();
                }

                lock (gate)
                {
                    inside--;
                }

                return SomeFiles();
            }

            var repositories = new List<NewestCommit>();
            for (var number = 0; number < 20; number++)
            {
                repositories.Add(await Named(address: $"https://git.example.test/{number}"));
            }

            await Task.WhenAll(repositories.Select(newest => reads.ReadAsync(newest, Download, CancellationToken.None))).WaitAsync(LongEnough);

            Assert.That(most, Is.EqualTo(2));
        }

        [Test]
        public async Task AsManyFailuresAsThereArePlaces_StillLeaveRoomForTheNextDownload()
        {
            var newest = await Named();
            for (var failure = 0; failure < 2; failure++)
            {
                Assert.That(
                    () => reads.ReadAsync(newest, _ => throw KanbanAsCodeReadException.NotUnderstood(), CancellationToken.None).WaitAsync(LongEnough),
                    Throws.TypeOf<KanbanAsCodeReadException>());
            }

            Assert.That(() => ReadNow(newest), Throws.Nothing);
        }

        [Test]
        public async Task WhenLighthouseStops_ARunningDownloadEnds()
        {
            var download = new HandMadeDownload();
            var waiting = reads.ReadAsync(await Named(), download.Run, CancellationToken.None);
            await download.Started.WaitAsync(LongEnough);

            reads.Dispose();

            Assert.That(() => waiting.WaitAsync(LongEnough), Throws.InstanceOf<OperationCanceledException>());
        }

        [Test]
        public async Task ADownloadThatEndsAfterLighthouseStopped_IsStillGivenToWhoeverWaits()
        {
            var (started, ending) = (new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously), new TaskCompletionSource<CardRepositoryFiles>(TaskCreationOptions.RunContinuationsAsynchronously));
            var waiting = reads.ReadAsync(
                await Named(),
                _ =>
                {
                    started.SetResult();
                    return ending.Task;
                },
                CancellationToken.None);
            await started.Task.WaitAsync(LongEnough);

            reads.Dispose();
            var files = SomeFiles();
            ending.SetResult(files);

            Assert.That(await waiting.WaitAsync(LongEnough), Is.SameAs(files));
        }

        private static Task<NewestCommit> Named(string commit = OneCommit, string address = ScriptedServer.TheAddress, string? token = null)
            => ScriptedServer.Names(commit, "side-band-64k", address, token);

        private static CardRepositoryFiles SomeFiles() => new([new CardFile(ThePath, new CardHeader.Missing())]);

        private RecentReads ReadsKeeping(long mostBytes) => new(CardRepositoryReadSettings.Default with { MostBytesKept = mostBytes }, clock);

        /// <summary>A read whose download, if it needs one, ends at once.</summary>
        private Task<CardRepositoryFiles> ReadNow(NewestCommit newest) => reads.ReadAsync(newest, _ => Task.FromResult(SomeFiles()), CancellationToken.None).WaitAsync(LongEnough);

        private sealed class HandMadeDownload
        {
            private readonly TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);

            private readonly TaskCompletionSource<CardRepositoryFiles> ending = new(TaskCreationOptions.RunContinuationsAsynchronously);

            public Task Started => started.Task;

            public CancellationToken Stop { get; private set; }

            public Task<CardRepositoryFiles> Run(CancellationToken stop)
            {
                Stop = stop;
                started.TrySetResult();
                return ending.Task.WaitAsync(stop);
            }

            public void EndWith(CardRepositoryFiles files) => ending.SetResult(files);

            public void FailWith(Exception reason) => ending.SetException(reason);
        }
    }
}
