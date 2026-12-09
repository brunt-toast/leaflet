using System.Buffers.Binary;

namespace LibClient.Extensions.System;

internal static class GuidExtensions
{
    public static DateTimeOffset ToDateTimeOffset(this Guid id)
    {
        Span<byte> b = stackalloc byte[16];

        if (!id.TryWriteBytes(b, true, out _)
            || (b[6] & 0b11110000) != 0b01110000
            || (b[8] & 0b11000000) != 0b10000000)
        {
            return default;
        }

        long raw = BinaryPrimitives.ReadInt64BigEndian(b);
        long ticks = 621355968000000000
                     + (raw >> 16) * 10_000
                     + (((raw & 0x0FFF) * 10_000) >> 12);

        if (ticks is < 0 or > 3155378975999999999)
        {
            return default;
        }

        return new DateTimeOffset(ticks, TimeSpan.Zero);
    }
}
