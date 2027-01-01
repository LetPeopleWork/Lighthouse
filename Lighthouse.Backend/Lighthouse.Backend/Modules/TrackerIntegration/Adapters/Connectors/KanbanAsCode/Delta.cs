namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// Git often sends an object as a list of changes to another one: the sizes of both, and then parts to copy from the other
    /// one or to insert. The server wrote every number in it, so each is checked before it is used.
    /// </summary>
    internal static class Delta
    {
        private const int Copies = 0x80;

        private const int SizeOfACopyWithoutOne = 0x10000;

        public static byte[] Apply(ReadOnlySpan<byte> from, ReadOnlySpan<byte> changes, ReadAllowance allowance)
        {
            if (NumberIn(ref changes) != from.Length)
            {
                throw KanbanAsCodeReadException.NotUnderstood();
            }

            var size = NumberIn(ref changes);
            allowance.Take(size);
            var content = new byte[size];
            var open = content.AsSpan();
            while (!changes.IsEmpty)
            {
                var part = NextPart(from, ref changes);
                if (!part.TryCopyTo(open))
                {
                    throw KanbanAsCodeReadException.NotUnderstood();
                }

                open = open[part.Length..];
            }

            return open.IsEmpty ? content : throw KanbanAsCodeReadException.NotUnderstood();
        }

        private static ReadOnlySpan<byte> NextPart(ReadOnlySpan<byte> from, ref ReadOnlySpan<byte> changes)
        {
            int step = NextByte(ref changes);
            if (step == 0)
            {
                throw KanbanAsCodeReadException.NotUnderstood();
            }

            if ((step & Copies) != 0)
            {
                var start = BytesNamedBy(step & 0x0f, ref changes);
                var size = BytesNamedBy((step >> 4) & 0x07, ref changes);
                return PartOf(from, start, size == 0 ? SizeOfACopyWithoutOne : size);
            }

            var inserted = PartOf(changes, 0, step);
            changes = changes[step..];
            return inserted;
        }

        private static ReadOnlySpan<byte> PartOf(ReadOnlySpan<byte> bytes, long start, long size)
            => start <= bytes.Length - size ? bytes.Slice((int)start, (int)size) : throw KanbanAsCodeReadException.NotUnderstood();

        // Each bit says whether the next byte of the number is written out. The others are zero.
        private static long BytesNamedBy(int bits, ref ReadOnlySpan<byte> changes)
        {
            long number = 0;
            for (var shift = 0; bits != 0; bits >>= 1, shift += 8)
            {
                if ((bits & 1) != 0)
                {
                    number |= (long)NextByte(ref changes) << shift;
                }
            }

            return number;
        }

        private static long NumberIn(ref ReadOnlySpan<byte> changes)
        {
            const int LastShiftThatFits = 56;
            long number = 0;
            for (var shift = 0; shift <= LastShiftThatFits; shift += 7)
            {
                var next = NextByte(ref changes);
                number |= (long)(next & 0x7f) << shift;
                if (next < 0x80)
                {
                    return number;
                }
            }

            throw KanbanAsCodeReadException.NotUnderstood();
        }

        private static byte NextByte(ref ReadOnlySpan<byte> changes)
        {
            if (changes.IsEmpty)
            {
                throw KanbanAsCodeReadException.NotUnderstood();
            }

            var next = changes[0];
            changes = changes[1..];
            return next;
        }
    }
}
