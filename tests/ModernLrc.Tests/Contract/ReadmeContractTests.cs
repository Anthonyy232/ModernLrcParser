using System.Text.RegularExpressions;

namespace ModernLrc.Tests.Contract;

public sealed partial class ReadmeContractTests
{
    [Fact]
    public void PackageReadme_ShowsOnlyCodeTheMainReadmeShows()
    {
        string main = File.ReadAllText("README.md");

        foreach (Match snippet in CodeFence().Matches(File.ReadAllText("README.package.md")))
            main.ShouldContain(snippet.Value);
    }

    [GeneratedRegex(@"^```csharp\n.*?^```", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex CodeFence();
}
