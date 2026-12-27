using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Lighthouse.Backend.Platform.DatabaseManagement
{
    /// <summary>
    /// Content of any length, encrypted in segments of 64 KB so that memory stays the same whatever the size. Every segment is
    /// checked on its own. Its nonce holds its position and whether it is the last one, so a segment that was moved, repeated
    /// or removed no longer fits.
    /// </summary>
    internal sealed class SealedSegments(ReadOnlySpan<byte> contentKey) : IDisposable
    {
        private const int SegmentLength = 65536;

        private const int TagLength = 16;

        private const int NonceLength = 12;

        private const int LastSegmentMarkAt = NonceLength - 1;

        private readonly AesGcm cipher = new(contentKey, TagLength);

        public void Seal(Stream content, Stream sealedContent)
        {
            var sealedSegment = new byte[SegmentLength + TagLength];

            foreach (var (segment, position, isLast) in PiecesOf(content, SegmentLength))
            {
                var encrypted = sealedSegment.AsSpan(0, segment.Length);
                var tag = sealedSegment.AsSpan(segment.Length, TagLength);

                cipher.Encrypt(Nonce(position, isLast), segment.Span, encrypted, tag);
                sealedContent.Write(sealedSegment, 0, segment.Length + TagLength);
            }
        }

        /// <summary>What was written to <paramref name="content"/> may be used only if the answer is Opened.</summary>
        public BackupOpening Open(Stream sealedContent, Stream content)
        {
            var segment = new byte[SegmentLength];

            foreach (var (sealedSegment, position, isLast) in PiecesOf(sealedContent, SegmentLength + TagLength))
            {
                var length = sealedSegment.Length - TagLength;
                var isEmptyAfterAnother = length == 0 && position > 0;

                if (length < 0 || isEmptyAfterAnother || !Fits(sealedSegment.Span, Nonce(position, isLast), segment.AsSpan(0, length)))
                {
                    return BackupOpening.Changed;
                }

                content.Write(segment, 0, length);
            }

            return BackupOpening.Opened;
        }

        public void Dispose() => cipher.Dispose();

        private bool Fits(ReadOnlySpan<byte> sealedSegment, byte[] nonce, Span<byte> segment)
        {
            try
            {
                cipher.Decrypt(nonce, sealedSegment[..^TagLength], sealedSegment[^TagLength..], segment);
                return true;
            }

            // .NET reports a segment that was changed only by throwing this one type. Nothing wider may be caught here.
            catch (AuthenticationTagMismatchException)
            {
                return false;
            }
        }

        // Only the end of the stream shows which piece is the last one, so one byte more is read and carried over.
        private static IEnumerable<(ReadOnlyMemory<byte> Piece, long Position, bool IsLast)> PiecesOf(Stream stream, int pieceLength)
        {
            var buffer = new byte[pieceLength + 1];
            var carriedOver = 0;
            var position = 0L;
            var isLast = false;

            while (!isLast)
            {
                var filled = carriedOver + stream.ReadAtLeast(buffer.AsSpan(carriedOver), buffer.Length - carriedOver, throwOnEndOfStream: false);
                isLast = filled <= pieceLength;

                yield return (buffer.AsMemory(0, Math.Min(filled, pieceLength)), position, isLast);

                buffer[0] = buffer[pieceLength];
                carriedOver = 1;
                position++;
            }
        }

        private static byte[] Nonce(long position, bool isLast)
        {
            var nonce = new byte[NonceLength];
            BinaryPrimitives.WriteInt64BigEndian(nonce.AsSpan(LastSegmentMarkAt - sizeof(long)), position);
            nonce[LastSegmentMarkAt] = isLast ? (byte)1 : (byte)0;
            return nonce;
        }
    }
}
