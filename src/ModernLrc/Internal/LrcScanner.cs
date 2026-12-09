using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ModernLrc.Diagnostics;
using ModernLrc.Model;

namespace ModernLrc.Internal;

internal ref partial struct LrcScanner
{
    private LrcCursor _cursor;
    private readonly LrcDiagnosticEmitter _diag;

    private const long ImplausibilityDetectionDisabled = long.MaxValue;

    private readonly long _implausibleTicks;

    private readonly List<LrcLine> _lines;
    private readonly List<LrcTag> _rawTags = new();
    private readonly List<LrcTimestamp> _stampScratch = new(2);
    private readonly List<LrcWord> _wordScratch = new(4);

    private readonly object?[] _fields = new object?[LrcMetadataFields.Count];

    private LrcVoice _currentVoice = LrcVoice.Default;

    public LrcScanner(ReadOnlySpan<char> source, LrcParseOptions options, LrcDiagnosticEmitter emitter)
    {
        _cursor = new LrcCursor(source);
        _diag = emitter;
        _implausibleTicks = options.ImplausibleTimestampThreshold > TimeSpan.Zero
            ? options.ImplausibleTimestampThreshold.Ticks
            : ImplausibilityDetectionDisabled;
        _lines = new List<LrcLine>(Math.Max(4, source.Length / 24));
    }

    private readonly bool IsImplausible(LrcTimestamp timestamp) => timestamp.Ticks > _implausibleTicks;

    public LrcParseResult Run()
    {
        StripLanguagePrefixIfPresent();

        while (!_cursor.IsAtEnd && !_diag.StrictBail)
        {
            ScanLine();
        }

        var sorted = LrcLineStableSort.Sort(_lines, out bool reordered);
        if (reordered)
        {
            _diag.Emit(LrcDiagnosticSeverity.Info, LrcDiagnosticIds.LinesReordered,
                line: 1, column: 1, length: 0,
                "Lines were reordered to maintain ascending-by-timestamp guarantee.");
        }

        return new LrcParseResult
        {
            Document = new LrcDocument
            {
                Metadata = LrcMetadataFields.Create(_fields, ImmutableArray.CreateRange(_rawTags)),
                Lines = ImmutableCollectionsMarshal.AsImmutableArray(sorted),
            },
            Diagnostics = _diag.ToImmutableArray(),
        };
    }

    private void StripLanguagePrefixIfPresent()
    {
        var start = _cursor.RemainingSpan;
        int letters = 0;
        while (letters < 3 && letters < start.Length && char.IsAsciiLetter(start[letters])) letters++;
        if (letters < 2 || !start[letters..].StartsWith("||", StringComparison.Ordinal)) return;

        int prefixLength = letters + 2;
        _diag.Emit(LrcDiagnosticSeverity.Info, LrcDiagnosticIds.Id3LanguagePrefixStripped,
            _cursor.Line, _cursor.Column, prefixLength,
            $"ID3 language prefix '{start[..prefixLength].ToString()}' stripped from start of input.");
        _cursor.Position += prefixLength;
    }

    private void EmitUnclosedAndSkipLine(string code, char opener, int openLine, int openColumn)
    {
        _diag.Emit(LrcDiagnosticSeverity.Error, code,
            openLine, openColumn, 1, $"Unclosed '{opener}'.");
        _cursor.SkipToLineEnd();
        _cursor.ConsumeLineTerminator();
    }
}
