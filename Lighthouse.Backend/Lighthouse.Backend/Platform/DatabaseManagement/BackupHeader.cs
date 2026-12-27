using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

namespace Lighthouse.Backend.Platform.DatabaseManagement
{
    /// <summary>
    /// The first 118 bytes of a backup: marker, format version, key derivation, iterations, salt, a tag that depends on the
    /// password, and a checksum that does not. Reading a header takes no password, so a refused one never costs a key derivation.
    /// </summary>
    internal sealed class BackupHeader
    {
        public const int Length = ChecksumAt + SHA256.HashSizeInBytes;

        private const int FormatVersionAt = 16;

        private const int KeyDerivationAt = 17;

        private const int IterationsAt = 18;

        private const int SaltAt = 22;

        private const int TagAt = 54;

        private const int ChecksumAt = 86;

        private const byte FormatVersion = 1;

        private const byte Pbkdf2WithSha256 = 1;

        private const uint IterationsOfNewBackups = 600_000;

        // Fewer would let a prepared file make guessing cheap, more would let it keep the server busy.
        private const uint FewestIterationsAccepted = 600_000;

        private const uint MostIterationsAccepted = 10_000_000;

        private readonly byte[] taggedBytes;

        private readonly byte[] tag;

        private BackupHeader(ReadOnlySpan<byte> taggedBytes, ReadOnlySpan<byte> tag)
        {
            this.taggedBytes = taggedBytes.ToArray();
            this.tag = tag.ToArray();
        }

        public ReadOnlySpan<byte> TaggedBytes => taggedBytes;

        public ReadOnlySpan<byte> Tag => tag;

        public ReadOnlySpan<byte> Salt => taggedBytes.AsSpan(SaltAt, TagAt - SaltAt);

        public int Iterations => (int)IterationsIn(taggedBytes);

        private static ReadOnlySpan<byte> Marker => "LighthouseBackup"u8;

        public static bool StartsWithTheMarker(ReadOnlySpan<byte> file) => file.StartsWith(Marker);

        public static BackupHeader WithANewSalt()
        {
            Span<byte> bytes = stackalloc byte[TagAt];
            Marker.CopyTo(bytes);
            bytes[FormatVersionAt] = FormatVersion;
            bytes[KeyDerivationAt] = Pbkdf2WithSha256;
            BinaryPrimitives.WriteUInt32BigEndian(bytes[IterationsAt..], IterationsOfNewBackups);
            RandomNumberGenerator.Fill(bytes[SaltAt..]);

            return new BackupHeader(bytes, []);
        }

        public static bool TryRead(
            ReadOnlySpan<byte> startOfTheFile,
            [NotNullWhen(true)] out BackupHeader? header,
            [NotNullWhen(false)] out BackupOpening? refusal)
        {
            refusal = RefusalOf(startOfTheFile);
            header = refusal is null ? new BackupHeader(startOfTheFile[..TagAt], startOfTheFile[TagAt..ChecksumAt]) : null;

            return header is not null;
        }

        public byte[] ClosedWith(ReadOnlySpan<byte> headerTag)
        {
            byte[] bytes = [.. taggedBytes, .. headerTag];

            return [.. bytes, .. SHA256.HashData(bytes)];
        }

        // The version comes first, because another version may lay out everything after it differently. The checksum comes
        // before the accepted values, so that damage to them reads as damage.
        private static BackupOpening? RefusalOf(ReadOnlySpan<byte> file)
        {
            if (file.Length > FormatVersionAt && file[FormatVersionAt] != FormatVersion)
            {
                return BackupOpening.UnknownFormat;
            }

            if (file.Length < Length || !SHA256.HashData(file[..ChecksumAt]).AsSpan().SequenceEqual(file[ChecksumAt..Length]))
            {
                return BackupOpening.Changed;
            }

            return file[KeyDerivationAt] == Pbkdf2WithSha256 && IterationsIn(file) is >= FewestIterationsAccepted and <= MostIterationsAccepted
                ? null
                : BackupOpening.UnknownFormat;
        }

        private static uint IterationsIn(ReadOnlySpan<byte> file) => BinaryPrimitives.ReadUInt32BigEndian(file[IterationsAt..]);
    }
}
