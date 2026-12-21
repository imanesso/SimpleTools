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
