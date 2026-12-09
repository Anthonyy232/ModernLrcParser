using ModernLrc.Model;

namespace ModernLrc.Internal;

internal static class LrcLineStableSort
{
    public static LrcLine[] Sort(List<LrcLine> lines, out bool reordered)
    {
        reordered = false;
        for (int i = 1; i < lines.Count && !reordered; i++)
            reordered = lines[i].Timestamp < lines[i - 1].Timestamp;

        return reordered ? lines.OrderBy(static l => l.Timestamp).ToArray() : lines.ToArray();
    }
}
