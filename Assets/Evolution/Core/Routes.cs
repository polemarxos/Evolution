using System;
using System.Collections.Generic;

namespace Evolution.Core
{
    public partial class Simulation
    {
        // ================================================================ finding the way
        // People walk straight at what they want. When water is in the way (a bay, a lake, an inlet) they work out a
        // way round once: a search over the land in 8 m cells, the way a person who knows the country would go,
        // wading across shallows only when going round is much longer. Deep sea is never crossed on foot.

        struct Route { public Vec2 target; public List<Vec2> points; public int index; public long made; }
        [NonSerialized] readonly Dictionary<int, Route> routes = new Dictionary<int, Route>();

        [NonSerialized] float[] rCost; [NonSerialized] int[] rFrom, rStamp; [NonSerialized] int rGen;
        [NonSerialized] int[] heapItem; [NonSerialized] float[] heapKey; [NonSerialized] int heapN;

        static int CellOf(Vec2 p) { int x = (int)MathUtil.Clamp(p.x / World.Cell, 0, World.Grid - 1), y = (int)MathUtil.Clamp(p.y / World.Cell, 0, World.Grid - 1); return y * World.Grid + x; }
        static Vec2 CellCentre(int c) => new Vec2((c % World.Grid + 0.5f) * World.Cell, (c / World.Grid + 0.5f) * World.Cell);

        // Pieces of land: cells joined by land or wadeable shallows, cut apart by deep water. People on foot stay on
        // their piece; only a boat crosses to another.
        [NonSerialized] int[] landId;
        public int LandOf(Vec2 p)
        {
            if (landId == null) LabelLand();
            return landId[CellOf(p)];
        }

        void LabelLand()
        {
            int n = World.Grid * World.Grid;
            landId = new int[n];
            for (int i = 0; i < n; i++) landId[i] = -2;
            var stack = new Stack<int>();
            int next = 0;
            for (int i = 0; i < n; i++)
            {
                if (landId[i] != -2) continue;
                if (StepCost(i) < 0) { landId[i] = -1; continue; }
                landId[i] = next;
                stack.Push(i);
                while (stack.Count > 0)
                {
                    int c = stack.Pop();
                    int cx = c % World.Grid, cy = c / World.Grid;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = cx + dx, ny = cy + dy;
                            if (nx < 0 || ny < 0 || nx >= World.Grid || ny >= World.Grid) continue;
                            int nc = ny * World.Grid + nx;
                            if (landId[nc] != -2) continue;
                            if (StepCost(nc) < 0) { landId[nc] = -1; continue; }
                            landId[nc] = next;
                            stack.Push(nc);
                        }
                }
                next++;
            }
        }

        float StepCost(int c)
        {
            switch (world.biome[c % World.Grid, c / World.Grid])
            {
                case Biome.DeepSea: return -1f;
                case Biome.Sea: return 6f;        // wading through the shallows
                case Biome.Pond: return 5f;
                case Biome.Mountain: return 2.2f;
                case Biome.Hills: return 1.3f;
                default: return 1f;
            }
        }

        void HeapPush(int item, float key)
        {
            int i = heapN++;
            if (i >= heapItem.Length) { Array.Resize(ref heapItem, heapItem.Length * 2); Array.Resize(ref heapKey, heapKey.Length * 2); }
            while (i > 0) { int pa = (i - 1) >> 1; if (heapKey[pa] <= key) break; heapItem[i] = heapItem[pa]; heapKey[i] = heapKey[pa]; i = pa; }
            heapItem[i] = item; heapKey[i] = key;
        }

