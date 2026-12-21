namespace SimpleTools.Models;

/// <summary>
/// A JPEG that can go into a PDF exactly as it is: the PDF stores the file's bytes, so nothing
/// has to be decoded (which is very slow in the browser). Only the header is read here.
/// </summary>
/// <param name="Width">Stored width in pixels, before <paramref name="Orientation"/> is applied.</param>
/// <param name="Orientation">The EXIF rotation tag, 1 to 8; 1 = upright.</param>
public sealed record JpegImage(string Name, byte[] Data, int Width, int Height, int Orientation)
{
    /// <summary>Tags 5 to 8 turn the image by a quarter, so width and height swap.</summary>
    public bool IsTurned => Orientation >= 5;

    public int DisplayWidth => IsTurned ? Height : Width;
    public int DisplayHeight => IsTurned ? Width : Height;

    /// <summary>
    /// Reads a JPEG's size and rotation tag. Returns null if the file isn't a JPEG that a PDF
    /// can hold as it is (e.g. PNG, grayscale or CMYK JPEG): those are converted by the browser first.
    /// </summary>
    public static JpegImage? TryRead(string name, byte[] data)
    {
        if (data.Length < 4 || data[0] != 0xFF || data[1] != 0xD8) return null;

        var orientation = 1;
        var i = 2;
        while (i + 4 <= data.Length)
        {
            if (data[i] != 0xFF) return null;
            var marker = data[i + 1];
            if (marker == 0xFF) { i++; continue; } // padding
            if (marker is 0x01 or >= 0xD0 and <= 0xD8) { i += 2; continue; } // markers without a length

            var length = (data[i + 2] << 8) | data[i + 3];
            var start = i + 4;
            var end = i + 2 + length;
            if (length < 2 || end > data.Length) return null;

            if (marker == 0xE1) orientation = ReadOrientation(data, start, end) ?? orientation;

            // Frame header: baseline, extended or progressive. Other kinds are left to the browser.
            if (marker is 0xC0 or 0xC1 or 0xC2)
            {
                if (length < 8) return null;
                var height = (data[start + 1] << 8) | data[start + 2];
                var width = (data[start + 3] << 8) | data[start + 4];
                var components = data[start + 5];
                return width > 0 && height > 0 && components == 3
                    ? new JpegImage(name, data, width, height, orientation)
                    : null;
            }
            if (marker is >= 0xC3 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC || marker == 0xDA) return null;

            i = end;
        }
        return null;
    }

    /// <summary>The orientation tag from an APP1 "Exif" segment, or null.</summary>
    private static int? ReadOrientation(byte[] d, int start, int end)
    {
        var tiff = start + 6;
        if (end - start < 14 || d[start] != 'E' || d[start + 1] != 'x' || d[start + 2] != 'i' || d[start + 3] != 'f') return null;

        var little = d[tiff] == 'I' && d[tiff + 1] == 'I';
        if (!little && !(d[tiff] == 'M' && d[tiff + 1] == 'M')) return null;

        int U16(int at) => little ? d[at] | (d[at + 1] << 8) : (d[at] << 8) | d[at + 1];
        uint U32(int at) => little
            ? (uint)(d[at] | (d[at + 1] << 8) | (d[at + 2] << 16)) | ((uint)d[at + 3] << 24)
            : ((uint)d[at] << 24) | (uint)((d[at + 1] << 16) | (d[at + 2] << 8) | d[at + 3]);

        var ifd = tiff + (long)U32(tiff + 4);
        if (ifd + 2 > end) return null;
        var count = U16((int)ifd);
        for (var n = 0; n < count; n++)
        {
            var entry = (int)ifd + 2 + 12 * n;
            if (entry + 12 > end) return null;
            if (U16(entry) != 0x0112) continue;
            var value = U16(entry + 8);
            return value is >= 1 and <= 8 ? value : null;
        }
        return null;
    }
}
