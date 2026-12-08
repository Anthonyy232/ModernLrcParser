using System.Reflection;
using System.Text.RegularExpressions;
using ModernLrc.Diagnostics;

namespace ModernLrc.Tests.Contract;

public sealed partial class DiagnosticCodeContractTests
{
    // Append-only: consumers switch on these, so an entry is never edited, removed or reused.
    // A new code gets a new line.
    private static readonly Dictionary<string, string> Pinned = new()
    {
        ["UnclosedTag"] = "LRC0001",
        ["InvalidTimestamp"] = "LRC0002",
        ["MalformedIdTag"] = "LRC0003",
        ["UnknownIdTag"] = "LRC0004",
        ["InvalidOffset"] = "LRC0005",
        ["InvalidLength"] = "LRC0006",
        ["InvalidEnhancedTimestamp"] = "LRC0007",
        ["UnclosedEnhancedTimestamp"] = "LRC0008",
        ["EmptyTimestamp"] = "LRC0009",
        ["EncodingFallback"] = "LRC0010",
        ["ConflictingMetadata"] = "LRC0020",
        ["DuplicateMetadata"] = "LRC0021",
        ["NonStandardTimestamp"] = "LRC0030",
        ["TruncatedPrecision"] = "LRC0031",
        ["DroppedUntimedText"] = "LRC0050",
        ["TimestampWithoutText"] = "LRC0051",
        ["LinesReordered"] = "LRC0060",
        ["ImplausibleTimestamp"] = "LRC0070",
        ["EmptyEnhancedWord"] = "LRC0080",
        ["UnrepresentableVoiceTransition"] = "LRC0090",
        ["BracketedContentTolerance"] = "LRC0091",
        ["Id3LanguagePrefixStripped"] = "LRC0092",
        ["MaxDiagnosticsReached"] = "LRC0099",
    };

    private static readonly Dictionary<string, string> Current = typeof(LrcDiagnosticIds)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .ToDictionary(f => f.Name, f => (string)f.GetRawConstantValue()!);

    [Fact]
    public void Codes_MatchThePinnedTable()
    {
        Current.OrderBy(p => p.Value).ShouldBe(Pinned.OrderBy(p => p.Value));
        Pinned.Values.ShouldBeUnique();
    }

    [Fact]
    public void DiagnosticsReference_ListsEveryCode_AndNoOthers()
    {
        var documented = CodeRow().Matches(File.ReadAllText("diagnostics-reference.md"))
            .ToDictionary(m => m.Groups[2].Value, m => m.Groups[1].Value);

        documented.OrderBy(p => p.Value).ShouldBe(Current.OrderBy(p => p.Value));
    }

    [GeneratedRegex(@"^\| `(LRC\d{4})` `(\w+)` \|", RegexOptions.Multiline)]
    private static partial Regex CodeRow();
}
