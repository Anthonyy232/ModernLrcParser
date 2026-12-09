using System.Globalization;
using System.Text;

namespace ModernLrc.Model;

internal readonly record struct LrcTimestampShape(LrcTimestamp Value, bool IsCanonical, int FractionLength)
{
    public bool HasSubMillisecondPrecision => FractionLength > 3;
}

public readonly partial struct LrcTimestamp
{
    private const long MaxHours = 24L * 365 * 100;

    private const int NoFraction = -1;

    /// <summary>Parse an LRC timestamp: <c>mm:ss</c> with an optional fraction after <c>.</c>,
    /// <c>,</c> or (legacy) <c>:</c>, or hours notation <c>h:mm:ss[.fff]</c>. Minutes are unbounded
    /// in the two-segment form; fractions beyond milliseconds are truncated; negative input is
    /// rejected. Always uses <see cref="CultureInfo.InvariantCulture"/>.</summary>
    public static LrcTimestamp Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
        => TryParse(s, provider, out var result)
            ? result
            : throw new FormatException($"Input '{s.ToString()}' is not a valid LRC timestamp.");

    /// <summary>Parse from a string. Throws on null.</summary>
    public static LrcTimestamp Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>Try-parse a string. Null returns false.</summary>
    public static bool TryParse(string? s, IFormatProvider? provider, out LrcTimestamp result)
        => TryParse(s.AsSpan(), provider, out result);

    /// <summary>Try-parse a span.</summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out LrcTimestamp result)
    {
        bool ok = TryParseWithShape(s, out var shape);
        result = shape.Value;
        return ok;
    }

    internal static bool TryParseWithShape(ReadOnlySpan<char> s, out LrcTimestampShape shape)
    {
        if (s is [var m1, var m2, ':', var s1, var s2, '.', var f1, var f2]
            && char.IsAsciiDigit(m1) && char.IsAsciiDigit(m2) && s1 is >= '0' and <= '5' && char.IsAsciiDigit(s2)
            && char.IsAsciiDigit(f1) && char.IsAsciiDigit(f2))
        {
            long ms = ((m1 - '0') * 10 + (m2 - '0')) * 60_000 + ((s1 - '0') * 10 + (s2 - '0')) * 1_000
                + ((f1 - '0') * 10 + (f2 - '0')) * 10;
            shape = new LrcTimestampShape(new LrcTimestamp(ms * TimeSpan.TicksPerMillisecond), IsCanonical: true, FractionLength: 2);
            return true;
        }

        shape = default;
        int fractionSeparator = s.IndexOfAny('.', ',');
        bool hasDecimal = fractionSeparator >= 0;
        var clock = hasDecimal ? s[..fractionSeparator] : s;
        var decimals = hasDecimal ? s[(fractionSeparator + 1)..] : default;

        Span<Range> parts = stackalloc Range[5];
        int count = clock.Split(parts, ':');
        ReadOnlySpan<Range> segments = parts[..count];

        if (TryParseHoursNotation(clock, segments, decimals, hasDecimal, out shape)) return true;
        if (!TryParseMinutesNotation(clock, segments, decimals, hasDecimal, out var value, out int fractionLength)) return false;

        bool isCanonical = hasDecimal && s[fractionSeparator] == '.' && fractionLength == 2;
        shape = new LrcTimestampShape(value, isCanonical, fractionLength);
        return true;
    }

    private static bool TryParseHoursNotation(
        ReadOnlySpan<char> clock, ReadOnlySpan<Range> segments, ReadOnlySpan<char> decimals, bool hasDecimal,
        out LrcTimestampShape shape)
    {
        shape = default;
        bool colonFraction = segments.Length == 4;
        if (segments.Length is not (3 or 4) || (colonFraction && hasDecimal)) return false;
        if (IsZeroHours(clock[segments[0]])) return false;
        if (!TryComposeHours(clock[segments[0]], clock[segments[1]], clock[segments[2]],
                colonFraction ? clock[segments[3]] : decimals, hasFraction: colonFraction || hasDecimal,
                out var value, out int fractionLength))
            return false;

        shape = new LrcTimestampShape(value, IsCanonical: false, fractionLength);
        return true;
    }

    private static bool IsZeroHours(ReadOnlySpan<char> hours) => !hours.ContainsAnyExcept('0');

    private static bool TryParseMinutesNotation(
        ReadOnlySpan<char> clock, ReadOnlySpan<Range> segments, ReadOnlySpan<char> decimals, bool hasDecimal,
        out LrcTimestamp value, out int fractionLength)
    {
        value = default;
        fractionLength = NoFraction;
        bool legacyColonFraction = segments.Length == 3 && !hasDecimal;
        if (segments.Length != 2 && !legacyColonFraction) return false;
        return TryComposeMinutes(clock[segments[0]], clock[segments[1]],
            legacyColonFraction ? clock[segments[2]] : decimals, hasFraction: legacyColonFraction || hasDecimal,
            out value, out fractionLength);
    }

    private static bool TryComposeHours(
        ReadOnlySpan<char> hours, ReadOnlySpan<char> minutes, ReadOnlySpan<char> seconds,
        ReadOnlySpan<char> fraction, bool hasFraction, out LrcTimestamp value, out int fractionLength)
    {
        if (TryParseDigits(hours, MaxHours, out long h))
            return TryCompose(h, minutes, maxMinutes: 59, seconds, fraction, hasFraction, out value, out fractionLength);
        value = default;
        fractionLength = NoFraction;
        return false;
    }

    private static bool TryComposeMinutes(
        ReadOnlySpan<char> minutes, ReadOnlySpan<char> seconds,
        ReadOnlySpan<char> fraction, bool hasFraction, out LrcTimestamp value, out int fractionLength)
        => TryCompose(0, minutes, maxMinutes: MaxHours * 60, seconds, fraction, hasFraction, out value, out fractionLength);

    private static bool TryCompose(
        long hours, ReadOnlySpan<char> minutes, long maxMinutes, ReadOnlySpan<char> seconds,
        ReadOnlySpan<char> fraction, bool hasFraction, out LrcTimestamp value, out int fractionLength)
    {
        value = default;
        fractionLength = hasFraction ? fraction.Length : NoFraction;
        long frac = 0;
        if (!TryParseDigits(minutes, maxMinutes, out long m)) return false;
        if (!TryParseDigits(seconds, 59, out long sec)) return false;
        if (hasFraction && !TryParseDigits(fraction, int.MaxValue, out frac)) return false;

        for (int i = fraction.Length; i > 3; i--) frac /= 10;
        for (int i = fraction.Length; i < 3; i++) frac *= 10;

        value = new LrcTimestamp(((hours * 60 + m) * 60 + sec) * TimeSpan.TicksPerSecond + frac * TimeSpan.TicksPerMillisecond);
        return true;
    }

    private static bool TryParseDigits(ReadOnlySpan<char> s, long max, out long value)
        => long.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value <= max;

    static LrcTimestamp IParsable<LrcTimestamp>.Parse(string s, IFormatProvider? provider) => Parse(s, provider);

    static bool IParsable<LrcTimestamp>.TryParse(string? s, IFormatProvider? provider, out LrcTimestamp result)
        => TryParse(s, provider, out result);

    static LrcTimestamp ISpanParsable<LrcTimestamp>.Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
        => Parse(s, provider);

    static bool ISpanParsable<LrcTimestamp>.TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out LrcTimestamp result)
        => TryParse(s, provider, out result);

    private const int MaxFormattedLength = 32;

    /// <inheritdoc />
    public override string ToString() => ToString("G", CultureInfo.InvariantCulture);

    /// <summary>Format using a code: <c>"G"</c> (default, <c>mm:ss.xx</c>), <c>"F"</c> (<c>mm:ss.xxx</c>),
    /// <c>"S"</c> (<c>mm:ss</c>), <c>"B"</c> (<c>[mm:ss.xx]</c>), <c>"W"</c> (<c>&lt;mm:ss.xx&gt;</c>).</summary>
    /// <exception cref="FormatException"><paramref name="format"/> is not one of the codes above.</exception>
    public string ToString(string? format, IFormatProvider? formatProvider = null)
    {
        Span<char> buf = stackalloc char[MaxFormattedLength];
        TryFormat(buf, out int written, format.AsSpan(), formatProvider);
        return new string(buf[..written]);
    }

    /// <inheritdoc />
    /// <exception cref="FormatException"><paramref name="format"/> is not a supported code.</exception>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        char code = format.IsEmpty ? 'G' : format[0];
        long totalSeconds = _ticks / TimeSpan.TicksPerSecond;
        long minutes = totalSeconds / 60;
        long seconds = totalSeconds % 60;
        long fracTicks = _ticks % TimeSpan.TicksPerSecond;
        long centis = fracTicks / (TimeSpan.TicksPerSecond / 100);
        long millis = fracTicks / TimeSpan.TicksPerMillisecond;
        var ic = CultureInfo.InvariantCulture;

        return code switch
        {
            'G' => destination.TryWrite(ic, $"{minutes:00}:{seconds:00}.{centis:00}", out charsWritten),
            'F' => destination.TryWrite(ic, $"{minutes:00}:{seconds:00}.{millis:000}", out charsWritten),
            'S' => destination.TryWrite(ic, $"{minutes:00}:{seconds:00}", out charsWritten),
            'B' => destination.TryWrite(ic, $"[{minutes:00}:{seconds:00}.{centis:00}]", out charsWritten),
            'W' => destination.TryWrite(ic, $"<{minutes:00}:{seconds:00}.{centis:00}>", out charsWritten),
            _ => throw new FormatException($"Format '{format.ToString()}' is not supported."),
        };
    }

    /// <inheritdoc />
    /// <exception cref="FormatException"><paramref name="format"/> is not a supported code.</exception>
    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        Span<char> chars = stackalloc char[MaxFormattedLength];
        TryFormat(chars, out int charsWritten, format, provider);
        return Encoding.UTF8.TryGetBytes(chars[..charsWritten], utf8Destination, out bytesWritten);
    }
}
