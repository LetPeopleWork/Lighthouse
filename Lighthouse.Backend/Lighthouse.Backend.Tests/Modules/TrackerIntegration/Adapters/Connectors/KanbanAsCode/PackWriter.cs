using System.Buffers;
using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// Packs made-up objects the way a git server does, and works out their IDs by itself. It also packs what no git server
    /// would send.
    /// </summary>
    internal sealed class PackWriter(ObjectFormat format)
    {
        public const int Commit = 1;

        public const int Folder = 2;

        public const int File = 3;

        private const int BuildsOnAPosition = 6;

        private const int BuildsOnAnId = 7;

        private const int LongestCopy = 65_536;

        private const int LongestInsert = 127;

        private static readonly byte[] PackOfVersion2 = [.. "PACK"u8, 0, 0, 0, 2];

        private readonly MemoryStream entries = new();

        private uint count;

        public static byte[] IdOf(ObjectFormat format, int kind, byte[] content)
        {
            var name = kind switch { Commit => "commit", Folder => "tree", _ => "blob" };
            return Checksum(format, [.. Encoding.ASCII.GetBytes($"{name} {content.Length}\0"), .. content]);
        }

        /// <summary>Puts the checksum at the end, as the last step of a pack.</summary>
        public static byte[] Sealed(ObjectFormat format, byte[] pack) => [.. pack, .. Checksum(format, pack)];

        public static ReadOnlySequence<byte> InPieces(byte[] answer, int pieceSize)
        {
            var first = new Piece(answer.AsMemory(0, Math.Min(pieceSize, answer.Length)), 0);
            var last = first;
            for (var at = pieceSize; at < answer.Length; at += pieceSize)
            {
                last = last.FollowedBy(answer.AsMemory(at, Math.Min(pieceSize, answer.Length - at)));
            }

            return new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length);
        }

        /// <summary>The changes that make one content out of another: what both begin and end with is copied.</summary>
        public static byte[] Changes(byte[] from, byte[] to)
        {
            var same = from.AsSpan().CommonPrefixLength(to);
            var end = 0;
            while (end < Math.Min(from.Length, to.Length) - same && from[^(end + 1)] == to[^(end + 1)])
            {
                end++;
            }

            List<byte> changes = [.. Number(from.Length), .. Number(to.Length)];
            Copy(changes, 0, same);
            foreach (var insert in to[same..^end].Chunk(LongestInsert))
            {
                changes.AddRange([(byte)insert.Length, .. insert]);
            }

            Copy(changes, from.Length - end, end);
            return [.. changes];
        }

        /// <summary>Where the first object begins: behind the number of the objects.</summary>
        public static long FirstPosition => PackOfVersion2.Length + sizeof(uint);

        /// <summary>Where the next object begins.</summary>
        public long Position => FirstPosition + entries.Length;

        public PackWriter Add(int kind, byte[] content, long? announced = null) => Write(kind, announced ?? content.Length, [], content);

        public PackWriter AddChangesAt(Int128 distance, byte[] changes) => Write(BuildsOnAPosition, changes.Length, Distance(distance), changes);

        public PackWriter AddChangesTo(byte[] id, byte[] changes) => Write(BuildsOnAnId, changes.Length, id, changes);

        public byte[] Pack(uint? announced = null)
        {
            var number = new byte[sizeof(uint)];
            BinaryPrimitives.WriteUInt32BigEndian(number, announced ?? count);
            return Sealed(format, [.. PackOfVersion2, .. number, .. entries.ToArray()]);
        }

        private PackWriter Write(int kind, long size, byte[] before, byte[] content)
        {
            count++;
            var first = (byte)((kind << 4) | (int)(size & 15));
            entries.Write(size > 15 ? [(byte)(first | 0x80), .. Number(size >> 4)] : [first]);
            entries.Write(before);
            using var packed = new ZLibStream(entries, CompressionLevel.Fastest, leaveOpen: true);
            packed.Write(content);
            return this;
        }

        private static void Copy(List<byte> changes, int offset, int length)
        {
            for (; length > 0; offset += LongestCopy, length -= LongestCopy)
            {
                var size = Math.Min(length, LongestCopy);
                changes.AddRange([0xbf, (byte)offset, (byte)(offset >> 8), (byte)(offset >> 16), (byte)(offset >> 24), (byte)size, (byte)(size >> 8)]);
            }
        }

        private static byte[] Number(long value)
        {
            List<byte> bytes = [];
            for (; value > 127; value >>= 7)
            {
                bytes.Add((byte)(value | 0x80));
            }

            return [.. bytes, (byte)value];
        }

        // Git counts a distance so that no number can be written in two ways.
        private static byte[] Distance(Int128 value)
        {
            List<byte> bytes = [(byte)(int)(value & 127)];
            while ((value >>= 7) > 0)
            {
                value--;
                bytes.Insert(0, (byte)(int)((value & 127) | 0x80));
            }

            return [.. bytes];
        }

        private static byte[] Checksum(ObjectFormat format, byte[] bytes) => format == ObjectFormat.Sha1 ? SHA1.HashData(bytes) : SHA256.HashData(bytes);

        private sealed class Piece : ReadOnlySequenceSegment<byte>
        {
            public Piece(ReadOnlyMemory<byte> bytes, long startsAt)
            {
                Memory = bytes;
                RunningIndex = startsAt;
            }

            public Piece FollowedBy(ReadOnlyMemory<byte> bytes)
            {
                var next = new Piece(bytes, RunningIndex + Memory.Length);
                Next = next;
                return next;
            }
        }
    }
}
