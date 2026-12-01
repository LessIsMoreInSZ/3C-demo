using System.Text;
using LinearComparatorDemo;

Console.OutputEncoding = Encoding.UTF8;
if (args.Length == 1 && args[0] == "--self-test")
    return SelfTests.Run();
if (args.Length != 0)
{
    Console.Error.WriteLine("用法：dotnet run [-- --self-test]；本程序没有自动连接硬件的命令。");
    return 2;
}

const decimal scale = 10_000m;
ScanPlan plan = ScanPlan.FromMillimeters(10m, 100m, 2m, scale, 10m);
Console.WriteLine("线性比较器 C# 教学演示 / 默认完全离线");
Console.WriteLine("不会加载 MiniEcatLib.dll，不会连接总线，不会驱动轴或输出电平。");
Console.WriteLine($"计数比例：{scale} count/mm");
Console.WriteLine($"起点 {plan.StartCount}，终点 {plan.EndCount}，间距 {plan.StepCount} count");
Console.WriteLine($"脉宽 {plan.PulseWidthTicks} × 10 ns = {plan.PulseWidthTicks / 100m} μs");
Console.WriteLine($"逻辑比较器 0 的绑定掩码：0x{ScanPlan.ComparatorMask(0):X}");
Console.WriteLine($"按本程序含首尾约定，规划 {plan.PlannedCount} 个点；硬件端点须实测确认。");

var simulation = new CrossingSimulator(plan, initialPosition: 0);
// Large steps deliberately cross multiple targets to illustrate why == is
// insufficient in a software teaching model. Timing here has no real meaning.
foreach (int current in new[] { 95_000, 165_000, 400_000, 1_100_000 })
{
    var fired = simulation.AdvanceTo(current);
    Console.WriteLine($"位置推进到 {current,8}: 本次越过 {fired.Count,2} 点");
}
Console.WriteLine($"总计：{simulation.TriggerCount} 个位置事件。");
Console.WriteLine("真实硬件调用顺序见 E4O4TriggerController.cs 和主文档。");
return 0;
