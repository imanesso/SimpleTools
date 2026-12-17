namespace SimpleTools.Models;

/// <summary>A PDF the user picked, already read into memory.</summary>
public sealed record PdfFile(string Name, byte[] Data);
