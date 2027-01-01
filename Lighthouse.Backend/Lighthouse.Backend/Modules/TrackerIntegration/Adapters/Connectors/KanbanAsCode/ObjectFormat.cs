using System.Buffers;
using System.Security.Cryptography;
using System.Text;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>One of the two formats git has for its IDs. An ID is a checksum of what it stands for, so nobody can change that unnoticed.</summary>
    internal sealed class ObjectFormat
    {
        public static readonly ObjectFormat Sha1 = new("sha1", HashAlgorithmName.SHA1, SHA1.HashSizeInBytes);

        public static readonly ObjectFormat Sha256 = new("sha256", HashAlgorithmName.SHA256, SHA256.HashSizeInBytes);

        private readonly HashAlgorithmName algorithm;

        private ObjectFormat(string name, HashAlgorithmName algorithm, int idLength)
        {
            this.algorithm = algorithm;
            Name = name;
            IdLength = idLength;
        }

        /// <summary>What git calls the format.</summary>
        public string Name { get; }

        /// <summary>The length of an ID in bytes. Written as text it is twice as long.</summary>
        public int IdLength { get; }

        public static ObjectFormat Named(string name)
            => Array.Find([Sha1, Sha256], format => format.Name == name) ?? throw KanbanAsCodeReadException.NotUnderstood();

        public ObjectId IdOf(string kind, ReadOnlySpan<byte> content)
        {
            using var hash = IncrementalHash.CreateHash(algorithm);
            hash.AppendData(Encoding.ASCII.GetBytes($"{kind} {content.Length}\0"));
            hash.AppendData(content);
            return ResultOf(hash);
        }

        public ObjectId ChecksumOf(ReadOnlySequence<byte> bytes)
        {
            using var hash = IncrementalHash.CreateHash(algorithm);
            foreach (var piece in bytes)
            {
                hash.AppendData(piece.Span);
            }

            return ResultOf(hash);
        }

        /// <summary>The ID a text stands for.</summary>
        public ObjectId IdIn(ReadOnlySpan<byte> text)
        {
            Span<byte> id = stackalloc byte[IdLength];
            return text.Length == IdLength * 2 && Convert.FromHexString(text, id, out _, out _) == OperationStatus.Done
                ? new ObjectId(id)
                : throw KanbanAsCodeReadException.NotUnderstood();
        }

        public string TextOf(ObjectId id) => Convert.ToHexStringLower(id.ToArray().AsSpan(0, IdLength));

        private ObjectId ResultOf(IncrementalHash hash)
        {
            Span<byte> result = stackalloc byte[IdLength];
            hash.GetHashAndReset(result);
            return new ObjectId(result);
        }
    }
}
