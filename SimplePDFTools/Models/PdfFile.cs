namespace SimpleTools.Models;

/// <summary>A file the user picked (a PDF or an image), already read into memory.</summary>
public sealed record PdfFile(string Name, byte[] Data);
