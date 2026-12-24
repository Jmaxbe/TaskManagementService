using System.IO.Compression;
using System.Security.Cryptography;
using Tasks.Api.Application.Abstractions;

namespace Tasks.Api.Infrastructure.Avatars;

/// <summary>
/// Deterministic GitLab-style identicon generator. Default identicons are not stored as files.
/// </summary>
public sealed class IdenticonGenerator : IIdenticonGenerator
{
    private const int GridSize = 5;
    private const int CellSize = 16;
    private const int ImageSize = GridSize * CellSize;

    /// <inheritdoc />
    public byte[] GeneratePng(Guid userId)
    {
        var hash = SHA256.HashData(userId.ToByteArray());
        var foreground = new Rgb(hash[0], hash[1], hash[2]);
        if (foreground.IsNearWhite())
        {
            foreground = new Rgb((byte)(hash[0] / 2), (byte)(hash[1] / 2), (byte)(hash[2] / 2));
        }

        var background = new Rgb(240, 240, 240);
        var pixels = new byte[ImageSize * ImageSize * 3];
        Fill(pixels, background);

        for (var row = 0; row < GridSize; row++)
        {
            for (var col = 0; col < (GridSize + 1) / 2; col++)
            {
                var bitIndex = (row * 3) + col;
                var filled = (hash[3 + (bitIndex / 8)] & (1 << (bitIndex % 8))) != 0;
                if (!filled)
                {
                    continue;
                }

                PaintCell(pixels, col, row, foreground);
                var mirror = GridSize - 1 - col;
                if (mirror != col)
                {
                    PaintCell(pixels, mirror, row, foreground);
                }
            }
        }

        return PngEncoder.EncodeRgb(new RgbImage(ImageSize, ImageSize, pixels));
    }

    private static void Fill(byte[] pixels, Rgb color)
    {
        for (var i = 0; i < pixels.Length; i += 3)
        {
            pixels[i] = color.R;
            pixels[i + 1] = color.G;
            pixels[i + 2] = color.B;
        }
    }

    private static void PaintCell(byte[] pixels, int col, int row, Rgb color)
    {
        var startX = col * CellSize;
        var startY = row * CellSize;
        for (var y = 0; y < CellSize; y++)
        {
            for (var x = 0; x < CellSize; x++)
            {
                var index = (((startY + y) * ImageSize) + (startX + x)) * 3;
                pixels[index] = color.R;
                pixels[index + 1] = color.G;
                pixels[index + 2] = color.B;
            }
        }
    }

    private readonly record struct Rgb(byte R, byte G, byte B)
    {
        public bool IsNearWhite() => R > 220 && G > 220 && B > 220;
    }

    private sealed record RgbImage(int Width, int Height, byte[] Pixels);

    private static class PngEncoder
    {
        public static byte[] EncodeRgb(RgbImage image)
        {
            ArgumentNullException.ThrowIfNull(image);
            using var output = new MemoryStream();
            output.Write([137, 80, 78, 71, 13, 10, 26, 10]);
            WriteChunk(output, "IHDR", CreateIhdr(image));
            WriteChunk(output, "IDAT", Compress(CreateScanlines(image)));
            WriteChunk(output, "IEND", []);
            return output.ToArray();
        }

        private static byte[] CreateIhdr(RgbImage image)
        {
            var data = new byte[13];
            WriteInt(data, 0, image.Width);
            WriteInt(data, 4, image.Height);
            data[8] = 8;
            data[9] = 2;
            return data;
        }

        private static byte[] CreateScanlines(RgbImage image)
        {
            var stride = image.Width * 3;
            var raw = new byte[image.Height * (stride + 1)];
            for (var y = 0; y < image.Height; y++)
            {
                var dest = y * (stride + 1);
                raw[dest] = 0;
                Buffer.BlockCopy(image.Pixels, y * stride, raw, dest + 1, stride);
            }

            return raw;
        }

        private static byte[] Compress(byte[] raw)
        {
            using var compressed = new MemoryStream();
            compressed.WriteByte(0x78);
            compressed.WriteByte(0x01);
            using (var deflate = new DeflateStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
            {
                deflate.Write(raw, 0, raw.Length);
            }

            var adler = Adler32(raw);
            compressed.WriteByte((byte)(adler >> 24));
            compressed.WriteByte((byte)(adler >> 16));
            compressed.WriteByte((byte)(adler >> 8));
            compressed.WriteByte((byte)adler);
            return compressed.ToArray();
        }

        private static void WriteChunk(Stream stream, string type, byte[] data)
        {
            Span<byte> length = stackalloc byte[4];
            WriteInt(length, data.Length);
            stream.Write(length);
            var typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
            stream.Write(typeBytes);
            stream.Write(data);
            var crc = Crc32(typeBytes, data);
            Span<byte> crcBytes = stackalloc byte[4];
            crcBytes[0] = (byte)(crc >> 24);
            crcBytes[1] = (byte)(crc >> 16);
            crcBytes[2] = (byte)(crc >> 8);
            crcBytes[3] = (byte)crc;
            stream.Write(crcBytes);
        }

        private static void WriteInt(byte[] buffer, int offset, int value)
        {
            buffer[offset] = (byte)(value >> 24);
            buffer[offset + 1] = (byte)(value >> 16);
            buffer[offset + 2] = (byte)(value >> 8);
            buffer[offset + 3] = (byte)value;
        }

        private static void WriteInt(Span<byte> buffer, int value)
        {
            buffer[0] = (byte)(value >> 24);
            buffer[1] = (byte)(value >> 16);
            buffer[2] = (byte)(value >> 8);
            buffer[3] = (byte)value;
        }

        private static uint Adler32(byte[] data)
        {
            uint a = 1;
            uint b = 0;
            foreach (var value in data)
            {
                a = (a + value) % 65521;
                b = (b + a) % 65521;
            }

            return (b << 16) | a;
        }

        private static uint Crc32(byte[] typeBytes, byte[] data)
        {
            var crc = 0xFFFFFFFF;
            crc = UpdateCrc(crc, typeBytes);
            crc = UpdateCrc(crc, data);
            return crc ^ 0xFFFFFFFF;
        }

        private static uint UpdateCrc(uint crc, byte[] data)
        {
            foreach (var value in data)
            {
                crc ^= value;
                for (var i = 0; i < 8; i++)
                {
                    var mask = (crc & 1) != 0 ? 0xEDB88320u : 0u;
                    crc = (crc >> 1) ^ mask;
                }
            }

            return crc;
        }
    }
}
