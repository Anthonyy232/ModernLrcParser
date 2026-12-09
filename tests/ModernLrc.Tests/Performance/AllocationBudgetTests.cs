using System.Text;
using ModernLrc.Model;

namespace ModernLrc.Tests.Performance;

// Bytes allocated are deterministic where time is not: going over a budget means
// the parser or writer gained an allocation on its hot path. Budgets are the
// measured figure (parse 33,000, write 40,120) plus headroom for runtime updates.
public sealed class AllocationBudgetTests
{
    private static readonly string Source = BuildSource();
    private static readonly LrcDocument Document = LrcParser.Parse(Source).Document;

    [Fact]
    public void Parse_StaysWithinItsAllocationBudget()
    {
        Allocated(() => LrcParser.Parse(Source)).ShouldBeLessThanOrEqualTo(34_500);
    }

    [Fact]
    public void Write_StaysWithinItsAllocationBudget()
    {
        Allocated(() => LrcWriter.Write(Document)).ShouldBeLessThanOrEqualTo(42_000);
    }

    private static long Allocated(Action action)
    {
        action();
        long before = GC.GetAllocatedBytesForCurrentThread();
        action();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    private static string BuildSource()
    {
        var sb = new StringBuilder("[ti:Demo Song]\n[ar:Tester]\n[offset:-150]\n");
        for (int i = 0; i < 200; i++)
        {
            string at = $"{i / 60:00}:{i % 60:00}";
            sb.Append(i % 5 == 4
                ? $"[{at}.00]<{at}.00>word <{at}.20>by <{at}.40>word\n"
                : $"[{at}.00]line {i} simple lyric content\n");
        }
        return sb.ToString();
    }
}
