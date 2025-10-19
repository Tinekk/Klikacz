using System;

namespace Klikacz
{
    [Flags]
    public enum KeyboardEventFlag
    {
        KEYDOWN = 0,
        EXTENDEDKEY = 0x0001,
        KEYUP = 0x0002,
        UNICODE = 0x0004,
        SCANCODE = 0x0008,
    }
}
