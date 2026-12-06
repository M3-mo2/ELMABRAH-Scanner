using System;
using System.Collections.Generic;
using System.Text;
using ImageMagick;

namespace Elmabrah.Core.Tests;

internal static class TestImages
{
    public const int Width = 128;
    public const int Height = 128;

    public static MagickImage Dark()
    {
        return Gray(Width, Height, (x, y) => (byte)(8 + (x * 30 / (Width - 1))));
    }

    public static MagickImage Washed()
    {
        return Gray(Width, Height, (x, y) => (byte)(100 + (x * 40 / (Width - 1))));
    }

    public static MagickImage Normal()
    {
        return Gray(Width, Height, (x, y) => (byte)(20 + (x * 200 / (Width - 1))));
    }

    public static MagickImage MidTone()
    {
        return Gray(Width, Height, (x, y) => (byte)(80 + (x * 96 / (Width - 1))));
    }

    public static MagickImage OnePixelBlack()
    {
        return new MagickImage(MagickColors.Black, 1, 1);
    }

    public static byte[] Png(MagickImage image)
    {
        return image.ToByteArray(MagickFormat.Png);
    }

    public static MagickImage SixteenBit()
    {
        return new MagickImage(SixteenBitPgm(), MagickFormat.Pgm);
    }

    public static byte[] SixteenBitPgm()
    {
        const int width = 64;
        const int height = 64;
        var header = Encoding.ASCII.GetBytes("P5\n" + width + " " + height + "\n65535\n");
        var bytes = new List<byte>(header.Length + width * height * 2);
        bytes.AddRange(header);

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var value = (ushort)(1000 + ((x * 50000L + y * 137L) % 55000L));
                bytes.Add((byte)(value >> 8));
                bytes.Add((byte)value);
            }
        }

        return bytes.ToArray();
    }

    private static MagickImage Gray(int width, int height, Func<int, int, byte> intensity)
    {
        var image = new MagickImage(MagickColors.Black, (uint)width, (uint)height);
        var pixels = image.GetPixels();
        var values = new ushort[width * height * 3];

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var value = (ushort)(intensity(x, y) * 257);
                var index = (y * width + x) * 3;
                values[index] = value;
                values[index + 1] = value;
                values[index + 2] = value;
            }
        }

        pixels.SetPixels(values);
        return image;
    }
}
