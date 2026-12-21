namespace SimpleTools.Models;

public enum ImagePageSize
{
    /// <summary>Each page has the proportions of its image; the long side is as long as A4's.</summary>
    FitImage,

    /// <summary>A4 pages; the image is fitted and centred with a small margin.</summary>
    A4,
}

public enum ImagePageOrientation { Automatic, Portrait, Landscape }

/// <param name="Orientation">Only used for A4 pages.</param>
/// <param name="Smaller">Scale large images down to <see cref="SmallerMaxPixels"/> on the long side.</param>
public sealed record ImagesToPdfOptions(ImagePageSize PageSize, ImagePageOrientation Orientation, bool Smaller)
{
    public const int SmallerMaxPixels = 2000;

    public static readonly string[] Extensions = [".jpg", ".jpeg", ".png"];

    // A4 in points (1/72 inch), and the margin around images on A4 pages (about 8.5 mm).
    public const double A4Short = 595.28;
    public const double A4Long = 841.89;
    public const double A4Margin = 24;

    /// <summary>
    /// Page size and where the image goes on it, for an image of the given size
    /// (in pixels, after rotation). All results are in points.
    /// </summary>
    public (double PageWidth, double PageHeight, double X, double Y, double Width, double Height) Layout(int imageWidth, int imageHeight)
    {
        var landscapeImage = imageWidth > imageHeight;
        if (PageSize == ImagePageSize.FitImage)
        {
            var scale = A4Long / Math.Max(imageWidth, imageHeight);
            double w = imageWidth * scale, h = imageHeight * scale;
            return (w, h, 0, 0, w, h);
        }

        var landscapePage = Orientation switch
        {
            ImagePageOrientation.Portrait => false,
            ImagePageOrientation.Landscape => true,
            _ => landscapeImage,
        };
        var (pageWidth, pageHeight) = landscapePage ? (A4Long, A4Short) : (A4Short, A4Long);
        var fit = Math.Min((pageWidth - 2 * A4Margin) / imageWidth, (pageHeight - 2 * A4Margin) / imageHeight);
        double width = imageWidth * fit, height = imageHeight * fit;
        return (pageWidth, pageHeight, (pageWidth - width) / 2, (pageHeight - height) / 2, width, height);
    }
}
