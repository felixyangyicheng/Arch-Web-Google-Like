using OxParagraph = DocumentFormat.OpenXml.Wordprocessing.Paragraph;
using OxText = DocumentFormat.OpenXml.Wordprocessing.Text;
using DocumentFormat.OpenXml.Packaging;

namespace Google_Like_Blazor.Utils;

/// <summary>
/// Pure-managed Word text extraction (no MS Word automation, cross-platform):
/// <list type="bullet">
///  <item>.docx — OOXML zip container ("PK" header) via DocumentFormat.OpenXml (MIT)</item>
///  <item>.doc&nbsp;97-2003 — OLE compound file (D0 CF 11 E0 header) via b2xtranslator's
///  DocTextExtractor (BSD-3, package GHSoftware.WordDocTextExtractor)</item>
/// </list>
/// Text is returned as a one-element string[] (Word has no pages) so the existing
/// page-based search/highlight pipeline works unchanged; returns null when the
/// payload is not an parseable Word document (caller then falls back to PdfPig).
/// </summary>
public static class WordTextExtractor
{
    /// <summary>True for application/msword, vnd.ms-word, vnd.openxmlformats...wordprocessingml.</summary>
    public static bool IsWordContentType(string? type) =>
        !string.IsNullOrEmpty(type) &&
        (type.Contains("word", StringComparison.OrdinalIgnoreCase) ||
         type.Contains("officedocument", StringComparison.OrdinalIgnoreCase));

    public static string[]? TryExtractPages(byte[] content, string? contentType)
    {
        if (content is null || content.Length < 8) return null;
        if (!IsWordContentType(contentType)) return null;

        try
        {
            // OOXML zip container => .docx
            if (content[0] == 0x50 && content[1] == 0x4B) // 'P' 'K'
            {
                var text = ExtractDocx(content);
                return string.IsNullOrWhiteSpace(text) ? null : [text];
            }

            // OLE compound file => .doc 97-2003
            if (content[0] == 0xD0 && content[1] == 0xCF &&
                content[2] == 0x11 && content[3] == 0xE0)
            {
                var text = ExtractDoc(content);
                return string.IsNullOrWhiteSpace(text) ? null : [text];
            }
        }
        catch
        {
            // Malformed or encrypted document — caller decides the fallback.
        }
        return null;
    }

    private static string ExtractDocx(byte[] content)
    {
        using var ms = new MemoryStream(content);
        using var doc = WordprocessingDocument.Open(ms, false);
        var body = doc.MainDocumentPart?.Document?.Body;
        if (body is null) return string.Empty;
        // One line per paragraph; table cells contain their own paragraphs and are covered.
        return string.Join("\n", body.Descendants<OxParagraph>()
            .Select(p => string.Concat(p.Descendants<OxText>().Select(t => t.Text ?? string.Empty))));
    }

    private static string ExtractDoc(byte[] content)
    {
        // The b2xtranslator extractor is file-based; buffer the upload payload to a
        // short-lived temp file (uploads are rare compared to searches).
        var path = Path.Combine(Path.GetTempPath(), $"glike-doc-{Guid.NewGuid():N}.doc");
        try
        {
            File.WriteAllBytes(path, content);
            var text = b2xtranslator.txt.DocTextExtractor.ExtractTextFromFile(path);
            return text?.Replace("\r", "\n") ?? string.Empty;
        }
        finally
        {
            try { File.Delete(path); } catch { /* best effort */ }
        }
    }
}
