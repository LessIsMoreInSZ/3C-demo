using System.Reflection;
using System.Runtime.InteropServices;

namespace LinearComparatorDemo;

internal static class SelfTests
{
    public static int Run()
    {
        int passed = 0;
        void Test(string name, Action test)
        {
            test();
            Console.WriteLine($"PASS  {name}");
            passed++;
        }
        static void Assert(bool condition)
        {
            if (!condition) throw new Exception("断言失败。");
        }
        static void Throws<T>(Action action) where T : Exception
        {
            try { action(); }
            catch (T) { return; }
            throw new Exception($"预期异常 {typeof(T).Name}。");
        }

        try
        {
            ScanPlan plan = ScanPlan.FromMillimeters(10m, 100m, 2m, 10_000m, 10m);
            Test("毫米换算", () => Assert(plan.StartCount == 100_000 &&
                plan.EndCount == 1_000_000 && plan.StepCount == 20_000));
            Test("10us换算为1000个10ns", () => Assert(plan.PulseWidthTicks == 1000));
            Test("含首尾教学模型46点", () => Assert(plan.PlannedCount == 46));
            Test("首尾坐标", () => Assert(plan.Positions().First() == 100_000 &&
                plan.Positions().Last() == 1_000_000));
            Test("非整数倍区间不越终点", () => Assert(
                new ScanPlan(0, 10, 3, 1000).Positions().SequenceEqual(new[] { 0, 3, 6, 9 })));
            Test("反向规划", () => Assert(
                new ScanPlan(10, 0, 3, 1000).Positions().SequenceEqual(new[] { 10, 7, 4, 1 })));
            Test("零间距拒绝", () => Throws<ArgumentOutOfRangeException>(
                () => ScanPlan.FromMillimeters(0, 10, 0, 10_000, 10)));
            Test("量化成零的间距拒绝", () => Throws<ArgumentOutOfRangeException>(
                () => ScanPlan.FromMillimeters(0, 10, 0.00001m, 10_000, 10)));
            Test("起止相同拒绝", () => Throws<ArgumentException>(
                () => ScanPlan.FromMillimeters(0, 0, 1, 10_000, 10)));
            Test("负计数比例拒绝", () => Throws<ArgumentOutOfRangeException>(
                () => ScanPlan.ToCounts(1, -1)));
            Test("位置溢出拒绝", () => Throws<OverflowException>(
                () => ScanPlan.ToCounts(1_000_000, 10_000)));
            Test("正负中点舍入一致", () => Assert(
                ScanPlan.ToCounts(0.00005m, 10_000) == 1 &&
                ScanPlan.ToCounts(-0.00005m, 10_000) == -1));
            Test("脉宽范围下界", () => new ScanPlan(0, 1, 1, 100).Validate());
            Test("脉宽范围上界", () => new ScanPlan(0, 1, 1, 9_999_999).Validate());
            Test("过短脉宽拒绝", () => Throws<ArgumentOutOfRangeException>(
                () => new ScanPlan(0, 1, 1, 99).Validate()));
            Test("过长脉宽拒绝", () => Throws<ArgumentOutOfRangeException>(
                () => new ScanPlan(0, 1, 1, 10_000_000).Validate()));
            Test("比较器位掩码", () => Assert(ScanPlan.ComparatorMask(0) == 1 &&
                ScanPlan.ComparatorMask(3) == 8 && ScanPlan.ComparatorMask(9) == 512));
            Test("无效比较器拒绝", () => Throws<ArgumentOutOfRangeException>(
                () => ScanPlan.ComparatorMask(10)));
            Test("跨越多个点不会漏掉教学事件", () =>
            {
                var sim = new CrossingSimulator(plan, 0);
                Assert(sim.AdvanceTo(1_100_000).Count == 46 && sim.TriggerCount == 46);
            });
            Test("停留不会重复计数", () =>
            {
                var sim = new CrossingSimulator(plan, 0);
                sim.AdvanceTo(100_000);
                Assert(sim.AdvanceTo(100_000).Count == 0 && sim.TriggerCount == 1);
            });
            Test("反向越点模型", () =>
            {
                var sim = new CrossingSimulator(new ScanPlan(100, 10, 2, 1000), 110);
                Assert(sim.AdvanceTo(0).Count == 46);
            });
            Test("开始时已过触发点拒绝", () => Throws<ArgumentException>(
                () => new CrossingSimulator(plan, plan.StartCount)));
            Test("教学模型拒绝段内反向", () =>
            {
                var sim = new CrossingSimulator(plan, 0);
                sim.AdvanceTo(20);
                Throws<InvalidOperationException>(() => sim.AdvanceTo(19));
            });
            Test("大规模点展开保护", () => Throws<ArgumentOutOfRangeException>(
                () => new CrossingSimulator(new ScanPlan(0, 2_000_000, 1, 1000), -1)));
            Test("互操作声明使用Cdecl和精确导出名", () =>
            {
                var imports = typeof(NativeMethods).GetMethods(BindingFlags.Static | BindingFlags.NonPublic)
                    .Select(m => m.GetCustomAttribute<DllImportAttribute>()).Where(a => a is not null).ToArray();
                Assert(imports.Length == 20 && imports.All(a =>
                    a!.CallingConvention == CallingConvention.Cdecl &&
                    a.ExactSpelling && a.Value == "MiniEcatLib.dll"));
            });
            Test("共享模块拒绝构造硬件示例", () => Throws<ArgumentException>(
                () => new E4O4TriggerController(1, 0, 0, 0, _ => true, false)));
            Console.WriteLine($"全部通过：{passed} 项；没有加载或执行原生 DLL。");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"测试失败，已通过 {passed} 项：{ex}");
            return 1;
        }
    }
}
