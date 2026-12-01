namespace LinearComparatorDemo;

/// <summary>
/// An original application wrapper, NOT an official "MiniBus" class.
/// Operates on an already initialized, exclusively owned E4O4 module.
/// No motion commands or bus-lifecycle ownership are implemented here.
/// </summary>
public sealed class E4O4TriggerController
{
    private readonly int slave;
    private readonly int encoder;
    private readonly int comparator;
    private readonly int output;
    private readonly Func<int, bool> isSuccess;
    private ScanPlan? prepared;
    public bool Armed { get; private set; }

    public E4O4TriggerController(
        int slave, int encoder, int comparator, int output,
        Func<int, bool> isSuccessFromMatchingManual,
        bool moduleOwnedExclusively)
    {
        if (!moduleOwnedExclusively)
            throw new ArgumentException("本示例会修改模块级模式并清理全部通道，必须独占模块。");
        if (slave < 1 || encoder is < 0 or > 3 || comparator is < 0 or > 9 ||
            output is < 0 or > 3)
            throw new ArgumentOutOfRangeException(nameof(slave));
        this.slave = slave;
        this.encoder = encoder;
        this.comparator = comparator;
        this.output = output;
        isSuccess = isSuccessFromMatchingManual ??
            throw new ArgumentNullException(nameof(isSuccessFromMatchingManual));
    }

    private void Check(int result, string operation)
    {
        if (!isSuccess(result))
            throw new InvalidOperationException($"{operation} 返回码={result}，请查询匹配版本手册。");
    }

    /// <summary>
    /// Caller must confirm: correct module identity, initialized bus, stationary
    /// axis, physically inhibited downstream load, and calibrated count scale.
    /// Encoder settings are checked rather than reset; its position is NOT zeroed.
    /// </summary>
    public void ConfigureForward(
        ScanPlan plan, bool axisStopped, bool downstreamLoadInhibited)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("本次核对的原生 SDK 为 Windows DLL。");
        plan.Validate();
        if (!plan.Forward)
            throw new NotSupportedException("此硬件示例只开放正向段，反向参数及重装语义待实机验证。");
        if (!axisStopped || !downstreamLoadInhibited)
            throw new InvalidOperationException("须先停轴，并从硬件侧禁止下游实际动作。");
        if (Armed)
            throw new InvalidOperationException("请先 Disarm，再更改计划。");

