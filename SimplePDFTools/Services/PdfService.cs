using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;
using System.IO.Compression;

namespace SimpleTools.Services;

public interface IPdfService
{
    Task<byte[]> MergeAsync(IEnumerable<Stream> pdfStreams);
    Task<byte[]> SplitToZipAsync(Stream pdfStream);
}

public class PdfService : IPdfService
{
    public Task<byte[]> MergeAsync(IEnumerable<Stream> pdfStreams)
    {
        var output = new PdfDocument();
        foreach (var stream in pdfStreams)
        {
            stream.Position = 0;
            using var input = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
            for (int i = 0; i < input.PageCount; i++)
            {
                output.AddPage(input.Pages[i]);
            }
        }

        using var ms = new MemoryStream();
        output.Save(ms);
        return Task.FromResult(ms.ToArray());
    }

    public async Task<byte[]> SplitToZipAsync(Stream pdfStream)
    {
        pdfStream.Position = 0;
        using var input = PdfReader.Open(pdfStream, PdfDocumentOpenMode.Import);

        using var zipStream = new MemoryStream();
        using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
        {
            for (int i = 0; i < input.PageCount; i++)
            {
                var single = new PdfDocument();
                single.AddPage(input.Pages[i]);

                using var pdfMs = new MemoryStream();
                single.Save(pdfMs);
                pdfMs.Position = 0;

                var entry = archive.CreateEntry($"page-{i + 1}.pdf", CompressionLevel.Optimal);
                using var entryStream = entry.Open();
                await pdfMs.CopyToAsync(entryStream);
            }
        }

        zipStream.Position = 0;
        return zipStream.ToArray();
    }
}