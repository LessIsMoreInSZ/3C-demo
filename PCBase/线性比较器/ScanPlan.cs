namespace LinearComparatorDemo;

/// <summary>
/// Application-side planning convention: include both ends when the end is
/// exactly on the grid. This is NOT a claim about device endpoint semantics.
/// </summary>
public sealed record ScanPlan(int StartCount, int EndCount, int StepCount, int PulseWidthTicks)
{
    public bool Forward => EndCount > StartCount;
    public long PlannedCount => Math.Abs((long)EndCount - StartCount) / StepCount + 1;

    public static ScanPlan FromMillimeters(
        decimal startMm, decimal endMm, decimal spacingMm,
        decimal countsPerMm, decimal pulseWidthUs)
    {
        if (countsPerMm <= 0 || spacingMm <= 0)
            throw new ArgumentOutOfRangeException(nameof(spacingMm), "比例和间距必须大于零。");
        int start = ToCounts(startMm, countsPerMm);
        int end = ToCounts(endMm, countsPerMm);
        int step = ToCounts(spacingMm, countsPerMm);
        // The inspected SDK declares a 10 ns tick, 100..9,999,999 ticks.
        int ticks = checked((int)decimal.Round(
            pulseWidthUs * 100m, 0, MidpointRounding.AwayFromZero));
        var plan = new ScanPlan(start, end, step, ticks);
        plan.Validate();
        return plan;
    }

    public static int ToCounts(decimal mm, decimal countsPerMm)
    {
        if (countsPerMm <= 0)
            throw new ArgumentOutOfRangeException(nameof(countsPerMm));
        return checked((int)decimal.Round(
            mm * countsPerMm, 0, MidpointRounding.AwayFromZero));
    }

    public void Validate()
    {
        if (StartCount == EndCount)
            throw new ArgumentException("起止位置必须不同；单点触发应单独验证。");
        if (StepCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(StepCount));
        if (PulseWidthTicks is < 100 or > 9_999_999)
            throw new ArgumentOutOfRangeException(nameof(PulseWidthTicks));
    }

    public IEnumerable<int> Positions()
    {
        Validate();
        int sign = Forward ? 1 : -1;
        for (long k = 0; k < PlannedCount; k++)
            yield return checked((int)(StartCount + sign * k * StepCount));
    }

    public static uint ComparatorMask(int comparator)
    {
        if (comparator is < 0 or > 9)
            throw new ArgumentOutOfRangeException(nameof(comparator));
        return 1u << comparator;
    }
}

/// <summary>
/// Offline teaching model: once per ordered target crossing.
/// It is neither a real-time trigger nor a complete hardware simulator.
/// </summary>
public sealed class CrossingSimulator
{
    private readonly Queue<int> remaining;
    private readonly bool forward;
    private int previous;
    public int TriggerCount { get; private set; }

    public CrossingSimulator(ScanPlan plan, int initialPosition)
    {
        plan.Validate();
        if (plan.PlannedCount > 1_000_000)
            throw new ArgumentOutOfRangeException(nameof(plan), "教学仿真最多展开100万个点。");
        forward = plan.Forward;
        if (forward ? initialPosition >= plan.StartCount : initialPosition <= plan.StartCount)
            throw new ArgumentException("初始位置必须位于第一个触发点之前。");
        previous = initialPosition;
        remaining = new Queue<int>(plan.Positions());
    }

    public IReadOnlyList<int> AdvanceTo(int current)
    {
        if (forward ? current < previous : current > previous)
            throw new InvalidOperationException("教学仿真只支持本段单调运动；回程应新建计划。");
        var fired = new List<int>();
        while (remaining.Count > 0)
        {
            int target = remaining.Peek();
            bool crossed = forward
                ? previous < target && current >= target
                : previous > target && current <= target;
            if (!crossed) break;
            fired.Add(remaining.Dequeue());
            TriggerCount++;
        }
        previous = current;
        return fired;
    }
}
