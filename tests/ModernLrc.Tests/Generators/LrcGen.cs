using CsCheck;
using ModernLrc.Model;

namespace ModernLrc.Tests.Generators;

internal static class LrcGen
{
    public static Gen<LrcTimestamp> Timestamp =>
        Gen.Long[0, 24L * 60 * 60 * 100].Select(cs => LrcTimestamp.FromMilliseconds(cs * 10));

    public static Gen<string> SimpleText =>
        Gen.Char[' ', '~']
            .Where(c => c != '[' && c != ']' && c != '<' && c != '>')
            .Array[1, 32]
            .Select(chars => new string(chars));
}