        int HeapPop()
        {
            int top = heapItem[0];
            int last = heapItem[--heapN]; float lk = heapKey[heapN];
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1; if (l >= heapN) break;
                int r = l + 1, m = r < heapN && heapKey[r] < heapKey[l] ? r : l;
                if (heapKey[m] >= lk) break;
                heapItem[i] = heapItem[m]; heapKey[i] = heapKey[m]; i = m;
            }
            heapItem[i] = last; heapKey[i] = lk;
            return top;
        }

        /// <summary>A way over land from one point to another, as a list of points about every 8-30 m; null if there is none
        /// within a reasonable search (or the target is out at sea).</summary>
        public static long RouteTicks, RouteCalls, RouteCut, RouteLong;
        List<Vec2> FindRoute(Vec2 from, Vec2 to)
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); RouteCalls++;
            try { return FindRouteInner(from, to); }
            finally { RouteTicks += System.Diagnostics.Stopwatch.GetTimestamp() - t0; }
        }

        List<Vec2> FindRouteInner(Vec2 from, Vec2 to)
        {
            int n = World.Grid * World.Grid;
            if (rCost == null) { rCost = new float[n]; rFrom = new int[n]; rStamp = new int[n]; heapItem = new int[4096]; heapKey = new float[4096]; }
            rGen++;
            if (rGen == int.MaxValue) { Array.Clear(rStamp, 0, n); rGen = 1; }
            int s = CellOf(from), goal = CellOf(to);
            if (StepCost(goal) < 0) return null;
            if (landId == null) LabelLand();
            if (landId[s] >= 0 && landId[s] != landId[goal]) { RouteCut++; return null; }      // across deep water: no way on foot
            int gx = goal % World.Grid, gy = goal / World.Grid;
            heapN = 0;
            rStamp[s] = rGen; rCost[s] = 0f; rFrom[s] = -1;
            HeapPush(s, 0f);
            int expanded = 0;
            bool found = false;
            while (heapN > 0 && expanded < 90000)
            {
                int c = HeapPop();
                if (c == goal) { found = true; break; }
                expanded++;
                int cx = c % World.Grid, cy = c / World.Grid;
                float cc = rCost[c];
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = cx + dx, ny = cy + dy;
                        if (nx < 1 || ny < 1 || nx >= World.Grid - 1 || ny >= World.Grid - 1) continue;
                        int nc = ny * World.Grid + nx;
                        float sc = StepCost(nc);
                        if (sc < 0) continue;
                        float g = cc + sc * (dx != 0 && dy != 0 ? 1.4142f : 1f);
                        if (rStamp[nc] == rGen && rCost[nc] <= g) continue;
                        rStamp[nc] = rGen; rCost[nc] = g; rFrom[nc] = c;
                        float ddx = Math.Abs(nx - gx), ddy = Math.Abs(ny - gy);
                        float h = Math.Max(ddx, ddy) + 0.4142f * Math.Min(ddx, ddy);
                        HeapPush(nc, g + h * 1.6f);     // a little greedy: people pick a good way, not the very best
                    }
            }
            if (!found) { RouteLong++; return null; }
            var cells = new List<int>();
            for (int c = goal; c != -1; c = rFrom[c]) cells.Add(c);
            cells.Reverse();
            // keep a point where the way turns, and at least every fourth cell
            var pts = new List<Vec2>();
            for (int i = 1; i < cells.Count - 1; i++)
            {
                int a = cells[i - 1], b = cells[i], c2 = cells[i + 1];
                int d1 = b - a, d2 = c2 - b;
                if (d1 != d2 || i % 4 == 0) pts.Add(CellCentre(b));
            }
            pts.Add(to);
            return pts;
        }

        /// <summary>Where to head for now on the way to <paramref name="target"/>: the next point of a route worked out
        /// earlier, or the target itself.</summary>
        Vec2 RouteAim(Person p, Vec2 target)
        {
            if (!routes.TryGetValue(p.id, out var rt)) return target;
            if (Vec2.SqrDist(rt.target, target) > 900f || rt.points == null) { if (rt.points != null || world.minute - rt.made > 240) routes.Remove(p.id); return target; }
            while (rt.index < rt.points.Count - 1 && Vec2.SqrDist(p.pos, rt.points[rt.index]) < 7f * 7f) rt.index++;
            routes[p.id] = rt;
            // the last stretch (and anything close) is walked straight at the target itself
            if (rt.index >= rt.points.Count - 1 || Vec2.SqrDist(p.pos, target) < 12f * 12f) return target;
            return rt.points[rt.index];
        }

        /// <summary>Blocked by water: work out a way round (at most once every few hours per person and target).
        /// True if a route is now being followed.</summary>
        bool PlanRoute(Person p, Vec2 target)
        {
            if (Vec2.SqrDist(p.pos, target) < 40f * 40f) return false;
            if (routes.TryGetValue(p.id, out var rt) && Vec2.SqrDist(rt.target, target) <= 900f)
            {
                if (rt.points != null) return true;
                if (world.minute - rt.made < 240) return false;      // no way was found a little while ago
            }
            var pts = FindRoute(p.pos, target);
            if (DebugDeaths && p.thirst > 0.85f) Console.WriteLine($"   ROUTE {p.name} from {p.pos.x:0},{p.pos.y:0} to {target.x:0},{target.y:0}: {(pts == null ? "none" : pts.Count + " pts, first " + pts[0].x.ToString("0") + "," + pts[0].y.ToString("0"))}");
            routes[p.id] = new Route { target = target, points = pts, index = 0, made = world.minute };
            return pts != null;
        }

        bool OnRoute(Person p, Vec2 target) => routes.TryGetValue(p.id, out var rt) && rt.points != null && Vec2.SqrDist(rt.target, target) <= 900f;
    }
}
