using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// A second, independent writer and reader of backup file format version 1, built from the published table of the
    /// format and calling no product code. If the product disagrees with the table in one offset, byte order, label or
    /// nonce, the two cannot read each other's files. It also writes files the product never makes. Key derivations are
    /// remembered, and all files it writes for one password share a salt, so a test class pays for a password once.
    /// </summary>
    public static class ReferenceBackupFile
    {
        public const int FormatVersionAt = 16;

        public const int KeyDerivationAt = 17;

        public const int IterationsAt = 18;

        public const int SaltAt = 22;

        public const int SaltLength = 32;

        public const int HeaderTagAt = 54;

        public const int ChecksumAt = 86;

        public const int HeaderLength = 118;

        public const int SegmentLength = 65536;

        public const int TagLength = 16;

        public const int SealedSegmentLength = SegmentLength + TagLength;

        public const uint IterationsOfNewBackups = 600_000;

        private const int NonceLength = 12;

        private const int KeyLength = 32;

        private static readonly byte[] Marker = Encoding.ASCII.GetBytes("LighthouseBackup");

        private static readonly byte[] HeaderKeyLabel = Encoding.ASCII.GetBytes("Lighthouse backup v1 header");

        private static readonly byte[] ContentKeyLabel = Encoding.ASCII.GetBytes("Lighthouse backup v1 content");

        private static readonly ConcurrentDictionary<string, byte[]> SaltPerPassword = new();

        private static readonly ConcurrentDictionary<(string Password, string Salt, uint Iterations), byte[]> PasswordKeys = new();

        public static byte[] Write(byte[] content, string password)
        {
            var (header, contentKey) = HeaderAndContentKey(password);

            return [.. header, .. SealSegments(content, contentKey)];
        }

        /// <summary>Correctly encrypted, but with an empty last segment after a full one, which no writer may produce.</summary>
        public static byte[] WriteWithAnEmptyLastSegment(byte[] content, string password)
        {
            var (header, contentKey) = HeaderAndContentKey(password);

            return [.. header, .. SealSegmentsWithAnEmptyLastOne(content, contentKey)];
        }

        /// <summary>The content of the file, or an <see cref="InvalidDataException"/> naming where it leaves the format.</summary>
        public static byte[] Read(byte[] file, string password)
        {
            Require(file.AsSpan().StartsWith(Marker), "it does not start with the text LighthouseBackup");
            Require(file.Length >= HeaderLength, $"it is shorter than the header of {HeaderLength} bytes");
            Require(file[FormatVersionAt] == 1, $"byte {FormatVersionAt}, the format version, is not 1");
            Require(file[KeyDerivationAt] == 1, $"byte {KeyDerivationAt}, the key derivation, is not 1");
            Require(file.AsSpan(ChecksumAt, HeaderLength - ChecksumAt).SequenceEqual(SHA256.HashData(file.AsSpan(0, ChecksumAt))),
                "the header checksum is not the SHA-256 of the bytes before it");

            var passwordKey = PasswordKey(password, file.AsSpan(SaltAt, SaltLength).ToArray(), IterationsOf(file));
            Require(file.AsSpan(HeaderTagAt, ChecksumAt - HeaderTagAt).SequenceEqual(HeaderTag(file.AsSpan(0, HeaderTagAt), passwordKey)),
                "the header tag does not fit the password");

            return OpenSegments(file[HeaderLength..], ContentKey(passwordKey));
        }

        public static uint IterationsOf(byte[] file) => BinaryPrimitives.ReadUInt32BigEndian(file.AsSpan(IterationsAt));

        /// <summary>The same file with its checksum computed again, as somebody who edits the header on purpose would do.</summary>
        public static byte[] WithAFittingChecksum(byte[] file)
        {
            var result = file.ToArray();
            SHA256.HashData(result.AsSpan(0, ChecksumAt), result.AsSpan(ChecksumAt));
            return result;
        }

        public static byte[] SealSegments(byte[] content, byte[] contentKey)
        {
            var segments = content.Length == 0 ? [[]] : content.Chunk(SegmentLength).ToArray();

            return Seal(segments, contentKey);
        }

        public static byte[] SealSegmentsWithAnEmptyLastOne(byte[] content, byte[] contentKey)
        {
            if (content.Length == 0 || content.Length % SegmentLength != 0)
            {
                throw new ArgumentException("Only content that fills its segments exactly can be followed by an empty one.", nameof(content));
            }

            return Seal([.. content.Chunk(SegmentLength), []], contentKey);
        }

        public static byte[] OpenSegments(byte[] sealedContent, byte[] contentKey)
        {
            var segments = sealedContent.Chunk(SealedSegmentLength).ToArray();
            Require(segments.Length > 0, "it holds no segment");

            using var cipher = new AesGcm(contentKey, TagLength);
            using var content = new MemoryStream();

            for (var index = 0; index < segments.Length; index++)
            {
                var segment = segments[index];
                var isLast = index == segments.Length - 1;
                Require(segment.Length >= TagLength, $"segment {index} is shorter than its tag");
                Require(segment.Length > TagLength || index == 0, "its last segment is empty although another came before it");

                var plain = new byte[segment.Length - TagLength];
                try
                {
                    cipher.Decrypt(Nonce(index, isLast), segment.AsSpan(0, plain.Length), segment.AsSpan(plain.Length), plain);
                }
                catch (AuthenticationTagMismatchException exception)
                {
                    throw new InvalidDataException($"Not a backup file of format version 1: the tag of segment {index} does not match.", exception);
                }

                content.Write(plain);
            }

            return content.ToArray();
        }

        private static (byte[] Header, byte[] ContentKey) HeaderAndContentKey(string password)
        {
            var salt = SaltPerPassword.GetOrAdd(password, _ => RandomNumberGenerator.GetBytes(SaltLength));
            var passwordKey = PasswordKey(password, salt, IterationsOfNewBackups);

            var header = new byte[HeaderLength];
            Marker.CopyTo(header, 0);
            header[FormatVersionAt] = 1;
            header[KeyDerivationAt] = 1;
            BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(IterationsAt), IterationsOfNewBackups);
            salt.CopyTo(header, SaltAt);
            HeaderTag(header.AsSpan(0, HeaderTagAt), passwordKey).CopyTo(header, HeaderTagAt);

            return (WithAFittingChecksum(header), ContentKey(passwordKey));
        }

        private static byte[] Seal(byte[][] segments, byte[] contentKey)
        {
            using var cipher = new AesGcm(contentKey, TagLength);
            using var sealedContent = new MemoryStream();

            for (var index = 0; index < segments.Length; index++)
            {
                var encrypted = new byte[segments[index].Length];
                var tag = new byte[TagLength];
                cipher.Encrypt(Nonce(index, index == segments.Length - 1), segments[index], encrypted, tag);
                sealedContent.Write(encrypted);
                sealedContent.Write(tag);
            }

            return sealedContent.ToArray();
        }

        // Eleven bytes of counter, then one byte that is 1 for the last segment only. The counter's upper bytes stay 0 here.
        private static byte[] Nonce(int index, bool isLast)
        {
            var nonce = new byte[NonceLength];
            BinaryPrimitives.WriteInt32BigEndian(nonce.AsSpan(NonceLength - 1 - sizeof(int)), index);
            nonce[^1] = isLast ? (byte)1 : (byte)0;
            return nonce;
        }

        private static byte[] PasswordKey(string password, byte[] salt, uint iterations)
            => PasswordKeys.GetOrAdd((password, Convert.ToHexString(salt), iterations), _ =>
                Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, checked((int)iterations), HashAlgorithmName.SHA256, KeyLength));

        private static byte[] HeaderTag(ReadOnlySpan<byte> taggedBytes, byte[] passwordKey)
            => HMACSHA256.HashData(HKDF.Expand(HashAlgorithmName.SHA256, passwordKey, KeyLength, HeaderKeyLabel), taggedBytes);

        private static byte[] ContentKey(byte[] passwordKey)
            => HKDF.Expand(HashAlgorithmName.SHA256, passwordKey, KeyLength, ContentKeyLabel);

        private static void Require(bool holds, string otherwise)
        {
            if (!holds)
            {
                throw new InvalidDataException($"Not a backup file of format version 1: {otherwise}.");
            }
        }
    }
}
