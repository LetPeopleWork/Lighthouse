using System.Buffers.Binary;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// The ID of a commit, a folder or a file in git, in either format. It holds its bytes itself, because one read can know a
    /// million of them. How many of the bytes count is known to the <see cref="ObjectFormat"/>.
    /// </summary>
    internal readonly record struct ObjectId
    {
        public const int LongestInBytes = 32;

        private readonly UInt128 front;

        private readonly UInt128 back;

        public ObjectId(ReadOnlySpan<byte> bytes)
        {
            Span<byte> all = stackalloc byte[LongestInBytes];
            all.Clear();
            bytes.CopyTo(all);
            front = BinaryPrimitives.ReadUInt128BigEndian(all);
            back = BinaryPrimitives.ReadUInt128BigEndian(all[(LongestInBytes / 2)..]);
        }

        public byte[] ToArray()
        {
            var all = new byte[LongestInBytes];
            BinaryPrimitives.WriteUInt128BigEndian(all, front);
            BinaryPrimitives.WriteUInt128BigEndian(all.AsSpan(LongestInBytes / 2), back);
            return all;
        }
    }
}
