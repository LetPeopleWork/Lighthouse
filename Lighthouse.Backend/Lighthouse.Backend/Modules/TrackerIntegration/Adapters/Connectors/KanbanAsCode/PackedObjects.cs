using System.Buffers;
using System.Buffers.Binary;
using System.IO.Compression;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// The commits, folders and files of one answer. Each is found by the ID that is computed from its content, never by one the
    /// server names, so an object that was changed on the way is not there.
    /// </summary>
    internal sealed class PackedObjects
    {
        private readonly Dictionary<ObjectId, PackedObject> objects;

        private PackedObjects(ObjectFormat format, Dictionary<ObjectId, PackedObject> objects)
        {
            Format = format;
            this.objects = objects;
        }

        // The numbers are the ones git uses in an answer.
        private enum Kind
        {
            Commit = 1,
            Folder = 2,
            File = 3,
            Tag = 4,
        }

        public ObjectFormat Format { get; }

        /// <exception cref="KanbanAsCodeReadException">The answer is not complete, was changed, or needs more than the allowance.</exception>
        public static PackedObjects Unpack(ReadOnlySequence<byte> answer, ObjectFormat format, ReadAllowance allowance)
        {
            using var unpacking = new Unpacking(answer, format, allowance);
            return new PackedObjects(format, unpacking.AllObjects());
        }

        public byte[]? Commit(ObjectId id) => Find(Kind.Commit, id);

        public byte[]? Folder(ObjectId id) => Find(Kind.Folder, id);

        public byte[]? File(ObjectId id) => Find(Kind.File, id);

        private byte[]? Find(Kind kind, ObjectId id) => objects.TryGetValue(id, out var found) && found.Kind == kind ? found.Content : null;

        private sealed record PackedObject(Kind Kind, byte[] Content);

        /// <summary>An object that is sent as changes to another one, in a list of all that wait for the same one.</summary>
        private sealed record Waiting(long Position, byte[] Changes, Waiting? Next);

        private sealed class Unpacking(ReadOnlySequence<byte> answer, ObjectFormat format, ReadAllowance allowance) : IDisposable
        {
            private const int ChangesByPosition = 6;

            private const int ChangesById = 7;

            private readonly ZLibDecoder decoder = new();

            private readonly Dictionary<ObjectId, PackedObject> objects = [];

            private readonly Stack<(long Position, PackedObject Object)> complete = [];

            private readonly Dictionary<long, Waiting> waitingForAPosition = [];

            private readonly Dictionary<ObjectId, Waiting> waitingForAnId = [];

            private ReadOnlySequence<byte> rest;

            // The checksum at the end is no longer part of the rest when the objects are read.
            private long Position => answer.Length - format.IdLength - rest.Length;

            public Dictionary<ObjectId, PackedObject> AllObjects()
            {
                CheckTheChecksum();
                for (var left = NumberOfObjects(); left > 0; left--)
                {
                    ReadOne();
                }

                // An object that others build on may come after them, and what is built can itself be built on.
                while (complete.TryPop(out var next))
                {
                    var id = format.IdOf(NameOf(next.Object.Kind), next.Object.Content);
                    objects.TryAdd(id, next.Object);
                    BuildOn(next.Object, waitingForAPosition, next.Position);
                    BuildOn(next.Object, waitingForAnId, id);
                }

                return rest.IsEmpty && waitingForAPosition.Count + waitingForAnId.Count == 0 ? objects : throw KanbanAsCodeReadException.NotUnderstood();
            }

            public void Dispose() => decoder.Dispose();

            private void CheckTheChecksum()
            {
                if (answer.Length < format.IdLength)
                {
                    throw KanbanAsCodeReadException.NotUnderstood();
                }

                var objectsEnd = answer.Length - format.IdLength;
                rest = answer.Slice(objectsEnd);
                if (NextId() != format.ChecksumOf(answer.Slice(0, objectsEnd)))
                {
                    throw KanbanAsCodeReadException.NotUnderstood();
                }

                rest = answer.Slice(0, objectsEnd);
            }

            private uint NumberOfObjects()
            {
                Span<byte> start = stackalloc byte[12];
                Next(start);
                return start[..8].SequenceEqual("PACK\0\0\0\u0002"u8) ? BinaryPrimitives.ReadUInt32BigEndian(start[8..]) : throw KanbanAsCodeReadException.NotUnderstood();
            }

            private void ReadOne()
            {
                allowance.TakeOneThing();
                var position = Position;
                var (kind, size) = KindAndSize();
                switch (kind)
                {
                    case >= (int)Kind.Commit and <= (int)Kind.Tag:
                        complete.Push((position, new PackedObject((Kind)kind, Content(size))));
                        break;
                    case ChangesByPosition:
                        Wait(waitingForAPosition, EarlierPosition(position), position, size);
                        break;
                    case ChangesById:
                        Wait(waitingForAnId, NextId(), position, size);
                        break;
                    default:
                        throw KanbanAsCodeReadException.NotUnderstood();
                }
            }

            private void Wait<T>(Dictionary<T, Waiting> waiting, T other, long position, long size)
                where T : notnull
                => waiting[other] = new Waiting(position, Content(size), waiting.GetValueOrDefault(other));

            private void BuildOn<T>(PackedObject other, Dictionary<T, Waiting> waiting, T itsName)
                where T : notnull
            {
                waiting.Remove(itsName, out var next);
                for (; next is not null; next = next.Next)
                {
                    complete.Push((next.Position, other with { Content = Delta.Apply(other.Content, next.Changes, allowance) }));
                }
            }

            private (int Kind, long Size) KindAndSize()
            {
                var next = NextByte();
                var kind = (next >> 4) & 0x07;
                long size = next & 0x0f;
                var shift = 4;
                while (next >= 0x80)
                {
                    const int LastShiftThatFits = 56;
                    next = shift <= LastShiftThatFits ? NextByte() : throw KanbanAsCodeReadException.NotUnderstood();
                    size |= (long)(next & 0x7f) << shift;
                    shift += 7;
                }

                return (kind, size);
            }

            // The server chooses this number. Only one that lies between the first object and this one is taken, because numbers made to
            // collide in the list of those that wait would make every further one slower.
            private long EarlierPosition(long position)
            {
                const int FirstObject = 12;
                var distance = DistanceUpTo(position - FirstObject);
                return distance > 0 ? position - distance : throw KanbanAsCodeReadException.NotUnderstood();
            }

            // Git adds one for every further byte, so that no distance can be written in two ways.
            private long DistanceUpTo(long longest)
            {
                var next = NextByte();
                long distance = next & 0x7f;
                while (next >= 0x80 && distance <= longest)
                {
                    next = NextByte();
                    distance = ((distance + 1) << 7) | (long)(next & 0x7f);
                }

                return distance <= longest ? distance : throw KanbanAsCodeReadException.NotUnderstood();
            }

            // An object does not say where it ends. The decoder does, and it checks the content while it unpacks.
            private byte[] Content(long size)
            {
                allowance.Take(size);
                var content = new byte[size];
                var written = 0;

                // A full or empty array has no room left, and the decoder goes on to the end only where it could write.
                Span<byte> spare = stackalloc byte[1];
                decoder.Reset();
                while (true)
                {
                    var isFull = written == content.Length;
                    var status = decoder.Decompress(rest.FirstSpan, isFull ? spare : content.AsSpan(written), out var used, out var wrote);
                    rest = rest.Slice(used);
                    if (status == OperationStatus.InvalidData || (isFull && wrote > 0) || (status != OperationStatus.Done && used + wrote == 0))
                    {
                        throw KanbanAsCodeReadException.NotUnderstood();
                    }

                    written += wrote;
                    if (status == OperationStatus.Done)
                    {
                        return written == content.Length ? content : throw KanbanAsCodeReadException.NotUnderstood();
                    }
                }
            }

            private ObjectId NextId()
            {
                Span<byte> id = stackalloc byte[format.IdLength];
                Next(id);
                return new ObjectId(id);
            }

            private byte NextByte()
            {
                Span<byte> next = stackalloc byte[1];
                Next(next);
                return next[0];
            }

            private void Next(Span<byte> bytes)
            {
                if (rest.Length < bytes.Length)
                {
                    throw KanbanAsCodeReadException.NotUnderstood();
                }

                rest.Slice(0, bytes.Length).CopyTo(bytes);
                rest = rest.Slice(bytes.Length);
            }

            private static string NameOf(Kind kind) => kind switch
            {
                Kind.Commit => "commit",
                Kind.Folder => "tree",
                Kind.File => "blob",
                _ => "tag",
            };
        }
    }
}
