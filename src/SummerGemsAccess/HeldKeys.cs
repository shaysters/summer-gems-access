using System;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;

namespace SummerGemsAccess
{
    // Windows sends a held key again about 30 times a second, and NVDA stops speaking at every one of them: whoever holds
    // an arrow to walk would hear almost nothing. While the game is in front, only the first press of a walking key goes on
    // to other programs. No other key is touched, nothing is kept, and the game itself notices no difference.
    internal class HeldKeys : MonoBehaviour
    {
        private delegate IntPtr Proc(int code, IntPtr w, IntPtr l);
        [StructLayout(LayoutKind.Sequential)] private struct Msg { public IntPtr Window; public uint Message; public IntPtr W, L; public uint Time; public int X, Y; public uint More; }
        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookExW(int id, Proc p, IntPtr module, uint thread);
        [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] private static extern int GetMessageW(out Msg m, IntPtr window, uint from, uint to);
        [DllImport("user32.dll")] private static extern bool PeekMessageW(out Msg m, IntPtr window, uint from, uint to, uint remove);
        [DllImport("user32.dll")] private static extern bool PostThreadMessageW(uint thread, uint message, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandleW(string name);

        private const uint On = 0x8001, Off = 0x8002, Quit = 0x0012;
        private static readonly Proc Hook = Seen;      // kept, so it isn't cleaned up while Windows still calls it
        private static readonly bool[] Held = new bool[256];
        private static IntPtr _hook; private static volatile uint _thread; private bool _wanted;
        internal static volatile int Errors;
#if DEV_TOOLS
        internal static bool Force;
        internal static string State => "thread " + _thread + ", hook " + _hook;
#endif

        private void Start() { new Thread(Run) { IsBackground = true, Name = "held keys" }.Start(); }

        // The screen reader's own hook is asked after the newest one, so this one is made anew each time the game comes to the front.
        private void Update()
        {
            bool want = Application.isFocused && Settings.HeldKeys.On;
#if DEV_TOOLS
            want = Force;   // tests are never in front
#endif
            if (want == _wanted || _thread == 0) return;
            _wanted = want; PostThreadMessageW(_thread, want ? On : Off, IntPtr.Zero, IntPtr.Zero);
            if (Errors > 0) { Plugin.Log.LogWarning("Held keys: Windows refused, error " + Errors); Errors = 0; }
        }

        private void OnApplicationQuit() { if (_thread != 0) PostThreadMessageW(_thread, Quit, IntPtr.Zero, IntPtr.Zero); }

        private static void Run()
        {
            PeekMessageW(out _, IntPtr.Zero, 0, 0, 0); _thread = GetCurrentThreadId();
            while (GetMessageW(out Msg m, IntPtr.Zero, 0, 0) > 0)
            {
                if (_hook != IntPtr.Zero) { UnhookWindowsHookEx(_hook); _hook = IntPtr.Zero; }
                Array.Clear(Held, 0, 256);
                if (m.Message != On) continue;
                _hook = SetWindowsHookExW(13, Hook, GetModuleHandleW(null), 0);
                if (_hook == IntPtr.Zero) Errors = Marshal.GetLastWin32Error();
            }
            if (_hook != IntPtr.Zero) { UnhookWindowsHookEx(_hook); _hook = IntPtr.Zero; }
        }

        private static IntPtr Seen(int code, IntPtr w, IntPtr l)
        {
            if (code == 0 && Repeat(Marshal.ReadInt32(l), (Marshal.ReadInt32(l, 8) & 0x80) != 0)) return (IntPtr)1;
            return CallNextHookEx(IntPtr.Zero, code, w, l);
        }

        // A walking key (arrows, W, A, S, D) that was already down?
        internal static bool Repeat(int key, bool up)
        {
            if (!(key >= 0x25 && key <= 0x28) && key != 'W' && key != 'A' && key != 'S' && key != 'D') return false;
            bool was = Held[key]; Held[key] = !up; return was && !up;
        }
    }
}
