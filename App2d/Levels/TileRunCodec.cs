using App2d.Core.Tiles;
using App2d.Core.Validation;
using System.Buffers.Binary;

namespace App2d.Levels;

/// <summary>
/// Run-length encoding for packed tile cells as [cell:u16 little-endian][count:u8] runs.
/// </summary>
internal static class TileRunCodec
{
    private const int RunSize = 3;

    public static byte[] Encode(ReadOnlySpan<TileCell2D> tiles)
    {
        Ensure.Positive(tiles.Length);
        var encoded = new List<byte>(16 * RunSize);
        var index = 0;
        while (index < tiles.Length)
        {
            var tile = tiles[index];
            var count = 1;
            while (index + count < tiles.Length && tiles[index + count] == tile && count < byte.MaxValue)
            {
                count++;
            }

            encoded.Add((byte)tile.Packed);
            encoded.Add((byte)(tile.Packed >> 8));
            encoded.Add((byte)count);
            index += count;
        }
        return [.. encoded];
    }

    public static void Decode(ReadOnlySpan<byte> encoded, Span<TileCell2D> tiles)
    {
        if (encoded.Length % RunSize != 0)
        {
            Ensure.ThrowInvalid("Encoded tile runs must be whole [cell][count] runs.", nameof(encoded));
        }

        var written = 0;
        for (var run = 0; run < encoded.Length; run += RunSize)
        {
            var count = encoded[run + 2];
            if (count == 0)
            {
                Ensure.ThrowInvalid("Encoded tile runs must have a positive count.", nameof(encoded));
            }

            if (written + count > tiles.Length)
            {
                Ensure.ThrowOutOfRange(count, "Encoded tile runs overflow the destination.");
            }

            tiles.Slice(written, count).Fill(new TileCell2D(BinaryPrimitives.ReadUInt16LittleEndian(encoded[run..])));
            written += count;
        }

        if (written != tiles.Length)
        {
            Ensure.ThrowOutOfRange(written, "Encoded tile runs do not fill the destination.");
        }
    }
}
