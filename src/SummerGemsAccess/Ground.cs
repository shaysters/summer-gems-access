using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SummerGemsAccess
{
    // Where the player can walk, found by trying the ground in small squares outward from where they stand, with the
    // same checks as the game: a floor that isn't too steep, and room for the body. It's worked out once for each beach.
    internal static class Ground
    {
        public const float Step = 0.5f;
        private const float Radius = 0.42f, Tall = 1.9f;
        private const int Floor = 311;   // the layers the game itself walks on

        private struct Cell { public float Y; public int Room; public bool Bad; }   // Room: squares to the nearest edge or obstacle, up to 5
        private static readonly Dictionary<Vector2Int, Cell> Cells = new Dictionary<Vector2Int, Cell>();
        private static readonly Collider[] Hits = new Collider[24];
        public static bool Ready { get; private set; }
        public static int Count => Cells.Count;
        public static IEnumerable<Vector3> All { get { foreach (var c in Cells) yield return At(c.Key); } }

        private static Vector2Int Key(Vector3 p) { return new Vector2Int(Mathf.RoundToInt(p.x / Step), Mathf.RoundToInt(p.z / Step)); }
        private static Vector3 At(Vector2Int k) { return new Vector3(k.x * Step, Cells[k].Y, k.y * Step); }

        public static void Clear() { Cells.Clear(); Ready = false; }

        // A few hundred squares a frame.
        public static IEnumerator Measure(Vector3 feet)
        {
            Clear();
            var open = new Queue<Vector2Int>(); Vector2Int first = Key(feet);
            for (int r = 0; r < 4 && open.Count == 0; r++)
                for (int x = -r; x <= r; x++) for (int z = -r; z <= r; z++)
                    if (open.Count == 0 && Try(first + new Vector2Int(x, z), feet.y, out Cell c)) { Cells[first + new Vector2Int(x, z)] = c; open.Enqueue(first + new Vector2Int(x, z)); }
            int done = 0;
            while (open.Count > 0 && Cells.Count < 40000)
            {
                Vector2Int at = open.Dequeue(); float y = Cells[at].Y;
                foreach (Vector2Int d in Four)
                    if (!Cells.ContainsKey(at + d) && Try(at + d, y, out Cell c)) { Cells[at + d] = c; open.Enqueue(at + d); }
                if (++done % 250 == 0) { yield return null; if (World.Player == null) yield break; }
            }
            Rooms(); Ready = true;
            // A house behind the edge of the beach is reached when its wall is as close as it gets.
            Vector3[] spots = All.ToArray();
            foreach (Target t in World.Targets) if (t.Group == Group.Places && spots.Length > 0) { t.Gap = spots.Min(v => World.Flat(t.SideFrom(v) - v).magnitude); t.Near = Mathf.Max(t.Near, t.Gap + 2f); }
            Plugin.Log.LogInfo("Ground: " + Cells.Count + " squares.");
        }

        private static void Rooms()
        {
            var edge = new Queue<Vector2Int>(); var room = new Dictionary<Vector2Int, int>();
            foreach (Vector2Int k in Cells.Keys) if (Four.Any(d => !Cells.ContainsKey(k + d))) { room[k] = 1; edge.Enqueue(k); }
            while (edge.Count > 0)
            {
                Vector2Int k = edge.Dequeue(); if (room[k] == 5) continue;
                foreach (Vector2Int d in Four) if (Cells.ContainsKey(k + d) && !room.ContainsKey(k + d)) { room[k + d] = room[k] + 1; edge.Enqueue(k + d); }
            }
            foreach (Vector2Int k in Cells.Keys.ToArray()) { Cell c = Cells[k]; c.Room = room.TryGetValue(k, out int r) ? r : 5; Cells[k] = c; }
        }

        private static readonly Vector2Int[] Four = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        private static bool Try(Vector2Int k, float fromY, out Cell cell)
        {
            cell = default(Cell);
            var top = new Vector3(k.x * Step, fromY + 1.3f, k.y * Step);
            if (!Physics.Raycast(top, Vector3.down, out RaycastHit hit, 2.6f, Floor, QueryTriggerInteraction.Ignore)) return false;
            if (Vector3.Angle(hit.normal, Vector3.up) > 42f || Mathf.Abs(hit.point.y - fromY) > 0.5f) return false;
            if (Blocked(hit.point, Radius)) return false;
            cell.Y = hit.point.y;
            return true;
        }

        private static bool Blocked(Vector3 floor, float r)
        {
            int n = Physics.OverlapCapsuleNonAlloc(floor + Vector3.up * (r + 0.25f), floor + Vector3.up * Mathf.Max(r + 0.3f, Tall - r), r, Hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Solid(Hits[i])) return true;
            return false;
        }

        // The player and the gems aren't in the way; the terrain is judged by its slope.
        public static bool Solid(Collider c) { return !(c is TerrainCollider) && !c.isTrigger && c.GetComponentInParent<Player>() == null && c.GetComponentInParent<Gem>() == null; }

        // Something was in the way after all: those squares are used only when there's no other way.
        public static void Avoid(Vector3 spot)
        {
            foreach (Vector2Int k in Cells.Keys.Where(k => World.Flat(new Vector3(k.x * Step, 0, k.y * Step) - spot).magnitude < 0.6f).ToArray()) { Cell c = Cells[k]; c.Bad = true; Cells[k] = c; }
        }

        // How far the body really gets from here in one direction, up to 2 metres, whatever the squares say.
        public static float Free(Vector3 feet, Vector3 way)
        {
            float d = 2f; const float r = 0.35f;
            foreach (RaycastHit h in Physics.CapsuleCastAll(feet + Vector3.up * (r + 0.4f), feet + Vector3.up * (Tall - r), r, way, d, ~0, QueryTriggerInteraction.Ignore)) if (Solid(h.collider)) d = Mathf.Min(d, h.distance);
            return d;
        }

        // A new trip starts afresh: what was in the way on the last one may only have been a bad angle.
        public static void Forgive() { foreach (Vector2Int k in Cells.Keys.Where(k => Cells[k].Bad).ToArray()) { Cell c = Cells[k]; c.Bad = false; Cells[k] = c; } }

        // The nearest square to walk to, for a place that may be in the sea or inside a house. Tight squares only if there's nothing else close.
        public static Vector3? Nearest(Vector3 to, float at = 0f)
        {
            float best = float.MaxValue; Vector3? found = null;
            foreach (var c in Cells)
            {
                var p = new Vector3(c.Key.x * Step, c.Value.Y, c.Key.y * Step);
                float d = Mathf.Abs(World.Flat(p - to).magnitude - at) + (c.Value.Room < 2 ? 1f : 0f);
                if (d < best) { best = d; found = p; }
            }
            return found;
        }

        public static List<Vector3> Route(Vector3 from, Vector3 to, Vector3 going = default(Vector3))
        {
            going = World.Flat(going).normalized;   // walking already: a way that begins by turning round must be clearly shorter
            Vector3? a = Nearest(from), b = Nearest(to);
            if (!a.HasValue || !b.HasValue) return null;
            Vector2Int start = Key(a.Value), goal = Key(b.Value);
            var cost = new Dictionary<Vector2Int, float> { { start, 0f } }; var came = new Dictionary<Vector2Int, Vector2Int>();
            var open = new SortedDictionary<float, Queue<Vector2Int>>(); Push(open, 0f, start); var closed = new HashSet<Vector2Int>();
            while (open.Count > 0)
            {
                Vector2Int at = Pop(open);
                if (at == goal) break;
                if (!closed.Add(at)) continue;
                for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
                {
                    if (x == 0 && z == 0) continue;
                    var n = new Vector2Int(at.x + x, at.y + z);
                    if (closed.Contains(n) || !Cells.TryGetValue(n, out Cell c)) continue;
                    if (x != 0 && z != 0 && (!Cells.ContainsKey(new Vector2Int(at.x + x, at.y)) || !Cells.ContainsKey(new Vector2Int(at.x, at.y + z)))) continue;
                    float g = cost[at] + (x != 0 && z != 0 ? 1.414f : 1f) * (1f + 0.7f * (5 - c.Room) + (c.Bad ? 25f : 0f));
                    var off = new Vector3(n.x - start.x, 0, n.y - start.y);
                    if (off.sqrMagnitude < 36f && Vector3.Dot(off, going) < 0f) g += 4f;
                    if (cost.TryGetValue(n, out float old) && old <= g) continue;
                    cost[n] = g; came[n] = at; Push(open, g + (goal - n).magnitude, n);
                }
            }
            if (goal != start && !came.ContainsKey(goal)) return null;
            var path = new List<Vector3>(); for (Vector2Int k = goal; ; k = came[k]) { path.Add(At(k)); if (k == start) break; }
            path.Reverse();
            return Straighten(path);
        }

        // Keeps only the corners.
        private static List<Vector3> Straighten(List<Vector3> path)
        {
            var r = new List<Vector3> { path[0] }; int at = 0;
            while (at < path.Count - 1)
            {
                int next = at + 1;
                for (int i = path.Count - 1; i > at + 1; i--) if (Clear(path[at], path[i], path.Skip(at).Take(i - at + 1).Min(p => Cells[Key(p)].Room))) { next = i; break; }
                r.Add(path[next]); at = next;
            }
            return r;
        }

        // Can this line be walked, keeping as far from everything as "room"?
        public static bool Clear(Vector3 a, Vector3 b, int room = 2)
        {
            float d = World.Flat(b - a).magnitude;
            for (float t = 0; t <= d; t += 0.2f)
            {
                if (!Cells.TryGetValue(Key(Vector3.Lerp(a, b, d < 0.01f ? 0 : t / d)), out Cell c) || c.Bad) return false;
                if (c.Room < Mathf.Min(room, 3) && t > 1f && d - t > 1f) return false;
            }
            return true;
        }

        private static void Push(SortedDictionary<float, Queue<Vector2Int>> q, float k, Vector2Int v) { if (!q.TryGetValue(k, out Queue<Vector2Int> l)) q[k] = l = new Queue<Vector2Int>(); l.Enqueue(v); }
        private static Vector2Int Pop(SortedDictionary<float, Queue<Vector2Int>> q)
        {
            var e = q.GetEnumerator(); e.MoveNext(); KeyValuePair<float, Queue<Vector2Int>> f = e.Current; e.Dispose();
            Vector2Int v = f.Value.Dequeue(); if (f.Value.Count == 0) q.Remove(f.Key); return v;
        }
    }
}
