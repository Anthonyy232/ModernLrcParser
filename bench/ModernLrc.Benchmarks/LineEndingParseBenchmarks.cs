using BenchmarkDotNet.Attributes;
using ModernLrc;

namespace ModernLrc.Benchmarks;

[MemoryDiagnoser]
[BenchmarkCategory("LineEnding")]
public class LineEndingParseBenchmarks
{
    private const int LineCount = 500;

    private string _lf = string.Empty;
    private string _crlf = string.Empty;

    [GlobalSetup]
    public void Setup()
    {
        var lfText = Sources.BuildText(LineCount, DocumentShape.Mixed);
        _lf = lfText.Replace("\r\n", "\n", StringComparison.Ordinal);
        _crlf = _lf.Replace("\n", "\r\n", StringComparison.Ordinal);
    }

    [Benchmark(Baseline = true)]
    public LrcParseResult Parse_Lf() => LrcParser.Parse(_lf);

    [Benchmark]
    public LrcParseResult Parse_Crlf() => LrcParser.Parse(_crlf);
}
