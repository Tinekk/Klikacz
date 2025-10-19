using System.Runtime.InteropServices;

namespace Klikacz
{
    [StructLayout(LayoutKind.Explicit)]
    public struct Input
    {
        [FieldOffset(4)]
        public HardwareInput hi;
        [FieldOffset(4)]
        public KeyboardInput ki;
        [FieldOffset(4)]
        public MouseInput mi;
        [FieldOffset(0)]
        public int type;
    }
}
