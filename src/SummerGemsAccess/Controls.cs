using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace SummerGemsAccess
{
    // Controllers. The game itself knows only the keyboard and the mouse, so every button is the mod's. Xbox controllers,
    // and anything Steam or DS4Windows presents as one, are read through Windows' XInput; PlayStation 4 and 5 controllers
    // plugged in or paired as they are, through Windows' older joystick functions. Buttons become the mod's keys for the
    // frame they're pressed in, so every part of the mod works the same either way, and what the mod says names the keys
    // or the buttons, whichever were used last.
    internal class Controls : MonoBehaviour
    {
        public enum Btn { A, B, X, Y, LB, RB, LT, RT, View, Menu, LS, RS, Up, Down, Left, Right }

        public static bool UsingPad { get; private set; }
        public static bool Connected { get; private set; }
        public static Vector2 Stick { get { Poll(); return _stick; } }

        private static int _now, _before;   // a bit for each Btn
        private static Vector2 _stick;
        private static readonly HashSet<KeyCode> Virtual = new HashSet<KeyCode>();
        private static bool _vShift;
        private static float _repeatAt;
        private static int _repeatDir;

        private static bool Has(Btn b, int bits) { return (bits & (1 << (int)b)) != 0; }
        private static bool Pressed(Btn b) { return Has(b, _now) && !Has(b, _before); }
        private static void Set(ref int bits, Btn b, bool on) { if (on) bits |= 1 << (int)b; }

        public static bool VirtualDown(KeyCode k) { Poll(); return Virtual.Contains(k); }
        public static bool VirtualShift { get { Poll(); return _vShift; } }

        private void Update() { Poll(); }

        // Read once a frame, by whichever part of the mod asks first, so the order the parts run in doesn't matter.
        private static int _polled = -1;
        private static bool _stickOut, _seen;
        private static void Poll()
        {
            if (_polled == Time.frameCount) return;
            _polled = Time.frameCount;
            try
            {
                _before = _now;
                Read(out _now, out _stick);
                if (!_seen) _before = _now;   // what is held while it's being plugged in isn't a press
                bool stickOut = _stick.sqrMagnitude > 0.25f;
                if (_seen && ((_now & ~_before) != 0 || (stickOut && !_stickOut))) UsingPad = true;
                else if (In.KeyboardUsed()) UsingPad = false;
                _stickOut = stickOut; _seen = Connected;
                if (!Connected) UsingPad = false;
                MakeVirtual();
            }
            catch (Exception e) { Plugin.Log.LogError("Controls: " + e); }
        }

        // ---- The devices ----

        [StructLayout(LayoutKind.Sequential)]
        internal struct XState { public uint Packet; public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }
        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")] private static extern int XGet14(int user, out XState s);
        [DllImport("xinput9_1_0.dll", EntryPoint = "XInputGetState")] private static extern int XGet91(int user, out XState s);

        [StructLayout(LayoutKind.Sequential)]
        internal struct JoyInfo { public int Size, Flags, X, Y, Z, R, U, V, Buttons, ButtonNumber, Pov, Reserved1, Reserved2; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct JoyCaps
        {
            public ushort Maker, Product;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
            public int XMin, XMax, YMin, YMax, ZMin, ZMax, NumButtons, PeriodMin, PeriodMax, RMin, RMax, UMin, UMax, VMin, VMax, Caps, MaxAxes, NumAxes, MaxButtons;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string RegKey;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string OemVxd;
        }
        [DllImport("winmm.dll")] private static extern int joyGetPosEx(int id, ref JoyInfo i);
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)] private static extern int joyGetDevCapsW(IntPtr id, out JoyCaps c, int size);

        private static bool _old14;
        private static int _xUser = -1, _joy = -1;
        private static bool _sonyJoy;           // a PlayStation controller read as it is
        private static float _scanAt;
        private static string _kind = "";

        private static bool XRead(int user, out XState s)
        {
            if (!_old14) { try { return XGet14(user, out s) == 0; } catch (Exception) { _old14 = true; } }
            try { return XGet91(user, out s) == 0; } catch (Exception) { s = default(XState); return false; }
        }

        private static bool JoyRead(int id, out JoyInfo i)
        {
            i = new JoyInfo { Size = 52, Flags = 0xFF };
            return joyGetPosEx(id, ref i) == 0;
        }

        private static void Read(out int bits, out Vector2 stick)
        {
            bits = 0; stick = Vector2.zero;
#if DEV_TOOLS
            if (Dev.Sandbox.Fake)   // tests never listen to a real controller; the pretend one gives what Windows would
            {
                Connected = Dev.FakePad.Plugged;
                if (!Connected) return;
                _sonyJoy = Dev.FakePad.Sony;
                if (_sonyJoy) FromJoy(Dev.FakePad.Joy(), out bits, out stick); else FromX(Dev.FakePad.X(), out bits, out stick);
                return;
            }
#endif
            if (!Application.isFocused) return;
            // Looking for controllers that aren't there takes time: every two seconds is enough.
            if (Time.unscaledTime >= _scanAt) { _scanAt = Time.unscaledTime + 2f; Scan(); }
            if (_xUser >= 0 && XRead(_xUser, out XState s)) { FromX(s, out bits, out stick); return; }
            if (_joy >= 0 && JoyRead(_joy, out JoyInfo j)) { FromJoy(j, out bits, out stick); return; }
            if (_xUser >= 0 || _joy >= 0) { _xUser = _joy = -1; Connected = false; _scanAt = 0; }
        }

        private static void Scan()
        {
            // The one in use stays in use, unless another one has just been pressed.
            int x = _xUser >= 0 && XRead(_xUser, out _) ? _xUser : -1;
            for (int i = 0; i < 4; i++) if (i != x && XRead(i, out XState s) && (x < 0 || s.Buttons != 0)) x = i;
            int j = -1; bool sony = false;
            for (int i = 0; i < 16; i++)
            {
                if (joyGetDevCapsW((IntPtr)i, out JoyCaps c, Marshal.SizeOf(typeof(JoyCaps))) != 0 || c.Maker != 0x054C || !JoyRead(i, out _)) continue;
                sony = true;
                if (j < 0 && c.NumButtons >= 13) j = i;
            }
            _xUser = x; _joy = x >= 0 ? -1 : j; _sonyJoy = sony;
            Connected = x >= 0 || _joy >= 0;
            string kind = x >= 0 ? "XInput " + x + (sony ? ", PlayStation" : "") : _joy >= 0 ? "PlayStation, joystick " + _joy : "none";
            if (kind != _kind) { _kind = kind; Plugin.Log.LogInfo("Controller: " + kind); }
        }

        internal static void FromX(XState s, out int bits, out Vector2 stick)
        {
            bits = 0; int b = s.Buttons;
            Set(ref bits, Btn.Up, (b & 1) != 0); Set(ref bits, Btn.Down, (b & 2) != 0); Set(ref bits, Btn.Left, (b & 4) != 0); Set(ref bits, Btn.Right, (b & 8) != 0);
            Set(ref bits, Btn.Menu, (b & 0x10) != 0); Set(ref bits, Btn.View, (b & 0x20) != 0); Set(ref bits, Btn.LS, (b & 0x40) != 0); Set(ref bits, Btn.RS, (b & 0x80) != 0);
            Set(ref bits, Btn.LB, (b & 0x100) != 0); Set(ref bits, Btn.RB, (b & 0x200) != 0);
            Set(ref bits, Btn.A, (b & 0x1000) != 0); Set(ref bits, Btn.B, (b & 0x2000) != 0); Set(ref bits, Btn.X, (b & 0x4000) != 0); Set(ref bits, Btn.Y, (b & 0x8000) != 0);
            Set(ref bits, Btn.LT, s.LT > 100); Set(ref bits, Btn.RT, s.RT > 100);
            stick = Dead(new Vector2(s.LX / 32767f, s.LY / 32767f));
        }

        // Square, Cross, Circle, Triangle, L1, R1, L2, R2, Create, Options, L3, R3; the d-pad as an angle.
        internal static void FromJoy(JoyInfo i, out int bits, out Vector2 stick)
        {
            bits = 0; int b = i.Buttons;
            Btn[] order = { Btn.X, Btn.A, Btn.B, Btn.Y, Btn.LB, Btn.RB, Btn.LT, Btn.RT, Btn.View, Btn.Menu, Btn.LS, Btn.RS };
            for (int n = 0; n < order.Length; n++) Set(ref bits, order[n], (b & (1 << n)) != 0);
            int p = i.Pov;
            if (p >= 0 && p < 36000)
            {
                Set(ref bits, Btn.Up, p > 31500 || p < 4500); Set(ref bits, Btn.Right, p >= 4500 && p <= 13500);
                Set(ref bits, Btn.Down, p > 13500 && p < 22500); Set(ref bits, Btn.Left, p >= 22500 && p <= 31500);
            }
            stick = Dead(new Vector2(i.X / 32767.5f - 1f, 1f - i.Y / 32767.5f));
        }

        // A stick at rest is never quite in the middle.
        private static Vector2 Dead(Vector2 v)
        {
            float m = v.magnitude;
            return m < 0.25f ? Vector2.zero : v / m * Mathf.Clamp01((m - 0.25f) / 0.65f);
        }

        // ---- Buttons to keys ----

        private static bool _letGo;
        private static void MakeVirtual()
        {
            Virtual.Clear(); _vShift = Has(Btn.LT, _now);
            if (Pressed(Btn.A)) Virtual.Add(KeyCode.Return);
            if (Pressed(Btn.B)) Virtual.Add(KeyCode.Backspace);
            if (Pressed(Btn.View)) Virtual.Add(KeyCode.M);
            if (Pressed(Btn.Menu)) Virtual.Add(KeyCode.Escape);
            if (Pressed(Btn.X)) Virtual.Add(KeyCode.K);
            if (Pressed(Btn.Y)) Virtual.Add(KeyCode.G);
            if (Pressed(Btn.LB)) Virtual.Add(KeyCode.R);
            if (Pressed(Btn.RB)) Virtual.Add(KeyCode.I);
            if (Pressed(Btn.RT)) Virtual.Add(KeyCode.V);
            if (Pressed(Btn.LS)) Virtual.Add(KeyCode.H);
            if (Pressed(Btn.RS)) Virtual.Add(KeyCode.L);
            if (!SettingsMenu.Open && !Menus.Open)
            {
                _repeatDir = 0; _letGo = true;
                if (Pressed(Btn.Down)) Virtual.Add(KeyCode.PageDown);
                if (Pressed(Btn.Up)) Virtual.Add(KeyCode.PageUp);
                if (Pressed(Btn.Right)) Virtual.Add(KeyCode.RightBracket);
                if (Pressed(Btn.Left)) Virtual.Add(KeyCode.LeftBracket);
                return;
            }
            // Lists: the d-pad or the stick. Up and down repeat while held; so do left and right, for volume.
            int dir = Has(Btn.Up, _now) || _stick.y > 0.6f ? 1 : Has(Btn.Down, _now) || _stick.y < -0.6f ? 2 : Has(Btn.Left, _now) || _stick.x < -0.6f ? 3 : Has(Btn.Right, _now) || _stick.x > 0.6f ? 4 : 0;
            // Still pushed from walking when the list opened: that isn't a move in the list.
            if (_letGo) { if (dir != 0) return; _letGo = false; }
            if (dir != 0 && (dir != _repeatDir || Time.unscaledTime > _repeatAt))
            {
                _repeatAt = Time.unscaledTime + (dir != _repeatDir ? 0.5f : 0.2f);
                Virtual.Add(dir == 1 ? KeyCode.UpArrow : dir == 2 ? KeyCode.DownArrow : dir == 3 ? KeyCode.LeftArrow : KeyCode.RightArrow);
            }
            _repeatDir = dir;
        }

        // ---- Names ----

        public static bool Sony => Settings.PadNames.Index == 2 || (Settings.PadNames.Index == 0 && _sonyJoy);

        public static string Name(Btn b)
        {
            if (Sony)
                switch (b)
                {
                    case Btn.A: return "Cross"; case Btn.B: return "Circle"; case Btn.X: return "Square"; case Btn.Y: return "Triangle";
                    case Btn.LB: return "L1"; case Btn.RB: return "R1"; case Btn.LT: return "L2"; case Btn.RT: return "R2";
                    case Btn.View: return "Create or Share"; case Btn.Menu: return "Options"; case Btn.LS: return "L3"; case Btn.RS: return "R3";
                }
            switch (b) { case Btn.LS: return "Left stick click"; case Btn.RS: return "Right stick click"; default: return b.ToString(); }
        }

        // Fills in {pick}, {list} and the rest with the keys or the buttons in use.
        public static string F(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text;
            bool p = UsingPad;
            return text
                .Replace("{pick}", p ? Name(Btn.A) : "Space")
                .Replace("{back}", p ? Name(Btn.B) : "Escape")
                .Replace("{walk}", p ? "the left stick" : "the arrow keys or W, A, S and D")
                .Replace("{choose}", p ? "The d-pad moves" : "The arrow keys move")
                .Replace("{list}", p ? "D-pad down" : Settings.Laptop ? "Apostrophe" : "Page Down")
                .Replace("{guide}", p ? Name(Btn.Y) : "g")
                .Replace("{help}", p ? Name(Btn.LS) : "h")
                .Replace("{settings}", p ? Name(Btn.View) : "m");
        }

        public static string Help()
        {
            var s = new StringBuilder();
            if (UsingPad)
                s.Append("Controller. Left stick: walk. " + Texts.Turning).Append(Name(Btn.A)).Append(": pick up, or choose. ").Append(Name(Btn.B)).Append(": back, or stop the guide. ")
                 .Append("D-pad down and up: what's around you, next and previous. D-pad right and left: change the group. ")
                 .Append(Name(Btn.Y)).Append(": guide to it, on or off. ").Append(AutoWalkHelp(Name(Btn.LT) + " plus " + Name(Btn.Y)))
                 .Append(Name(Btn.X)).Append(": describe it. ").Append(Name(Btn.RS)).Append(": describe where you are. ")
                 .Append(Name(Btn.RT)).Append(": where am I. ").Append(Name(Btn.RB)).Append(": what's left to do. ").Append(Name(Btn.LB)).Append(": repeat. ")
                 .Append(Name(Btn.Menu)).Append(": the game's menu, with volume and quit. ").Append(Name(Btn.View)).Append(": mod settings and sound glossary. ").Append(Name(Btn.LS)).Append(": this help.");
            else
                s.Append("Keys. Arrows, or W, A, S and D: walk. " + Texts.Turning + "Space or Enter: pick up, or choose. Backspace: back, or stop the guide. ")
                 .Append(Settings.Laptop ? "Apostrophe and semicolon: what's around you, next and previous. Right and left bracket: change the group. " : "Page Down and Page Up: what's around you, next and previous. End and Home: change the group. ")
                 .Append("g: guide to it, on or off. ").Append(AutoWalkHelp("Shift g"))
                 .Append("k: describe it. l: describe where you are. v: where am I. i: what's left to do. r: repeat. ")
                 .Append("Escape: the game's menu, with volume and quit. m: mod settings and sound glossary. h: this help.");
            return s.ToString();
        }

        private static string AutoWalkHelp(string how) { return how + ": walk there by itself, or stop. "; }
    }
}
