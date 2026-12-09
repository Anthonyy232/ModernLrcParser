using ModernLrc;
using ModernLrc.Diagnostics;
using ModernLrc.Model;

namespace ModernLrc.Tests.Unit.Parser;

public sealed class BracketBoundedScanTests
{
    [Fact]
    public void IdTag_OpenedOnOneLine_ClosedOnAnother_EmitsUnclosedTag()
    {
        var result = LrcParser.Parse("[ti:Some\nTitle]\n[00:01.00]hello");

        result.Diagnostics.ShouldContain(d =>
            d.Code == LrcDiagnosticIds.UnclosedTag
            && d.Severity == LrcDiagnosticSeverity.Error
            && d.Line == 1);

        result.Document.Metadata.Title.ShouldBeNull();
    }

    [Fact]
    public void Timestamp_OpenedOnOneLine_ClosedOnAnother_EmitsUnclosedTag()
    {
        var result = LrcParser.Parse("[00:01.00\n]hello");

        result.Diagnostics.ShouldContain(d =>
            d.Code == LrcDiagnosticIds.UnclosedTag
            && d.Severity == LrcDiagnosticSeverity.Error
            && d.Line == 1);

        result.Document.Lines.ShouldBeEmpty();
    }

    [Fact]
    public void DiagnosticLineNumbers_StayAccurate_AfterUnclosedTagRecovery()
    {
        var result = LrcParser.Parse(
            "[ti:Some\nTitle]\n" +
            "[00:01.00]ok\n" +
            "[bad]junk");

        var lrc0003 = result.Diagnostics.SingleOrDefault(d => d.Code == LrcDiagnosticIds.MalformedIdTag);
        lrc0003.ShouldNotBeNull();
        lrc0003!.Line.ShouldBe(4, "Line counter must remain accurate after recovering from an unclosed tag.");
    }

    [Fact]
    public void RoundTrip_TagWithEmbeddedNewline_DoesNotSurviveReparse()
    {
        var doc = new LrcDocumentBuilder().AddLine("00:01.00", "x").Build() with
        {
            Metadata = new LrcMetadata { Title = "Multi\nLine" },
        };
        var lrc = LrcWriter.Write(doc);

        var reparsed = LrcParser.Parse(lrc);
        reparsed.Diagnostics.ShouldContain(d => d.Code == LrcDiagnosticIds.UnclosedTag);
        reparsed.Document.Metadata.Title.ShouldBeNull();
    }
}
