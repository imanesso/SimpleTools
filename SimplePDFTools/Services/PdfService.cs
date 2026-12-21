using MigraDocCore.DocumentObjectModel.MigraDoc.DocumentObjectModel.Shapes;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;
using SimpleTools.Models;
using System.IO.Compression;

namespace SimpleTools.Services;

public interface IPdfService
{
    Task<byte[]> MergeAsync(IEnumerable<Stream> pdfStreams);

    /// <summary>Every page as its own PDF, in one ZIP.</summary>
    Task<byte[]> SplitToZipAsync(Stream pdfStream);

    /// <summary>One PDF per entry, each with the pages of its range, in one ZIP.</summary>
    Task<byte[]> SplitToZipAsync(Stream pdfStream, IReadOnlyList<(string FileName, PageRange Range)> files);

    Task<int> GetPageCountAsync(Stream pdfStream);

    /// <summary>A new PDF with the given pages (counted from 1), in the order given.</summary>
    Task<byte[]> KeepPagesAsync(Stream pdfStream, IEnumerable<int> pages);

    /// <summary>
    /// One page per image, in the order given. The JPEGs go in unchanged and are turned
    /// as their rotation tag says.
    /// </summary>
    Task<byte[]> ImagesToPdfAsync(IReadOnlyList<JpegImage> images, ImagesToPdfOptions options);
}

public class PdfService : IPdfService
{
    public Task<byte[]> MergeAsync(IEnumerable<Stream> pdfStreams)
    {
        var output = new PdfDocument();
        foreach (var stream in pdfStreams)
        {
            using var input = Open(stream);
            for (int i = 0; i < input.PageCount; i++)
            {
                output.AddPage(input.Pages[i]);
            }
        }
        return Task.FromResult(Save(output));
    }

    public Task<byte[]> SplitToZipAsync(Stream pdfStream)
    {
        using var input = Open(pdfStream);
        var files = Enumerable.Range(1, input.PageCount)
            .Select(page => ($"page-{page}.pdf", new PageRange(page, page)))
            .ToList();
        return ZipAsync(input, files);
    }

    public Task<byte[]> SplitToZipAsync(Stream pdfStream, IReadOnlyList<(string FileName, PageRange Range)> files)
    {
        using var input = Open(pdfStream);
        return ZipAsync(input, files);
    }

    public Task<int> GetPageCountAsync(Stream pdfStream)
    {
        using var input = Open(pdfStream);
        return Task.FromResult(input.PageCount);
    }

    public Task<byte[]> KeepPagesAsync(Stream pdfStream, IEnumerable<int> pages)
    {
        using var input = Open(pdfStream);
        return Task.FromResult(Save(Copy(input, pages)));
    }

    public Task<byte[]> ImagesToPdfAsync(IReadOnlyList<JpegImage> images, ImagesToPdfOptions options)
    {
        var output = new PdfDocument();
        foreach (var image in images)
        {
            AddImagePage(output, image, options);
        }
        return Task.FromResult(Save(output));
    }

    private static void AddImagePage(PdfDocument output, JpegImage image, ImagesToPdfOptions options)
    {
        var (pageWidth, pageHeight, x, y, width, height) = options.Layout(image.DisplayWidth, image.DisplayHeight);
        var page = output.AddPage();
        page.Width = pageWidth;
        page.Height = pageHeight;

        using var graphics = XGraphics.FromPdfPage(page);
        // Draw the stored image turned or mirrored as its rotation tag says, into the box (x, y, width, height).
        // Each matrix maps a point (u, v) of the stored image to (u*m11 + v*m21 + dx, u*m12 + v*m22 + dy).
        graphics.MultiplyTransform(image.Orientation switch
        {
            2 => new XMatrix(-1, 0, 0, 1, x + width, y),
            3 => new XMatrix(-1, 0, 0, -1, x + width, y + height),
            4 => new XMatrix(1, 0, 0, -1, x, y + height),
            5 => new XMatrix(0, 1, 1, 0, x, y),
            6 => new XMatrix(0, 1, -1, 0, x + width, y),
            7 => new XMatrix(0, -1, -1, 0, x + width, y + height),
            8 => new XMatrix(0, -1, 1, 0, x, y + height),
            _ => new XMatrix(1, 0, 0, 1, x, y),
        });
        var (drawWidth, drawHeight) = image.IsTurned ? (height, width) : (width, height);
        graphics.DrawImage(XImage.FromImageSource(new JpegSource(image)), 0, 0, drawWidth, drawHeight);
    }

    /// <summary>Hands the JPEG's bytes to the PDF unchanged.</summary>
    private sealed class JpegSource(JpegImage image) : ImageSource.IImageSource
    {
        public int Width => image.Width;
        public int Height => image.Height;
        public string Name => image.Name;
        public bool Transparent => false;
        public void SaveAsJpeg(MemoryStream ms) => ms.Write(image.Data);
        public void SaveAsPdfBitmap(MemoryStream ms) => throw new NotSupportedException("Only JPEG images are added as they are.");
    }

    private static async Task<byte[]> ZipAsync(PdfDocument input, IReadOnlyList<(string FileName, PageRange Range)> files)
    {
        using var zipStream = new MemoryStream();
        using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
        {
            foreach (var (fileName, range) in files)
            {
                var entry = archive.CreateEntry(fileName, CompressionLevel.Optimal);
                await using var entryStream = entry.Open();
                await entryStream.WriteAsync(Save(Copy(input, range.Pages)));
            }
        }
        return zipStream.ToArray();
    }

    private static PdfDocument Open(Stream stream)
    {
        stream.Position = 0;
        return PdfReader.Open(stream, PdfDocumentOpenMode.Import);
    }

    private static PdfDocument Copy(PdfDocument input, IEnumerable<int> pages)
    {
        var output = new PdfDocument();
        foreach (var page in pages)
        {
            output.AddPage(input.Pages[page - 1]);
        }
        return output;
    }

    private static byte[] Save(PdfDocument document)
    {
        using var ms = new MemoryStream();
        document.Save(ms);
        return ms.ToArray();
    }
}
