using System.Runtime.InteropServices;

namespace LinearComparatorDemo;

/// <summary>
/// Minimal ABI declarations checked against the official C#C2A4Demo package:
/// MiniEcatLib.cs and the DLL export table. No native binary is redistributed.
/// Keep the vendor's spellings: BingdingEncoder and BandingCompare.
/// Calling these methods requires the matching vendor runtime and drivers.
/// </summary>
internal static class NativeMethods
{
    private const string Dll = "MiniEcatLib.dll";

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_InitEcat(ref int slaveCount, int option);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern IntPtr Mb_GetSlaveName(int slaveNo);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4Encoder_GetEncoderData(int slaveNo, int encoderNo, ref int data);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4Encoder_GetParam(
        int slaveNo, int encoderNo, ref int mode, ref int direction, ref int enable);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4LineCmp_SetEnable(int slaveNo, int comparatorNo, int enable);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4LineCmp_BingdingEncoder(int slaveNo, int encoderNo, int comparatorNo);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4LineCmp_SetTriggerData(
        int slaveNo, int comparatorNo, int start, int end, int interval);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4LineCmp_GetTriggerData(
        int slaveNo, int comparatorNo, ref int start, ref int end, ref int interval);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4LineCmp_GetBingdingEncoder(
        int slaveNo, int comparatorNo, ref int encoderNo);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4TrigOut_SetOutMode(int slaveNo, int mode);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4TrigOut_SetTrigMode(int slaveNo, int outputNo, int mode);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4TrigOut_SetPulseWidth(int slaveNo, int outputNo, int width);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4TrigOut_GetPulseWidth(int slaveNo, int outputNo, ref int width);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4TrigOut_BandingCompare(
        int slaveNo, int outputNo, uint lineMask, uint presetMask, uint polarity);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4TrigOut_GetBanding(
        int slaveNo, int outputNo, ref uint lineMask, ref uint presetMask, ref int polarity);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4TrigOut_BandingDynamic(int slaveNo, int outputNo, uint mask);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4TrigOut_BindingSegmLine(int slaveNo, int outputNo, uint mask);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4TrigOut_Set2DCompare(int slaveNo, int outputNo, uint enable);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4TrigOut_ResetCounter(int slaveNo, int outputNo);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int Mb_E4O4TrigOut_GetCounter(int slaveNo, int outputNo, ref int count);
}
