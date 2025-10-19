using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PInvoke
{
    // TODO: Move to other dll - reusable
    // To avoid timeouts set LowLevelHooksTimeout DWORD value in the registry at HKEY_CURRENT_USER\Control Panel\Desktop to a larger value.

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;

        public POINT(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MSLLHOOKSTRUCT
    {
        public POINT pt;
        public int mouseData;
        public int flags;
        public int time;
        public UIntPtr dwExtraInfo;
    }

    public abstract class BaseHook
    {
        protected IntPtr _hookID = IntPtr.Zero;
        protected HookType _hookType;
        private LowLevelProc hookCallbackHolder;

        public BaseHook(HookType type)
        {
            _hookType = type;
            hookCallbackHolder = HookCallback;
            _hookID = SetHook();
        }

        ~BaseHook()
        {
            UnhookWindowsHookEx(_hookID);
        }

        protected abstract IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam);

        private IntPtr SetHook()
        {
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
                return SetWindowsHookEx((int)_hookType, hookCallbackHolder, GetModuleHandle(curModule.ModuleName), 0);
        }

        //TODO: Move
        #region Imports
        protected delegate IntPtr LowLevelProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        protected static extern IntPtr SetWindowsHookEx(int idHook, LowLevelProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        protected static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", SetLastError = true)]
        protected static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", SetLastError = true)]
        protected static extern IntPtr GetModuleHandle(string lpModuleName);

        #endregion
    }

    public class MouseHook : BaseHook
    {
        public MouseHook()
            : base(HookType.WH_MOUSE_LL) { }

        public delegate void OnMouseDelegate(VKeys key, int x, int y);
        public OnMouseDelegate OnMouseClick;

        protected override IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode == 0)
            {
                if (wParam == (IntPtr)WindowsMessages.LBUTTONDOWN || wParam == (IntPtr)WindowsMessages.RBUTTONDOWN)
                {
                    MSLLHOOKSTRUCT hookStruct = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
                    VKeys vkCode = wParam == (IntPtr)WindowsMessages.LBUTTONDOWN ? VKeys.LBUTTON : VKeys.RBUTTON;
                    OnMouseClick?.BeginInvoke(vkCode, hookStruct.pt.X, hookStruct.pt.Y, null, null);
                    return IntPtr.Zero;
                }
            }

            return CallNextHookEx((IntPtr)0, nCode, wParam, lParam);
        }
    }

    public class KeyboardHook : BaseHook
    {
        public delegate void OnKeyDelegate(VKeys key);
        public OnKeyDelegate OnKeyUp;
        public OnKeyDelegate OnKeyDown;

        public bool Control { get; set; }
        public bool Alt { get; set; }
        public bool Shift { get; set; }
        public bool Win { get; set; }

        public KeyboardHook()
            : base(HookType.WH_KEYBOARD_LL) { }

        protected override IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                VKeys vkCode = (VKeys)Marshal.ReadInt32(lParam);
                if (wParam == (IntPtr)WindowsMessages.KEYDOWN || wParam == (IntPtr)WindowsMessages.SYSKEYDOWN)
                {
                    if (vkCode == VKeys.LMENU || vkCode == VKeys.RMENU)
                        Alt = true;
                    else
                        OnKeyUp?.BeginInvoke(vkCode, null, null);
                }
                else if (wParam == (IntPtr)WindowsMessages.KEYUP || wParam == (IntPtr)WindowsMessages.SYSKEYUP)
                {
                    if (vkCode == VKeys.LMENU || vkCode == VKeys.RMENU)
                        Alt = false;
                    else
                        OnKeyDown?.BeginInvoke(vkCode, null, null);
                }
                return IntPtr.Zero;
            }

            return CallNextHookEx((IntPtr)0, nCode, wParam, lParam);
        }
    }
}
