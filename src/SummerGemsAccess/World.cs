using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SummerGemsAccess
{
    internal enum Group { Gems, People, Places, Distance }

    // Something the scanner can name and the guide can lead to.
    internal class Target
    {
        public string Name, Look;
        public Group Group;
        public Gem Gem;                  // null for people and places
        public Vector3 At;
        public float Near = 3f;          // how close to its side counts as being there
        public float Gap;                // how close to its side the beach goes
        // The game stops the player with an unseen wall, metres before some houses. What's between is open sand.
        public bool Beyond => Group == Group.Places && Gap > 1.8f;
        public bool Many => Name.EndsWith("houses");

        // A gem that was put away is destroyed, and then counts as null too, so the group decides.
        public bool Alive => Group != Group.Gems || (Gem != null && Gem.gameObject.activeInHierarchy);
        public Vector3 Position => Gem != null ? Gem.transform.position : At;

        // The part of it nearest to the player: a house is measured to its wall, not to its middle.
        public Collider[] Walls = { };
        public Vector3 Side => SideFrom(World.Me);
        public Vector3 SideFrom(Vector3 me)
        {
            Vector3 best = Position; float d = float.MaxValue;
            foreach (Collider c in Walls)
            {
                Bounds b; if (c is MeshCollider m && m.sharedMesh != null) b = m.sharedMesh.bounds; else if (c is BoxCollider x) b = new Bounds(x.center, x.size); else continue;
                Vector3 p = c.transform.TransformPoint(b.ClosestPoint(c.transform.InverseTransformPoint(me))); float n = World.Flat(p - me).magnitude;
                if (n < d) { d = n; best = p; }
            }
            return best;
        }
    }

    // The beach: where the player is, what's on it, and how directions are said.
    internal static class World
    {
        public static Player Player { get; private set; }
        public static readonly List<Gem> Gems = new List<Gem>();
        public static readonly List<Target> Targets = new List<Target>();
        public static float Since { get; private set; }    // seconds since this scene began, standing still while paused
        public static string Scene { get; private set; } = "";
        private static int _handle = -1;

        public static int Day => Scene.StartsWith("Day0") ? Scene[4] - '0' : Scene.StartsWith("cutsceneDay") ? Scene[11] - '0' : 0;

        public static bool OnBeach => Player != null && Player.gameObject.activeInHierarchy;
        public static bool Walking => OnBeach && !EscapeMenu.gamePaused && !SettingsMenu.Open && !Menus.Open;
        public static Vector3 Me => Player.transform.position;
        public static Vector3 Feet => Me + Vector3.down * 1.5f;
        // The way the view faces: forward on the keys or the stick walks this way.
        public static float Yaw => Player.Input.cameraHolder.eulerAngles.y;

        // Called every frame, first of all. True when a new scene has begun.
        public static bool Update()
        {
            Since += Time.deltaTime;
            Scene s = SceneManager.GetActiveScene();
            if (s.handle == _handle) return false;
            _handle = s.handle; Scene = s.name; Since = 0f;
            Player = null; Gems.Clear(); Targets.Clear();
            if (Object.FindObjectOfType<GemSpawner>() != null) Player = Object.FindObjectOfType<Player>();
            return true;
        }

        // The gems are laid out in the scene's first frame, so this runs a little later.
        public static void Fill()
        {
            Targets.Clear(); Gems.Clear();
            foreach (Gem g in Object.FindObjectsOfType<Gem>())
            {
                Gems.Add(g); string model = Model(g);
                Targets.Add(new Target { Name = Texts.GemName(model), Look = Texts.GemLook(model), Group = Group.Gems, Gem = g });
            }
            foreach (Animator a in Object.FindObjectsOfType<Animator>())
                if (a.name == "FrogCharacter" && !a.transform.IsChildOf(Player.transform)) Targets.Add(new Target { Name = "Leo", Look = Texts.Leo, Group = Group.People, At = a.transform.position, Near = 6f });
            Place("wreck of a wooden boat", "SkeletonBoat", 41f, 0.5f, 0.8f, 3f, "The remains of a wooden rowing boat, dark brown, about ten metres long. Only the ribs, the rim and a few planks are left, so you can see right through it. Red oars lean and lie at its side.");
            Place("low rock at the water's edge", null, 24.5f, 0.8f, -18.5f, 5f, "A low, smooth grey rock, half in the sand and half in the water.");
            Place("red house with an arched door", "Village/House7 (4)", 54f, 3f, 27f, 3f, "A red two-storey house with green shutters, a lamp on the wall and an arched green door. Plants in orange pots stand beside it.");
            Place("yellow house", "Village/House6 (1)", 62f, 3f, 12.6f, 3f, "A square yellow house, two storeys high, with green shutters and a dark roof.");
            Place("turquoise house", "Village/House1 (3)", 62f, 3f, -8f, 3f, "A wide turquoise house with a sloping roof, green shutters and a door under a little roof.");
            Place("tall red and yellow houses", "Village/HouseCombo (1)", 51f, 3f, -20f, 3f, "Two houses built together, a tall red one and a narrower yellow one, with an arched green door and street lamps on the wall.");
            Place("purple house", "Village/House5 (1)", 37f, 3f, -35f, 3f, "A narrow purple house, taller than its neighbours. Beside it washing hangs on lines over a big grey rock.");
            Place("green house", "Village/House5", 25f, 2f, 36f, 3f, "A narrow green house, three storeys high, with a lamp and an arched door, and potted plants on both sides of it.");
            Far("lighthouse", -31.6f, 14f, -41.9f, "A tall lighthouse, striped blue and white, at the end of a line of dark rocks on the far side of the bay.");
            Far("motor boat on the water", 12.5f, 0.3f, 12.1f, "A small orange-brown boat with a white rim and a black motor, floating by itself close to the shore.");
            Far("boats at the far shore", -25f, 1f, 30f, "Small boats lie on the water, and behind them more are drawn up on the sand under covers.");
        }

        private static void Place(string name, string thing, float x, float y, float z, float near, string look)
        {
            GameObject o = thing == null ? null : GameObject.Find("World/" + thing);
            Targets.Add(new Target { Walls = o == null ? new Collider[0] : o.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).ToArray(), Name = name, Look = look, Group = Group.Places, At = new Vector3(x, y, z), Near = near });
        }
        private static void Far(string name, float x, float y, float z, string look) { Targets.Add(new Target { Name = name, Look = look, Group = Group.Distance, At = new Vector3(x, y, z) }); }

        public static string Model(Gem g) { GemVisuals v = g.GetComponentInChildren<GemVisuals>(true); return v != null ? v.name : ""; }

        // ---- Directions ----

        public static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        public static float Distance(Vector3 to) { return Flat(to - Me).magnitude; }
        // Degrees to the right of forward, -180 to 180.
        public static float Bearing(Vector3 to) { return Mathf.DeltaAngle(Yaw, Heading(to - Me)); }
        public static float Heading(Vector3 v) { return Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; }

        public static string Metres(float m) { int n = Mathf.Max(1, Mathf.RoundToInt(m)); return n == 1 ? "1 metre" : n + " metres"; }

        private static readonly string[] Words = { "ahead", "ahead and to the right", "to the right", "behind and to the right", "behind you", "behind and to the left", "to the left", "ahead and to the left" };
        private static readonly string[] Compass = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };
        public static int Eighth(float bearing) { return Mathf.RoundToInt(Mathf.Repeat(bearing, 360f) / 45f) % 8; }

        public static string Way(Vector3 to)
        {
            float b = Bearing(to);
            if (Settings.Directions.Index == 1) { int h = Mathf.RoundToInt(Mathf.Repeat(b, 360f) / 30f); return (h == 0 ? 12 : h) + " o'clock"; }
            return Settings.Directions.Index == 2 ? Compass[Eighth(Heading(to - Me))] : Words[Eighth(b)];
        }
        public static string Facing => Compass[Eighth(Yaw)];

        public static string Where(Target t) { Vector3 p = t.Side; float d = Distance(p); return d < 0.7f ? "right here" : Metres(d) + ", " + Way(p); }
        // Already about as near to it as the beach goes.
        public static bool Nearest(Target t) { return t.Beyond && Distance(t.Side) < t.Gap + 2f; }
        public static int GemsLeft => Gems.Count(g => g != null && g.gameObject.activeInHierarchy);
    }
}
