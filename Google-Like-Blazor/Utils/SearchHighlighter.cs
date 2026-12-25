using System.Text;
using System.Text.RegularExpressions;

namespace Google_Like_Blazor.Utils;

/// <summary>
/// Shared keyword-in-sentence extraction + HTML highlighting, used by both the
/// MongoDB and PostgreSQL repositories. The sentence Regex is built once per
/// search and reused across every page/file (it used to be recompiled per page).
/// RegexOptions.NonBacktracking gives linear-time matching on untrusted keywords.
/// </summary>
public static class SearchHighlighter
{
    public static Regex BuildSentenceRegex(string keyword) =>
        new(@"[^.!?;]*" + Regex.Escape(keyword) + @"[^.!?;]*",
            RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);

    public static void SearchPage(string pageText, int pageNumber, string keyword,
        StringBuilder sb, Regex sentenceRegex)
    {
        foreach (Match m in sentenceRegex.Matches(pageText))
        {
            sb.Append("<p> [page ").Append(pageNumber)
              .Append("] << ").Append(Highlight(m.Value, keyword)).Append(" >> </p>");
        }
    }

    /// <summary>Case-insensitive span injection without a second Regex pass.</summary>
    private static string Highlight(string sentence, string keyword)
    {
        var sb = new StringBuilder(sentence.Length + 32);
        var pos = 0;
        int idx;
        while ((idx = sentence.IndexOf(keyword, pos, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            sb.Append(sentence, pos, idx);
            sb.Append("<span class='keyword'>");
            sb.Append(sentence, idx, keyword.Length);
            sb.Append("</span>");
            pos = idx + keyword.Length;
        }
        sb.Append(sentence, pos, sentence.Length - pos);
        return sb.ToString();
    }
}
