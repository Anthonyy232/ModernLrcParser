using System.Runtime.CompilerServices;

namespace ModernLrc.Internal;

internal ref struct LrcCursor
{
    public const char EndOfInput = '\0';

    private readonly ReadOnlySpan<char> _source;

    public int Position;

    public int Line;

    public int LineStart;

    public LrcCursor(ReadOnlySpan<char> source)
    {
        _source = source;
        Position = 0;
        Line = 1;
        LineStart = 0;
    }

    public readonly bool IsAtEnd
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Position >= _source.Length;
    }

    public readonly int Length => _source.Length;

    public readonly int Column => Position - LineStart + 1;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly char Peek() => Position < _source.Length ? _source[Position] : EndOfInput;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Advance()
    {
        if (Position < _source.Length)
        {
            char c = _source[Position++];
            if (c == '\n')
            {
                Line++;
                LineStart = Position;
            }
        }
    }

    public readonly ReadOnlySpan<char> RemainingSpan
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _source[Position..];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly ReadOnlySpan<char> Slice(int length)
        => _source.Slice(Position, length);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly int IndexOfWithinLine(char terminator)
    {
        var slice = _source[Position..];
        int idx = slice.IndexOfAny(terminator, '\n', '\r');
        if (idx < 0) return -1;
        return slice[idx] == terminator ? Position + idx : -1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly int IndexOfLineEnd()
    {
        int i = _source[Position..].IndexOfAny('\n', '\r');
        return i < 0 ? _source.Length : Position + i;
    }

    public void SkipToLineEnd() => Position = IndexOfLineEnd();

    public void ConsumeLineTerminator()
    {
        if (Position >= _source.Length) return;
        if (_source[Position] == '\r')
        {
            Advance();
            if (Position < _source.Length && _source[Position] == '\n') Advance();
        }
        else if (_source[Position] == '\n')
        {
            Advance();
        }
    }
}
