# C# 线性比较器示例

此项目是讲解配套代码，包含离线规划/越点仿真，以及基于核验过的凌臣 Mb_* 函数声明编写的硬件适配类。

## 解决方案入口

打开 [LinearComparatorDemo.sln](LinearComparatorDemo.sln)，或从解决方案构建：

    dotnet build LinearComparatorDemo.sln -c Release

## 离线运行

需要 .NET 10 SDK，无第三方 NuGet 包：

    dotnet run
    dotnet run -- --self-test

默认程序不连接网卡、不加载厂家 DLL、不输出真实脉冲。

## 文件

- ScanPlan.cs：毫米转计数、脉宽换算、比较器掩码与触发点规划。
- Program.cs：离线演示。
- SelfTests.cs：参数、端点约定、越点、边界与互操作元数据自测。
- NativeMethods.cs：与官方 C#C2A4Demo 中 MiniEcatLib.cs 及 DLL 导出名核对的最小声明。
- E4O4TriggerController.cs：作者编写的应用封装，不是厂家名为 MiniBus 的类型。

## 真实硬件接入边界

本次核验包里的 DLL 叫 MiniEcatLib.dll，是 Windows x86 原生 DLL。项目不附带该二进制、驱动或完整厂家 SDK。使用其他版本时必须重新核对 ABI、位数、依赖和返回码。

E4O4TriggerController 假定调用方已初始化并确认从站身份，独占整个 E4O4 模块，轴已停止且下游负载从硬件侧被禁止。它会清理模块全部通道路由，不能直接放到共享模块的生产程序里。

返回码的成功判据必须由对应版本手册给出，并传入构造函数；示例没有把未经核验的“0一定成功”硬编码为厂家规则。

配置、回读通过后才可 Arm；物理脉冲由模块产生，C# 不逐点定时发脉冲。上位机不能据软件禁用操作成功或失败推断实际输出一定处于安全电平。

本次未连接真实模块，硬件适配类仅编译验证。代码不提供实际轴运动、相机就绪、总线释放和生产故障恢复流程。请结合上一级主文档使用。

特别注意：本例仅接受正向硬件区间。反向区间、端点是否触发、重装条件及共享输出合并逻辑，需要用匹配手册和实机确认。
