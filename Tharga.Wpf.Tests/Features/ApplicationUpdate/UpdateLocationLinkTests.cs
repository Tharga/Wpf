using Tharga.Wpf.ApplicationUpdate;

namespace Tharga.Wpf.Tests.Features.ApplicationUpdate;

public class UpdateLocationLinkTests
{
    private const string LocationWithQuery = "https://host.example/releases?sv=2024&sig=a%2Bb&se=2026";

    [Fact]
    public void ReleasesUri_Places_The_File_Before_The_Query_String()
    {
        var result = UpdateLocationLink.ReleasesUri(new Uri(LocationWithQuery));

        Assert.Equal("https://host.example/releases/RELEASES?sv=2024&sig=a%2Bb&se=2026", result.AbsoluteUri);
    }

    [Fact]
    public void ReleasesUri_Does_Not_Double_A_Trailing_Slash()
    {
        var result = UpdateLocationLink.ReleasesUri(new Uri("https://host.example/releases/"));

        Assert.Equal("https://host.example/releases/RELEASES", result.AbsoluteUri);
    }

    [Fact]
    public void ReleasesUri_Works_For_A_Location_Without_A_Path()
    {
        var result = UpdateLocationLink.ReleasesUri(new Uri("https://host.example"));

        Assert.Equal("https://host.example/RELEASES", result.AbsoluteUri);
    }

    [Fact]
    public void OpenInShell_Passes_The_Whole_Uri_To_The_Shell_Without_A_Command_Interpreter()
    {
        var result = UpdateLocationLink.OpenInShell(new Uri(LocationWithQuery));

        Assert.Equal(LocationWithQuery, result.FileName);
        Assert.True(result.UseShellExecute);
        Assert.Equal(string.Empty, result.Arguments);
    }
}
