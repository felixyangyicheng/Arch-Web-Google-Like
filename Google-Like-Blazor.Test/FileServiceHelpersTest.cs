using System.Text;
using Google_Like_Blazor.Data;
using Google_Like_Blazor.Utils;

namespace Google_Like_Blazor.Test;

/// <summary>
/// Covers SearchHighlighter (shared by the MongoDB and PostgreSQL repositories):
/// keyword highlighting, sentence extraction, escaping and matching.
/// </summary>
public class FileServiceHelpersTest
{
    [Fact]
    public void SearchPage_HighlightsKeyword_AndTagsPageNumber()
    {
        var sb = new StringBuilder();
        var regex = SearchHighlighter.BuildSentenceRegex("tennis");
        SearchHighlighter.SearchPage("I love tennis very much. Other sentence.", 3, "tennis", sb, regex);
        var result = sb.ToString();

        Assert.Contains("<span class='keyword'>tennis</span>", result);
        Assert.Contains("[page 3]", result);
    }

    [Fact]
    public void SearchPage_RegexSpecialCharsInKeyword_AreEscaped()
    {
        var sb = new StringBuilder();
        var regex = SearchHighlighter.BuildSentenceRegex("10.50");
        SearchHighlighter.SearchPage("price is 10.50 dollars.", 1, "10.50", sb, regex);
        // "10.50" must match literally (escaped), not as the pattern "10x50"
        Assert.Contains("<span class='keyword'>10.50</span>", sb.ToString());
    }

    [Fact]
    public void SearchPage_NoMatch_ProducesNothing()
    {
        var sb = new StringBuilder();
        var regex = SearchHighlighter.BuildSentenceRegex("tennis");
        SearchHighlighter.SearchPage("nothing here", 1, "tennis", sb, regex);
        Assert.Empty(sb.ToString());
    }

    [Fact]
    public void SearchPage_CaseInsensitiveKeyword_MatchesAndPreservesOriginalCasing()
    {
        var sb = new StringBuilder();
        var regex = SearchHighlighter.BuildSentenceRegex("TENNIS");
        SearchHighlighter.SearchPage("i love Tennis club.", 1, "TENNIS", sb, regex);
        Assert.Contains("<span class='keyword'>Tennis</span>", sb.ToString());
    }

    private static bool Matches(FileViewModel vm, string keyword)
    {
        var m = typeof(Google_Like_Blazor.Services.FileService)
            .GetMethod("Matches", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        return (bool)m.Invoke(null, new object[] { vm, keyword })!;
    }

    [Theory]
    [InlineData("racket text", "racket", true)]   // content match
    [InlineData("RACKET text", "racket", true)]   // case-insensitive
    [InlineData("nothing", "ball", true)]         // filename match ("tennis_ball.pdf")
    [InlineData("nothing", "cricket", false)]     // no match anywhere
    public void Matches_ChecksPreviewAndFileName(string preview, string keyword, bool expected)
    {
        var vm = new FileViewModel { FileName = "tennis_ball.pdf", TextToPreview = preview };
        Assert.Equal(expected, Matches(vm, keyword));
    }
}
