using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Google_Like_Blazor.Utils;

namespace Google_Like_Blazor.Test;

public class WordTextExtractorTest
{
    private static byte[] BuildDocx(params string[] paragraphs)
    {
        using var ms = new MemoryStream();
        // Open XML SDK 3.x: strongly-typed factory + WordprocessingDocumentType enum (renamed from 2.x DocumentType)
        using (var doc = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document))
        {
            var part = doc.AddMainDocumentPart();
            part.Document = new Document(new Body(
                paragraphs.Select(p => new Paragraph(new Run(new Text(p)))).ToArray()));
        }
        return ms.ToArray();
    }

    [Fact]
    public void Docx_ExtractsParagraphText()
    {
        var bytes = BuildDocx("le renard brun rapide saute.", "Le chien paresseux dort.");

        var pages = WordTextExtractor.TryExtractPages(bytes,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document");

        Assert.NotNull(pages);
        var text = string.Join("\n", pages!);
        Assert.Contains("renard brun rapide", text);
        Assert.Contains("chien paresseux", text);
    }

    [Fact]
    public void Docx_ResultIsSinglePage_ForThePageBasedSearchPipeline()
    {
        var bytes = BuildDocx("alpha.", "beta.", "gamma.");
        var pages = WordTextExtractor.TryExtractPages(bytes, "application/msword");
        Assert.NotNull(pages);
        Assert.Single(pages!);
    }

    [Fact]
    public void GarbageWithWordContentType_ReturnsNull_NotThrows()
    {
        var bytes = Encoding.UTF8.GetBytes("this is not really a word file at all");
        Assert.Null(WordTextExtractor.TryExtractPages(bytes, "application/msword"));
    }

    [Fact]
    public void CorruptOleDoc_ReturnsNull()
    {
        // OLE magic bytes but truncated payload -> NPOI throws internally -> null
        var bytes = new byte[64];
        bytes[0] = 0xD0; bytes[1] = 0xCF; bytes[2] = 0x11; bytes[3] = 0xE0;
        Assert.Null(WordTextExtractor.TryExtractPages(bytes, "application/msword"));
    }

    [Fact]
    public void PdfPayload_IsIgnoredByWordExtractor()
    {
        var bytes = Encoding.UTF8.GetBytes("%PDF-1.7 fake pdf content here");
        Assert.Null(WordTextExtractor.TryExtractPages(bytes, "application/pdf"));
    }

    [Fact]
    public void EmptyContent_ReturnsNull()
        => Assert.Null(WordTextExtractor.TryExtractPages(Array.Empty<byte>(), "application/msword"));

    [Fact]
    public void RealWorldDocx_SampleFile_ExtractsParagraphsAndTableText()
    {
        // sample.docx was produced by python-docx (real Word-compatible OOXML),
        // exercising headings, paragraphs and a table end-to-end.
        var path = Path.Combine(AppContext.BaseDirectory, "Samples", "sample.docx");
        Assert.True(File.Exists(path), "sample.docx missing from output — check CopyToOutputDirectory");

        var pages = WordTextExtractor.TryExtractPages(File.ReadAllBytes(path),
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document");

        Assert.NotNull(pages);
        var text = string.Join("\n", pages!);
        Assert.Contains("renard brun rapide", text);
        Assert.Contains("tennis", text);
        Assert.Contains("wimbledon 2026", text);   // table cell text included
    }

    [Theory]
    [InlineData("application/msword", true)]
    [InlineData("application/vnd.ms-word", true)]
    [InlineData("application/vnd.openxmlformats-officedocument.wordprocessingml.document", true)]
    [InlineData("application/pdf", false)]
    [InlineData(null, false)]
    [InlineData("", false)]
    public void IsWordContentType_Matrix(string? type, bool expected)
        => Assert.Equal(expected, WordTextExtractor.IsWordContentType(type));
}
