using System;
using HarmonyLib;
using SummerGemsAccess.Speech;
using UnityEngine;

namespace SummerGemsAccess
{
    // Walking. The game reads W, A, S and D itself; the arrow keys and the controller's stick are added here, and
    // nothing gets through while a list is open.
    [HarmonyPatch(typeof(PlayerInput), "Update")]
    internal static class WalkInput
    {
        public static Vector2 Wanted { get; private set; }   // what the player is pushing

        private static void Postfix(ref Vector2 ___movementDirection)
        {
            if (!World.Walking) { ___movementDirection = Wanted = Vector2.zero; return; }
            Vector2 v = ___movementDirection + Controls.Stick;
            if (In.Held(KeyCode.UpArrow)) v.y += 1f;
            if (In.Held(KeyCode.DownArrow)) v.y -= 1f;
            if (In.Held(KeyCode.LeftArrow)) v.x -= 1f;
            if (In.Held(KeyCode.RightArrow)) v.x += 1f;
            v.x = Mathf.Clamp(v.x, -1f, 1f); v.y = Mathf.Clamp(v.y, -1f, 1f);
            if (Guide.Auto) { if (Guide.TakesOver(v)) Guide.TakeOver(); else v = Guide.Steer(); }
            Wanted = v;
            ___movementDirection = v;
        }
    }

    // Notices walking against something, and coming to gems and landmarks.
    internal class Walk : MonoBehaviour
    {
        private float _pushing, _saidAt; private string _said; private Vector3 _last;
        // A landmark's name that a new direction cuts off is said after that direction.
        private static string _name; private static float _named = -9f;
        public static string Cut() { bool cut = _name != null && Time.time - _named < 1.3f; string s = cut ? _name : ""; _name = null; return s; }
        public static void Keep(string what) { _named = Time.time; _name = " " + what; }
        private Target _by; private float _byAt;

        private void Update()
        {
            try
            {
                if (!World.Walking || !Ground.Ready) { _pushing = 0; if (World.OnBeach) _last = World.Me; return; }
                Bump(); Nearby();
            }
            catch (Exception e) { Plugin.Log.LogError("Walk: " + e); }
        }

        private void Bump()
        {
            Vector3 me = World.Me; float speed = Time.deltaTime > 0 ? World.Flat(me - _last).magnitude / Time.deltaTime : 0; _last = me;
            Vector2 want = WalkInput.Wanted;
            if (want.magnitude < 0.5f || Guide.Auto || speed > 2.2f * want.magnitude) { _pushing = 0; if (speed > 2.2f) _said = null; return; }
            _pushing += Time.deltaTime;
            if (_pushing < 0.3f) return;
            _pushing = -0.5f;
            if (Settings.Bumps.Index == 0) return;
            Sounds.Bump();
            string what = Against(Quaternion.Euler(0, World.Yaw, 0) * new Vector3(want.x, 0, want.y));
            if (Settings.Bumps.Index == 2 && what != null && (what != _said || Time.time - _saidAt > 6f)) { _said = what; _saidAt = Time.time; Tell.Queue(what); }
        }

        // What's in front of the body, named for the player.
        internal static string Against(Vector3 dir)
        {
            Collider best = null; float d = float.MaxValue;
            foreach (Collider c in Physics.OverlapSphere(World.Me + dir.normalized * 0.7f + Vector3.down * 0.4f, 0.6f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!Ground.Solid(c)) continue;
                float x = (World.Flat(c.bounds.ClosestPoint(World.Me) - World.Me) - dir.normalized * 0.5f).magnitude;
                if (x < d) { d = x; best = c; }
            }
            if (best == null) return null;
            string p = best.transform.parent != null ? best.transform.parent.name : "";
            if (p == "NoWalkInWater") return "The water's edge.";
            if (best.name.StartsWith("TransparentColliders")) return "The beach ends here. You can't go any further this way.";
            if (best.name.StartsWith("SkeletonBoat")) return "The wooden boat.";
            if (best.name.StartsWith("House")) return "A house.";
            if (best.name.StartsWith("rock")) return "A rock.";
            return "Something solid.";
        }

        private void Nearby()
        {
            if (!Settings.Nearby.On || World.Since < 2f) return;
            foreach (Target t in World.Targets)
                if ((t.Group == Group.People || t.Group == Group.Places) && World.Distance(t.Side) < t.Near)
                {
                    if (t != _by || Time.time - _byAt > 60f) { _by = t; _byAt = Time.time; Scanner.Met = t; if (Guide.Target != t && !(Guide.JustArrived && Guide.Reached == t)) { Sounds.Found(); Keep("Passing " + Guide.The(t) + "."); Tell.Queue(t.Name.Substring(0, 1).ToUpperInvariant() + t.Name.Substring(1) + ", " + (t.Beyond ? World.Where(t) : World.Way(t.Side)) + "."); } }
                    else _byAt = Time.time;   // said again only after being away for a while
                    return;
                }
        }
    }
}
