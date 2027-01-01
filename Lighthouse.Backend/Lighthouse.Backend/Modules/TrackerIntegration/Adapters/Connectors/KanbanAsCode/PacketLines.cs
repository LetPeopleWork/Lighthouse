using System.Buffers;
using System.Text;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// The lines in which git asks and answers: four hexadecimal digits with the length of the line, themselves included, and
    /// then the content. The length 0 ends a part.
    /// </summary>
    internal sealed class PacketLines(Stream answer)
    {
        public const int LengthOfAnEnd = DigitsOfTheLength;

        private const int DigitsOfTheLength = 4;

        private const int LongestLine = 65_520;

        private const byte ChannelOfTheObjects = 1;

        private const byte ChannelOfTheProgress = 2;

        private readonly byte[] line = new byte[LongestLine];

        /// <summary>How many bytes a text takes as one line.</summary>
        public static int LengthOf(string text) => DigitsOfTheLength + text.Length + 1;

        public static void Write(Stream question, string text) => question.Write(Encoding.ASCII.GetBytes($"{LengthOf(text):x4}{text}\n"));

        public static void WriteEnd(Stream question) => question.Write("0000"u8);

        /// <summary>The next line of text, without its line end.</summary>
        public async Task<PacketLine> NextAsync(CancellationToken stop)
        {
            var next = await ReadAsync(stop);
            return next is PacketLine.Content { Bytes: var text } && text.Span.EndsWith("\n"u8) ? new PacketLine.Content(text[..^1]) : next;
        }

        /// <summary>The objects that are sent from here to the end of the part, or nothing when the server refuses instead.</summary>
        public async Task<ReadOnlySequence<byte>?> ObjectsAsync(CancellationToken stop)
        {
            var objects = new ReceivedBytes();
            while (true)
            {
                switch (await ReadAsync(stop))
                {
                    case PacketLine.End:
                        return objects.InOrder();
                    case PacketLine.Refusal:
                        return null;
                    case PacketLine.Content { Bytes: { IsEmpty: false } bytes } when bytes.Span[0] == ChannelOfTheObjects:
                        objects.Add(bytes.Span[1..]);
                        break;
                    case PacketLine.Content { Bytes: { IsEmpty: false } bytes } when bytes.Span[0] == ChannelOfTheProgress:
                        break;
                    default:
                        throw KanbanAsCodeReadException.NotUnderstood();
                }
            }
        }

        private async Task<PacketLine> ReadAsync(CancellationToken stop)
        {
            await FillAsync(line.AsMemory(0, DigitsOfTheLength), stop);
            var length = LengthIn(line.AsSpan(0, DigitsOfTheLength));
            if (length == 0)
            {
                return new PacketLine.End();
            }

            if (length is < DigitsOfTheLength or > LongestLine)
            {
                throw KanbanAsCodeReadException.NotUnderstood();
            }

            var content = line.AsMemory(0, length - DigitsOfTheLength);
            await FillAsync(content, stop);
            return content.Span.StartsWith("ERR "u8) ? new PacketLine.Refusal() : new PacketLine.Content(content);
        }

        private async Task FillAsync(Memory<byte> part, CancellationToken stop)
        {
            if (await answer.ReadAtLeastAsync(part, part.Length, throwOnEndOfStream: false, stop) < part.Length)
            {
                throw KanbanAsCodeReadException.NotUnderstood();
            }
        }

        private static int LengthIn(ReadOnlySpan<byte> digits)
        {
            Span<byte> length = stackalloc byte[DigitsOfTheLength / 2];
            return Convert.FromHexString(digits, length, out _, out _) == OperationStatus.Done
                ? (length[0] << 8) | length[1]
                : throw KanbanAsCodeReadException.NotUnderstood();
        }

        /// <summary>
        /// Packs what arrives into pieces of one size. A server may send one byte per line, and an array for each would take many
        /// times what was received.
        /// </summary>
        private sealed class ReceivedBytes
        {
            private const int PieceSize = 65_536;

            private readonly Piece first = new(0);

            private Piece last;

            public ReceivedBytes()
            {
                last = first;
            }

            public void Add(ReadOnlySpan<byte> more)
            {
                while (!more.IsEmpty)
                {
                    if (last.IsFull)
                    {
                        last = last.Followed();
                    }

                    more = more[last.Add(more)..];
                }
            }

            public ReadOnlySequence<byte> InOrder() => new(first, 0, last, last.Memory.Length);

            private sealed class Piece : ReadOnlySequenceSegment<byte>
            {
                private readonly byte[] bytes = new byte[PieceSize];

                public Piece(long startsAt)
                {
                    RunningIndex = startsAt;
                }

                public bool IsFull => Memory.Length == PieceSize;

                public Piece Followed()
                {
                    var next = new Piece(RunningIndex + PieceSize);
                    Next = next;
                    return next;
                }

                public int Add(ReadOnlySpan<byte> more)
                {
                    var fitting = more[..Math.Min(more.Length, PieceSize - Memory.Length)];
                    fitting.CopyTo(bytes.AsSpan(Memory.Length));
                    Memory = bytes.AsMemory(0, Memory.Length + fitting.Length);
                    return fitting.Length;
                }
            }
        }
    }
}