        prepared = null;
        try
        {
            // Explicitly exclusive: clear old routes so another comparator
            // does not unexpectedly participate in the selected output.
            for (int c = 0; c < 10; c++)
                Check(NativeMethods.Mb_E4O4LineCmp_SetEnable(slave, c, 0), $"禁用比较器{c}");
            for (int o = 0; o < 4; o++)
            {
                Check(NativeMethods.Mb_E4O4TrigOut_BandingCompare(slave, o, 0u, 0u, 0u), "清理线性/预设路由");
                Check(NativeMethods.Mb_E4O4TrigOut_BandingDynamic(slave, o, 0u), "清理动态路由");
                Check(NativeMethods.Mb_E4O4TrigOut_BindingSegmLine(slave, o, 0u), "清理分段路由");
                Check(NativeMethods.Mb_E4O4TrigOut_Set2DCompare(slave, o, 0u), "关闭2D绑定");
            }

            int mode = 0, direction = -1, enabled = 0;
            Check(NativeMethods.Mb_E4O4Encoder_GetParam(
                slave, encoder, ref mode, ref direction, ref enabled), "读取编码器参数");
            if (mode != 4 || direction != 0 || enabled != 1)
                throw new InvalidOperationException("本例要求事先校准好的4倍频、正向、已启用编码器。");
            EnsureBeforeStart(plan);

            // Module-level output mode: 1 = pulse output in inspected SDK.
            Check(NativeMethods.Mb_E4O4TrigOut_SetOutMode(slave, 1), "设置模块输出模式");
            // Output-level trigger mode: 0 = pulse rather than level toggle.
            Check(NativeMethods.Mb_E4O4TrigOut_SetTrigMode(slave, output, 0), "设置脉冲触发");
            Check(NativeMethods.Mb_E4O4TrigOut_SetPulseWidth(
                slave, output, plan.PulseWidthTicks), "设置脉宽");
            // Preserve spelling and parameter order from the inspected ABI.
            Check(NativeMethods.Mb_E4O4LineCmp_BingdingEncoder(
                slave, encoder, comparator), "绑定编码器");
            Check(NativeMethods.Mb_E4O4LineCmp_SetTriggerData(
                slave, comparator, plan.StartCount, plan.EndCount, plan.StepCount), "写入位置区间");
            Check(NativeMethods.Mb_E4O4TrigOut_BandingCompare(
                slave, output, ScanPlan.ComparatorMask(comparator), 0u, 0u), "绑定输出");
            Check(NativeMethods.Mb_E4O4TrigOut_ResetCounter(slave, output), "清零输出事件计数");

            int start = 0, end = 0, step = 0, boundEncoder = -1, width = 0, polarity = -1;
            uint lineMask = 0, presetMask = 0;
            Check(NativeMethods.Mb_E4O4LineCmp_GetTriggerData(
                slave, comparator, ref start, ref end, ref step), "回读位置区间");
            Check(NativeMethods.Mb_E4O4LineCmp_GetBingdingEncoder(
                slave, comparator, ref boundEncoder), "回读编码器绑定");
            Check(NativeMethods.Mb_E4O4TrigOut_GetPulseWidth(slave, output, ref width), "回读脉宽");
            Check(NativeMethods.Mb_E4O4TrigOut_GetBanding(
                slave, output, ref lineMask, ref presetMask, ref polarity), "回读输出绑定");
            if (start != plan.StartCount || end != plan.EndCount || step != plan.StepCount ||
                boundEncoder != encoder || width != plan.PulseWidthTicks ||
                lineMask != ScanPlan.ComparatorMask(comparator) || presetMask != 0 || polarity != 0)
                throw new InvalidOperationException("关键参数回读不一致，未允许使能。");
            prepared = plan;
        }
        catch (Exception original)
        {
            // Best effort only. Cleanup failure never proves output is safe.
            try { Disarm(); }
            catch (Exception cleanup) { original.Data["DisarmFailure"] = cleanup.Message; }
            throw;
        }
    }

    public void Arm(bool axisHeldBeforeStart)
    {
        if (prepared is null)
            throw new InvalidOperationException("尚未完成参数配置与回读。");
        if (Armed)
            throw new InvalidOperationException("已使能，不能重复 Arm。");
        if (!axisHeldBeforeStart)
            throw new InvalidOperationException("使能前须保持轴在第一个触发点之前静止。");
        EnsureBeforeStart(prepared);
        try
        {
            Check(NativeMethods.Mb_E4O4LineCmp_SetEnable(slave, comparator, 1), "使能线性比较器");
            Armed = true;
        }
        catch (Exception original)
        {
            try { Disarm(); }
            catch (Exception cleanup) { original.Data["DisarmFailure"] = cleanup.Message; }
            throw;
        }
    }

    public int ReadOutputCount()
    {
        int value = 0;
        Check(NativeMethods.Mb_E4O4TrigOut_GetCounter(slave, output, ref value), "读取输出计数");
        return value;
    }

    public void Disarm()
    {
        // If this call fails, retain the previous state and report the failure.
        Check(NativeMethods.Mb_E4O4LineCmp_SetEnable(slave, comparator, 0), "禁用线性比较器");
        Armed = false;
        prepared = null; // Deliberately require reconfiguration before another scan.
    }

    private void EnsureBeforeStart(ScanPlan plan)
    {
        int current = 0;
        Check(NativeMethods.Mb_E4O4Encoder_GetEncoderData(slave, encoder, ref current), "读取当前位置");
        if (current >= plan.StartCount)
            throw new InvalidOperationException($"当前位置{current}须小于首个触发点{plan.StartCount}。");
    }
}
