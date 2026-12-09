using System.Collections.Immutable;
using ModernLrc.Diagnostics;

namespace ModernLrc.Internal;

internal sealed class LrcDiagnosticEmitter
{
    private readonly List<LrcDiagnostic> _items = new();
    private readonly int _maxDiagnostics;
    private bool _capReached;

    public LrcDiagnostic? FirstError { get; private set; }

    public bool IsStrict { get; }

    private bool DiagnosticsDisabled => _maxDiagnostics == 0;

    public bool StrictBail => IsStrict && FirstError is not null;

    public LrcDiagnosticEmitter(LrcParseOptions options)
    {
        _maxDiagnostics = options.MaxDiagnostics;
        IsStrict = options.Strictness == LrcStrictness.Strict;
    }

    public void Emit(LrcDiagnosticSeverity severity, string code, int line, int column, int length, string message)
    {
        var diag = new LrcDiagnostic
        {
            Severity = severity,
            Code = code,
            Line = line,
            Column = column,
            Length = length,
            Message = message,
        };
        if (severity == LrcDiagnosticSeverity.Error)
            FirstError ??= diag;

        if (_items.Count < _maxDiagnostics)
        {
            _items.Add(diag);
        }
        else if (!_capReached)
        {
            _capReached = true;
            if (!DiagnosticsDisabled)
            {
                _items.Add(new LrcDiagnostic
                {
                    Severity = LrcDiagnosticSeverity.Warning,
                    Code = LrcDiagnosticIds.MaxDiagnosticsReached,
                    Line = line,
                    Column = column,
                    Length = 0,
                    Message = $"Diagnostic cap of {_maxDiagnostics} reached; remaining diagnostics suppressed.",
                });
            }
        }
    }

    public ImmutableArray<LrcDiagnostic> ToImmutableArray() => _items.ToImmutableArray();
}
