using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace SummerGemsAccess
{
    // The keyboard and the controller, for the mod's own keys. Test runs use pretend ones instead.
    internal static class In
    {
        public static bool Down(KeyCode k)
        {
#if DEV_TOOLS
            if (Dev.Sandbox.Fake) return Dev.FakeKeys.Down(k) || Controls.VirtualDown(k);
#endif
            return Input.GetKeyDown(k) || Controls.VirtualDown(k);
        }

        public static bool Held(KeyCode k)
        {
#if DEV_TOOLS
            if (Dev.Sandbox.Fake) return Dev.FakeKeys.Held(k);
#endif
            return Input.GetKey(k);
        }

        public static bool KeyboardUsed()
        {
#if DEV_TOOLS
            if (Dev.Sandbox.Fake) return Dev.FakeKeys.Any;
#endif
            if (!Input.anyKeyDown) return false;
            for (KeyCode k = KeyCode.Mouse0; k <= KeyCode.Mouse6; k++) if (Input.GetKeyDown(k)) return false;
            for (KeyCode k = KeyCode.JoystickButton0; k <= KeyCode.JoystickButton19; k++) if (Input.GetKeyDown(k)) return false;
            return true;
        }
    }

    // The mouse as the game sees it. A real mouse works as always. Once a key or button is used, the pointer is the mod's:
    // it rests on what the player has chosen, or away from everything, so a mouse lying still over something changes nothing.
    internal static class Pointer
    {
        private static Vector3 _at = Away, _real;
        private static int _clickOn = -1, _changed = -1;
        private static bool _mouse;
        private static Vector3 Away => new Vector3(-5000f, -5000f, 0f);

        public static void Rest(Vector3 screen) { if ((screen - _at).sqrMagnitude > 4f) _changed = Time.frameCount; screen.z = 0; _at = screen; }
        public static void Leave() { _at = Away; }
        // Presses a few frames after arriving, so the game has seen the pointer there first.
        public static void Click() { _mouse = false; _clickOn = Mathf.Max(Time.frameCount, _changed) + 3; }
        public static bool Busy => _clickOn >= Time.frameCount;

        // Called once a frame, before the rest of the mod.
        public static void Update()
        {
            Vector3 now = MouseAt;
            if ((now - _real).sqrMagnitude > 100f || MouseDown(0)) { if (_real != Vector3.zero) _mouse = true; _real = now; }
            else if (In.KeyboardUsed() || Controls.UsingPad) _mouse = false;
        }

        // The night letter waits for as long as the pointer is on it: a nudge of the mouse doesn't take it away, only a click does.
        public static bool Stay;

        // These three stand in for Unity's own in the game's code.
        // While the mod's own click is on its way, a nudge of the mouse can't carry it off to something else.
        public static Vector3 Position() { return _mouse && !Busy && !(Stay && !MouseHeld(0)) ? MouseAt : _at; }
        public static bool Down(int button) { return Real && !Busy && MouseDown(button) || button == 0 && Time.frameCount == _clickOn; }
        public static bool Held(int button) { return Real && !Busy && MouseHeld(button) || button == 0 && Time.frameCount == _clickOn; }
        // The game's Escape key: also the controller's menu button, and never while the mod's settings are open.
        public static bool KeyDown(KeyCode k) { return !SettingsMenu.HoldsKeys && !Busy && In.Down(k); }   // pausing would swallow a click that's on its way

        private static bool Real => !SettingsMenu.HoldsKeys;

#if DEV_TOOLS
        private static Vector3 MouseAt => Dev.Sandbox.Fake ? Dev.FakeMouse.At : Input.mousePosition;
        private static bool MouseDown(int b) { return Dev.Sandbox.Fake ? Dev.FakeMouse.Down(b) : Input.GetMouseButtonDown(b); }
        private static bool MouseHeld(int b) { return Dev.Sandbox.Fake ? Dev.FakeMouse.Held(b) : Input.GetMouseButton(b); }
#else
        private static Vector3 MouseAt => Input.mousePosition;
        private static bool MouseDown(int b) { return Input.GetMouseButtonDown(b); }
        private static bool MouseHeld(int b) { return Input.GetMouseButton(b); }
#endif
    }

    // Puts Pointer in the place of Unity's mouse wherever the game reads it to choose something.
    [HarmonyPatch]
    internal static class PointerPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (System.Type t in new[] { typeof(GemSelection), typeof(GiveLetter), typeof(LetterEventSystem), typeof(LetterOptionButton), typeof(DoneWriting), typeof(EscapeMenu) })
                foreach (MethodInfo m in AccessTools.GetDeclaredMethods(t))
                    if (m.Name == "Update" || m.Name == "MouseOver" || m.Name.Contains("ProcessGemInput")) yield return m;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
        {
            foreach (CodeInstruction c in code)
            {
                if (c.opcode == OpCodes.Call && c.operand is MethodInfo m && m.DeclaringType == typeof(Input))
                    switch (m.Name)
                    {
                        case "get_mousePosition": c.operand = AccessTools.Method(typeof(Pointer), "Position"); break;
                        case "GetMouseButtonDown": c.operand = AccessTools.Method(typeof(Pointer), "Down"); break;
                        case "GetMouseButton": c.operand = AccessTools.Method(typeof(Pointer), "Held"); break;
                        case "GetKeyDown": c.operand = AccessTools.Method(typeof(Pointer), "KeyDown"); break;
                    }
                yield return c;
            }
        }
    }
}
