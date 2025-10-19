using System;
using System.Runtime.InteropServices;

namespace Klikacz
{
    [StructLayout(LayoutKind.Sequential)]
    public struct KeyboardInput
    {
        public short wVk;
        public short wScan;
        public int dwFlags;
        public int time;
        public IntPtr dwExtraInfo;
    }
}
