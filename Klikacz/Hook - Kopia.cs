using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Reflection;

namespace Klikacz
{
    class Hook
    {
        [DllImport("user32.dll")]
        private static extern IntPtr SetWindowsHookEx(int code, HookProc func, IntPtr hInstance, int threadID);
        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("Kernel32.dll")]
        private static extern IntPtr GetModuleHandle(string moduleName);
        [DllImport("Kernel32.dll")]
        private static extern HookProc GetProcAddress(IntPtr hModule, string lpProcName);
        [DllImport("Kernel32.dll")]
        static extern int GetLastError();
        [DllImport("Kernel32.dll")]
        public static extern IntPtr LoadLibrary(string libname);
        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
        private static HookProc hookProc;
        private IntPtr result;
        private const int WH_KEYBOARD_LL = 0x0d;
        string sc = Environment.CurrentDirectory + "\\" + "Hook.dll";

        TextBox tb;

        public Hook(TextBox ntb)
        {
            tb = ntb;
        }

        private bool GetHookProc()
        {
            try
            {
                Assembly a = Assembly.LoadFrom(sc);
                Type[] tab = a.GetExportedTypes();
                MethodInfo methodInfo = null;
                foreach (Type t in tab)
                {
                    if (t.GetMethod("MonitorFunction")!=null)
                    {
                        methodInfo = t.GetMethod("MonitorFunction");
                    }
                }
                hookProc = (HookProc)Delegate.CreateDelegate(typeof(HookProc),
                methodInfo);
                return true;
            }
            catch
            {
                return false;
            }
        }
        public bool InstallHook()
        {
            try
            {
                if (GetHookProc())
                {
                    result = SetWindowsHookEx(WH_KEYBOARD_LL, hookProc, LoadLibrary("Hook.dll"), 0);
                     return true;
                }
               else
                  return false;
            }
            catch
            {
                return false;
            }
        }
        public void CloseHook()
        {
            UnhookWindowsHookEx(result);
        }
    }
}
