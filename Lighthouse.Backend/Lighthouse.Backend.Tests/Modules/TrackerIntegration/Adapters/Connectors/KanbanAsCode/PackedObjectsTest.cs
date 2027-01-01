using System.Buffers;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>Unpacks what a small writer packed. The made-up objects are the expected result, with IDs the writer worked out.</summary>
    [TestFixture]
    public class PackedObjectsTest
    {
        private const int MuchMoreThanAnyMadePack = 20_000_000;

        private const int AMegabyte = 1_000_000;

        [Test]
        public void WhatWasPacked_IsFoundByItsId()
        {
            SeededProperty.Holds(MadePack.By, pack => pack.Smaller(), pack =>
            {
                try
                {
                    return WhatDiffers(pack, pack.Packed(), mayBeMissing: false);
                }
                catch (KanbanAsCodeReadException refusal)
                {
                    return $"it is refused: {refusal.Message}";
                }
            });
        }

        [Test]
        public void AnAnswerThatWasDamaged_IsRefused_OrGivesNothingElseUnderAnId()
        {
            SeededProperty.Holds(DamagedPack.By, damaged => damaged.Smaller(), damaged =>
            {
                try
                {
                    return WhatDiffers(damaged.Pack, damaged.Packed(), mayBeMissing: true);
                }
                catch (KanbanAsCodeReadException)
                {
                    return null;
                }
#pragma warning disable CA1031 // any other exception is the crash this test looks for
                catch (Exception crash)
#pragma warning restore CA1031
                {
                    return $"reading it ends with {crash.GetType().Name}";
                }
            });
        }

        private static IEnumerable<TestCaseData> AnswersGitWouldNotGive()
        {
            byte[] content = [1, 2, 3, 4, 5, 6, 7, 8, 9];
            var changes = PackWriter.Changes(content, [1, 2, 3]);

            yield return Row("A file shorter than announced", writer => writer.Add(PackWriter.File, content, announced: 10).Pack());
            yield return Row("A file longer than announced", writer => writer.Add(PackWriter.File, content, announced: 8).Pack());
            yield return Row("A file with content that was announced as empty", writer => writer.Add(PackWriter.File, content, announced: 0).Pack());
            yield return Row("Changes to themselves", writer => writer.AddChangesAt(distance: 0, changes).Pack());
            yield return Row("Changes to something that begins elsewhere", writer => writer.Add(PackWriter.File, content).AddChangesAt(distance: 3, changes).Pack());
            yield return Row("Changes to something before the first object", writer => writer.AddChangesAt(distance: 5_000, changes).Pack());
            yield return Row("Changes to something so far away that the number no longer fits", writer => writer.Add(PackWriter.File, content).AddChangesAt(writer.Position - PackWriter.FirstPosition + (Int128.One << 64), changes).Pack());
            yield return Row("Changes to an object that is not there", writer => writer.AddChangesTo(new byte[20], changes).Pack());
            yield return Row("Changes to two things that are not there, one named by its position and one by its ID", writer => writer.Add(PackWriter.File, content).AddChangesAt(distance: 3, changes).AddChangesTo(new byte[20], changes).Pack());
            yield return Row("A kind git does not have", writer => writer.Add(kind: 5, content).Pack());
            yield return Row("The kind 0", writer => writer.Add(kind: 0, content).Pack());
            yield return Row("A size that is no number any more", _ => PackWriter.Sealed(ObjectFormat.Sha1, [.. "PACK"u8, 0, 0, 0, 2, 0, 0, 0, 1, 0xbf, .. Enumerable.Repeat((byte)0xff, 8), 0x7f]));
            yield return Row("More objects announced than sent", writer => writer.Add(PackWriter.File, content).Pack(announced: 2));
            yield return Row("Fewer objects announced than sent", writer => writer.Add(PackWriter.File, content).Pack(announced: 0));
            yield return Row("Another version of the format", _ => PackWriter.Sealed(ObjectFormat.Sha1, [.. "PACK"u8, 0, 0, 0, 3, 0, 0, 0, 0]));
            yield return Row("No pack at all", _ => PackWriter.Sealed(ObjectFormat.Sha1, [.. "pack"u8, 0, 0, 0, 2, 0, 0, 0, 0]));
            yield return Row("Nothing", _ => []);

            static TestCaseData Row(string name, Func<PackWriter, byte[]> pack) => new TestCaseData(pack(new PackWriter(ObjectFormat.Sha1))) { TestName = name };
        }

        [TestCaseSource(nameof(AnswersGitWouldNotGive))]
        public void WhatGitWouldNotSend_IsRefused(byte[] answer)
        {
            Refusals.AssertNotUnderstood(() => Unpack(answer, MuchMoreThanAnyMadePack));
        }

        [Test]
        public async Task AFileWhoseContentIsCut_EndsTheReadInsteadOfWaitingForMore()
        {
            var whole = new PackWriter(ObjectFormat.Sha1).Add(PackWriter.File, [1, 2, 3, 4, 5, 6, 7, 8, 9]).Pack();
            var cut = PackWriter.Sealed(ObjectFormat.Sha1, whole[..^(ObjectFormat.Sha1.IdLength + 6)]);

            // A read that goes on for ever would otherwise stop the whole test run.
            await Task.Run(() => Refusals.AssertNotUnderstood(() => Unpack(cut, MuchMoreThanAnyMadePack))).WaitAsync(TimeSpan.FromSeconds(30));
        }

        [Test]
        public void AWrongChecksumAtTheEnd_IsRefused()
        {
            var answer = new PackWriter(ObjectFormat.Sha1).Add(PackWriter.File, [1, 2, 3]).Pack();
            answer[^1] ^= 1;

            Refusals.AssertNotUnderstood(() => Unpack(answer, MuchMoreThanAnyMadePack));
        }

        [Test]
        public void AnObject_IsNotFoundAsSomethingElse()
        {
            byte[] content = [1, 2, 3];
            var objects = Unpack(new PackWriter(ObjectFormat.Sha1).Add(PackWriter.File, content).Pack(), MuchMoreThanAnyMadePack);
            var id = new ObjectId(PackWriter.IdOf(ObjectFormat.Sha1, PackWriter.File, content));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(objects.File(id), Is.EqualTo(content));
            Assert.That(objects.Folder(id), Is.Null);
            Assert.That(objects.Commit(id), Is.Null);
        }

        [Test]
        public void ATagAmongTheObjects_IsPassedOver()
        {
            const int Tag = 4;
            byte[] content = [1, 2, 3];
            var objects = Unpack(new PackWriter(ObjectFormat.Sha1).Add(Tag, [4, 5]).Add(PackWriter.File, content).Pack(), MuchMoreThanAnyMadePack);

            Assert.That(objects.File(new ObjectId(PackWriter.IdOf(ObjectFormat.Sha1, PackWriter.File, content))), Is.EqualTo(content));
        }

        [Test]
        public void AVeryLongChainOfChanges_IsFollowedToItsEnd()
        {
            const int Links = 50_000;
            byte[] last = [1];
            var writer = new PackWriter(ObjectFormat.Sha1).Add(PackWriter.File, last);
            var before = PackWriter.FirstPosition;
            for (var link = 0; link < Links; link++)
            {
                byte[] next = [(byte)link, (byte)(link >> 8)];
                var here = writer.Position;
                writer.AddChangesAt(here - before, PackWriter.Changes(last, next));
                (before, last) = (here, next);
            }

            var objects = Unpack(writer.Pack(), MuchMoreThanAnyMadePack);

            Assert.That(objects.File(new ObjectId(PackWriter.IdOf(ObjectFormat.Sha1, PackWriter.File, last))), Is.EqualTo(last));
        }

        [Test]
        public void AnObject_TakesItsSizeAndALittleMore()
        {
            var answer = new PackWriter(ObjectFormat.Sha1).Add(PackWriter.File, new byte[1_000]).Pack();

            Refusals.AssertItTakesExactly(200 + 1_000, allowance => Unpack(answer, allowance));
        }

        [Test]
        public void Changes_TakeTheirOwnSizeAndTheSizeOfWhatTheyMake()
        {
            byte[] changed = [.. new byte[1_000], 1, 2, 3];
            var changes = PackWriter.Changes(new byte[1_000], changed);
            var writer = new PackWriter(ObjectFormat.Sha1);
            var answer = writer.Add(PackWriter.File, new byte[1_000]).AddChangesAt(writer.Position - PackWriter.FirstPosition, changes).Pack();

            Refusals.AssertItTakesExactly(200 + 1_000 + 200 + changes.Length + 1_003, allowance => Unpack(answer, allowance));
        }

        [Test]
        public void AnAnnouncedSize_IsCountedBeforeThereIsMemoryForIt()
        {
            var answer = new PackWriter(ObjectFormat.Sha1).Add(PackWriter.File, [1], announced: 50 * AMegabyte).Pack();

            AssertThatLittleMemoryIsTaken(() => Refusals.AssertTooLarge(AMegabyte, () => Unpack(answer, AMegabyte)));
        }

        [Test]
        public void AnAnnouncedNumberOfObjects_TakesNoMemory()
        {
            var answer = new PackWriter(ObjectFormat.Sha1).Add(PackWriter.File, [1]).Pack(announced: 50 * AMegabyte);

            AssertThatLittleMemoryIsTaken(() => Refusals.AssertNotUnderstood(() => Unpack(answer, MuchMoreThanAnyMadePack)));
        }

        private static void AssertThatLittleMemoryIsTaken(Action read)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            read();
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(AMegabyte));
        }

        private static string? WhatDiffers(MadePack pack, byte[] answer, bool mayBeMissing)
        {
            var objects = PackedObjects.Unpack(pack.Arriving(answer), pack.Format, new ReadAllowance(MuchMoreThanAnyMadePack));
            foreach (var (number, made) in pack.Objects.Index())
            {
                var id = new ObjectId(made.IdIn(pack.Format));
                var found = made.Kind switch
                {
                    PackWriter.Commit => objects.Commit(id),
                    PackWriter.Folder => objects.Folder(id),
                    _ => objects.File(id),
                };
                if (found is null ? !mayBeMissing : !found.AsSpan().SequenceEqual(made.Content))
                {
                    return $"number {number} is {(found is null ? "not there" : "another one")}";
                }
            }

            return null;
        }

        private static PackedObjects Unpack(byte[] answer, int mostBytes) => Unpack(answer, new ReadAllowance(mostBytes));

        private static PackedObjects Unpack(byte[] answer, ReadAllowance allowance)
            => PackedObjects.Unpack(new ReadOnlySequence<byte>(answer), ObjectFormat.Sha1, allowance);
    }
}
