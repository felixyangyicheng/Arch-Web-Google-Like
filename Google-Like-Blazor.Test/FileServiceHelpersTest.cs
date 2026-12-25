using System.Reflection;
using System.Text;
using Google_Like_Blazor.Data;

namespace Google_Like_Blazor.Test;

/// <summary>
/// Covers FileService's shared search helpers (private statics) used by all
/// five search strategies: keyword highlighting, sentence extraction and matching.
/// </summary>
public class FileServiceHelpersTest
{
    private static readonly Type FileServiceType =
        typeof(Google_Like_Blazor.Services.FileService);

    private static void SearchPage(string pageText, int pageNumber, string keyword, StringBuilder sb)
        => FileServiceType
            .GetMethod("SearchPage", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, new object[] { pageText, pageNumber, keyword, sb });

    private static bool Matches(FileViewModel vm, string keyword)
        => (bool)FileServiceType
            .GetMethod("Matches", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, new object[] { vm, keyword })!;

    [Fact]
    public void SearchPage_HighlightsKeyword_AndTagsPageNumber()
    {
        var sb = new StringBuilder();
        SearchPage("I love tennis very much. Other sentence.", 3, "tennis", sb);
        var result = sb.ToString();

        Assert.Contains("<span class='keyword'>tennis</span>", result);
        Assert.Contains("[page 3]", result);
    }

    [Fact]
    public void SearchPage_RegexSpecialCharsInKeyword_AreEscaped()
    {
        var sb = new StringBuilder();
        SearchPage("price is 10.50 dollars.", 1, "10.50", sb);
        Assert.Contains("<span class='keyword'>10.50</span>", sb.ToString());
    }

    [Fact]
    public void SearchPage_NoMatch_ProducesNothing()
    {
        var sb = new StringBuilder();
        SearchPage("nothing here", 1, "tennis", sb);
        Assert.Empty(sb.ToString());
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
