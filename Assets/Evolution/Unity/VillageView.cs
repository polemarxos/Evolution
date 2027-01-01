using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evolution.Game
{
    /// <summary>
    /// The everyday things that make a camp look lived in and grow with it: tilled plots with wattle fences around the
    /// fields, a pen for the herd, racks of drying fish and meat, a hide stretched on a frame, storage jars by the huts and
    /// dugout canoes pulled up on the nearest shore. Each tribe's camp is rebuilt only when what it knows or how big it is
    /// changes.
    /// </summary>
    public class VillageView : MonoBehaviour
    {
        Simulation sim; World world;
        readonly Dictionary<int, (string key, GameObject go)> camps = new Dictionary<int, (string, GameObject)>();
        readonly Dictionary<int, GameObject> plots = new Dictionary<int, GameObject>();
        float nextCheck;
        static Material vcol;

        public void Init(Simulation s) { sim = s; world = s.world; }

        static Material VertexColour()
        {
            if (vcol != null) return vcol;
            vcol = new Material(Shader.Find("Evolution/Lit")) { enableInstancing = true, name = "VillageVC" };
            vcol.SetFloat("_UseVertexColor", 1f); vcol.SetColor("_Color", Color.white); vcol.SetFloat("_Glossiness", 0.08f);
            return vcol;
        }
        static Material Wood => StructureVisuals.Mat("rough_wood", 1.5f, new Color(0.72f, 0.6f, 0.47f));
        static Material Withy => StructureVisuals.Mat("rough_wood", 0.8f, new Color(0.62f, 0.5f, 0.34f));
        static Material Soil => StructureVisuals.Mat("dirt", 3f, new Color(0.85f, 0.9f, 0.8f), 0.05f, "Ground");      // the photo is reddish: pull it to a loam brown
        static Material Hide => StructureVisuals.Mat("clay_plaster", 1.2f, new Color(0.75f, 0.58f, 0.4f));
        static Material Flesh => StructureVisuals.Mat("clay_plaster", 0.6f, new Color(0.55f, 0.22f, 0.16f));
        static Material FishMat => StructureVisuals.Mat("rusty_metal_02", 0.5f, new Color(0.75f, 0.75f, 0.72f), 0.1f);

        bool TribeKnows(int tribe, Idea idea)
        {
            foreach (var p in sim.Members(tribe)) if (p.alive && p.Knows(idea)) return true;
            return false;
        }

        public void ForceUpdate() { nextCheck = 0f; Update(); }

        void Update()
        {
            if (sim == null || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 4f;
            foreach (var t in sim.tribes)
            {
                if (t.extinct) { if (camps.TryGetValue(t.id, out var old)) { Destroy(old.go); camps.Remove(t.id); } continue; }
                int n = sim.Members(t.id).Count;
                bool herd = TribeKnows(t.id, Idea.Herding) || TribeKnows(t.id, Idea.Taming);
                bool dry = TribeKnows(t.id, Idea.Drying), fish = TribeKnows(t.id, Idea.Fishing), hide = TribeKnows(t.id, Idea.Clothing);
                bool pots = TribeKnows(t.id, Idea.Pottery), boats = TribeKnows(t.id, Idea.Boats);
                bool wheel = TribeKnows(t.id, Idea.Wheel), sail = TribeKnows(t.id, Idea.Sail), mill = TribeKnows(t.id, Idea.Watermill), well = TribeKnows(t.id, Idea.Masonry);
                bool plough = TribeKnows(t.id, Idea.Plough), iron = TribeKnows(t.id, Idea.Ironworking);
                bool steam = TribeKnows(t.id, Idea.SteamPower), electric = TribeKnows(t.id, Idea.Electricity);
                int tame = 0; foreach (var a in world.animals) if (a.alive && a.ownerTribe == t.id && a.species != Species.Dog) tame++;
                var holy = sim.HolyPlace(t);
                bool burnt = sim.Raided(t, 8); bool fallen = world.Day - t.fallenDay <= 3 || TestFallen;
                int shrine = sim.ShrineStage(t);
                bool fever = sim.FeverShelter(t);
                int walls = t.townsfolk < 300f ? sim.Walls(t) : 0; bool castle = sim.Castle(t);
                bool yardHens = TestYard || t.townsfolk < 300f && TribeKnows(t.id, Idea.Herding) && TribeKnows(t.id, Idea.Granary);
                bool horses = TestYard || yardHens && TribeKnows(t.id, Idea.Riding) && sim.world.animals.Exists(a => a.alive && a.ownerTribe == t.id && a.species == Species.Horse);
                string key = $"{(yardHens ? 1 : 0)}{(horses ? 1 : 0)}{walls}{(castle ? 1 : 0)}|{(fever ? 1 : 0)}|{(t.seawall ? 1 : 0)}|{shrine}|{t.statues?.Count ?? 0}|{(holy.HasValue ? 1 : 0)}|{t.memorials?.Count ?? 0}|{(burnt ? 1 : 0)}{(fallen ? 1 : 0)}|{(int)t.home.x},{(int)t.home.y}|{n / 6}|{(herd && tame > 0 ? 1 : 0)}{(dry ? 1 : 0)}{(fish ? 1 : 0)}{(hide ? 1 : 0)}{(pots ? 1 : 0)}{(boats ? 1 : 0)}{(wheel ? 1 : 0)}{(sail ? 1 : 0)}{(mill ? 1 : 0)}{(well ? 1 : 0)}{(plough ? 1 : 0)}{(iron ? 1 : 0)}{(steam ? 1 : 0)}{(electric ? 1 : 0)}";
                if (camps.TryGetValue(t.id, out var c) && c.key == key) continue;
                if (c.go != null) Destroy(c.go);
                var camp = BuildCamp(t, n, herd && tame > 0, dry, fish, hide, pots, boats && !sail);
                LaterAges(camp.transform, t, n, wheel, sail, mill, well, plough, iron);
                if (steam) SteamAge(camp.transform, t, n, electric);
                if (holy.HasValue) { if (shrine < 2) HolyStones(camp.transform, holy.Value, t); else HolyAt[t.id] = Ground(holy.Value); if (shrine >= 1) Shrine(camp.transform, holy.Value, t, shrine); }
                if (t.statues != null) foreach (var st in t.statues) StatueOrMonument(camp.transform, st, t);
                if (t.seawall) SeaWall(camp.transform, t);
                if (fever) FeverShelter(camp.transform, t);
                if (walls > 0) Walls(camp.transform, t, n, walls);
                if (yardHens) Farmyard(camp.transform, t, horses);
                if (castle) Castle(camp.transform, t);
                if (t.memorials != null) foreach (var mm in t.memorials) MemorialStone(camp.transform, mm, t);
                if (burnt) RaidSmoke(camp.transform, t);
                if (fallen) FallenFires(camp.transform, t);
                Batch(camp);
                camps[t.id] = (key, camp);
            }
            // market days: hides spread on the ground with what each village brought
            var fairsNow = new HashSet<Simulation.Fair>();
            foreach (var f in sim.fairs)
                if (world.minute >= f.start - 90 && world.minute <= f.end + 60) fairsNow.Add(f);
            foreach (var f in fairsNow) if (!fairGos.ContainsKey(f)) fairGos[f] = BuildFair(f);
            var over = new List<Simulation.Fair>();
            foreach (var kv in fairGos) if (!fairsNow.Contains(kv.Key)) { Destroy(kv.Value); over.Add(kv.Key); }
            foreach (var f in over) fairGos.Remove(f);
            // tilled plots and fences under every field
            var alive = new HashSet<int>();
            foreach (var node in world.nodes)
            {
                if (!node.alive || node.kind != NodeKind.Field) continue;
                alive.Add(node.id);
                if (!plots.ContainsKey(node.id)) { plots[node.id] = BuildPlot(node); Batch(plots[node.id]); GetComponent<WorldView>()?.ClearForField(node); }
            }
            var gone = new List<int>();
            foreach (var kv in plots) if (!alive.Contains(kv.Key)) { Destroy(kv.Value); gone.Add(kv.Key); }
            foreach (var id in gone) plots.Remove(id);
        }

        /// <summary>The holy place on the high ground: a ring of standing stones round a flat altar stone.</summary>
        public static readonly Dictionary<int, Vector3> HolyAt = new Dictionary<int, Vector3>();
        void HolyStones(Transform parent, Vec2 c, Tribe t)
        {
            var stone = StructureVisuals.Mat("stacked_stone_wall", 1.4f, new Color(1.15f, 1.12f, 1.08f), 0.08f, "Building", 0.85f);
            var r = new System.Random(t.id * 31 + 5);
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f; var q = c + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * 5.5f;
                float h = 1.6f + (float)r.NextDouble() * 1.2f;
                Part(parent, PrimitiveType.Cube, stone, Ground(q, h * 0.5f - 0.2f), new Vector3(0.7f + (float)r.NextDouble() * 0.3f, h, 0.45f), Quaternion.Euler((float)r.NextDouble() * 6f - 3f, -a * Mathf.Rad2Deg + 90f, (float)r.NextDouble() * 6f - 3f));
            }
            Part(parent, PrimitiveType.Cube, stone, Ground(c, 0.3f), new Vector3(1.6f, 0.5f, 1.0f), Quaternion.Euler(0, t.id * 37f, 0));
            HolyAt[t.id] = Ground(c);
            GetComponent<WorldView>()?.ClearDecor(c, 9f);      // the trees and bushes off the ring
        }

        /// <summary>The holy place grows with the age: a small shrine of four posts and a roof over the altar stone in the
        /// bronze age, then a temple of pale columns on steps, with a pediment, from the iron age.</summary>
        public static int ShrinesShown, StatuesShown;
        void Shrine(Transform parent, Vec2 c, Tribe t, int stage)
        {
            var pale = StructureVisuals.Mat("stacked_stone_wall", 1.1f, new Color(1.25f, 1.2f, 1.12f), 0.1f, "Building", 0.9f);
            var wood = StructureVisuals.Mat("rough_wood", 0.6f, new Color(0.55f, 0.38f, 0.24f), 0.1f);
            var tile = StructureVisuals.Mat("clay_plaster", 1.4f, new Color(0.62f, 0.3f, 0.2f), 0.1f);
            var rot = Quaternion.Euler(0, t.id * 37f, 0);
            // one level for the whole building (on a hillside every part on its own ground broke it apart): the
            // lowest ground under it, and the footing reaches down to the highest
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var o in new[] { new Vec2(-4.5f, -3f), new Vec2(4.5f, -3f), new Vec2(-4.5f, 3f), new Vec2(4.5f, 3f), new Vec2(0, 0) }) { var w0 = rot * new Vector3(o.x, 0, o.y); float h = world.HeightAt(c + new Vec2(w0.x, w0.z)); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
            float baseY = Mathf.Min(hi, lo + 2.5f);      // on rough ground the hill may come up through the far end of the floor
            Vector3 L(float x, float y, float z) { var w = rot * new Vector3(x, 0, z); return new Vector3(c.x + w.x, baseY + y, c.y + w.z); }
            float drop = baseY - lo + 0.5f;
            Part(parent, PrimitiveType.Cube, pale, L(0, -drop * 0.5f, 0), new Vector3(stage == 1 ? 3.6f : 9.4f, drop, stage == 1 ? 2.8f : 6.4f), rot);      // the footing
            if (stage == 1)
            {
                for (int i = 0; i < 4; i++) Part(parent, PrimitiveType.Cylinder, wood, L(i % 2 == 0 ? -1.3f : 1.3f, 1.1f, i < 2 ? -0.9f : 0.9f), new Vector3(0.18f, 1.1f, 0.18f), rot);
                var roof = Part(parent, PrimitiveType.Cube, tile, L(0, 2.35f, 0), new Vector3(3.2f, 0.18f, 2.4f), rot);
                Part(parent, PrimitiveType.Cube, tile, L(0, 2.62f, 0), new Vector3(2.4f, 0.35f, 1.6f), rot);
            }
            else
            {
                // the steps, eight columns, the beam and a low pediment
                Part(parent, PrimitiveType.Cube, pale, L(0, 0.25f, 0), new Vector3(9f, 0.5f, 6f), rot);
                Part(parent, PrimitiveType.Cube, pale, L(0, 0.6f, 0), new Vector3(8.2f, 0.3f, 5.2f), rot);
                for (int i = 0; i < 8; i++)
                {
                    float x = i < 4 ? -3.3f + i * 2.2f : -3.3f + (i - 4) * 2.2f, z = i < 4 ? -2.1f : 2.1f;
                    Part(parent, PrimitiveType.Cylinder, pale, L(x, 2.45f, z), new Vector3(0.55f, 1.7f, 0.55f), rot);
                }
                Part(parent, PrimitiveType.Cube, pale, L(0, 4.4f, 0), new Vector3(8.2f, 0.5f, 5.2f), rot);
                var ped = Part(parent, PrimitiveType.Cube, pale, L(0, 5.0f, 0), new Vector3(8.2f, 0.9f, 3.6f), rot * Quaternion.Euler(0, 0, 0));
                Part(parent, PrimitiveType.Cube, tile, L(0, 5.25f, 0), new Vector3(8.4f, 0.12f, 5.6f), rot);
            }
            ShrinesShown++;
        }

        /// <summary>A statue of someone remembered on a stone plinth, or a monument to a great day (a tall obelisk).</summary>
        void StatueOrMonument(Transform parent, Statue st, Tribe t)
        {
            var stone = StructureVisuals.Mat("stacked_stone_wall", 1.1f, new Color(1.2f, 1.17f, 1.1f), 0.1f, "Building", 0.9f);
            Part(parent, PrimitiveType.Cube, stone, Ground(st.pos, 0.6f), new Vector3(1.4f, 1.2f, 1.4f), Quaternion.Euler(0, st.year * 13 % 90, 0));
            if (st.monument)
            {
                Part(parent, PrimitiveType.Cube, stone, Ground(st.pos, 4.2f), new Vector3(0.8f, 6f, 0.8f), Quaternion.Euler(0, st.year * 13 % 90, 0));
                Part(parent, PrimitiveType.Cube, stone, Ground(st.pos, 7.4f), new Vector3(0.5f, 0.5f, 0.5f), Quaternion.Euler(45, st.year * 13 % 90, 45));
            }
            else
            {
                var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
                var fig = cv != null ? cv.MakeStatue(parent, st.personId * 7 + 3, st.female, (int)t.era, stone) : null;
                if (fig != null) { fig.transform.position = Ground(st.pos, 1.2f); fig.transform.rotation = Quaternion.LookRotation(new Vector3(t.home.x - st.pos.x, 0, t.home.y - st.pos.y).normalized + Vector3.forward * 0.001f); }
            }
            StatuesShown++;
        }

        /// <summary>The farmyard of a herding people: a few hens scratching between the huts, and once they ride, an
        /// open-fronted stable of planks by the pen with hay inside.</summary>
        public static int Hens, Stables; public static bool TestYard; public static Vector3 HenAt;
        void Farmyard(Transform parent, Tribe t, bool stable)
        {
            var feathers = new[] { ArtLibrary.ColorMat(new Color(0.55f, 0.32f, 0.16f), 0.1f), ArtLibrary.ColorMat(new Color(0.9f, 0.88f, 0.82f), 0.1f), ArtLibrary.ColorMat(new Color(0.2f, 0.17f, 0.15f), 0.15f) };
            var red = ArtLibrary.ColorMat(new Color(0.8f, 0.12f, 0.1f), 0.2f);
            var beak = ArtLibrary.ColorMat(new Color(0.85f, 0.65f, 0.2f), 0.2f);
            var yard = t.home + new Vec2(-10f, 12f);
            GetComponent<WorldView>()?.ClearDecor(yard, 6f); GetComponent<WorldView>()?.ClearGroundCover(yard, 6f);      // the hens scratch on bare ground, not lost in the ferns
            for (int i = 0; i < 6; i++)
            {
                var hen = new GameObject("Hen"); hen.transform.SetParent(parent, false);
                var q = yard + new Vec2(Random.Range(-3f, 3f), Random.Range(-3f, 3f));
                hen.transform.position = Ground(q, 0.02f); hen.transform.localScale = Vector3.one * 1.5f;
                if (i == 0) HenAt = hen.transform.position;
                // a head (child 0) that dips to peck, a round body, a tail
                var head = new GameObject("Head"); head.transform.SetParent(hen.transform, false); head.transform.localPosition = new Vector3(0, 0.28f, 0.1f);
                var hb = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(hb.GetComponent<Collider>()); hb.transform.SetParent(head.transform, false); hb.transform.localPosition = new Vector3(0, 0, 0.03f); hb.transform.localScale = Vector3.one * 0.11f; hb.GetComponent<Renderer>().sharedMaterial = feathers[i % 3];
                var cm = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(cm.GetComponent<Collider>()); cm.transform.SetParent(head.transform, false); cm.transform.localPosition = new Vector3(0, 0.06f, 0.05f); cm.transform.localScale = new Vector3(0.015f, 0.04f, 0.05f); cm.GetComponent<Renderer>().sharedMaterial = red;
                var bk = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(bk.GetComponent<Collider>()); bk.transform.SetParent(head.transform, false); bk.transform.localPosition = new Vector3(0, 0, 0.11f); bk.transform.localScale = new Vector3(0.025f, 0.02f, 0.04f); bk.GetComponent<Renderer>().sharedMaterial = beak;
                var body = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(body.GetComponent<Collider>()); body.transform.SetParent(hen.transform, false); body.transform.localPosition = new Vector3(0, 0.18f, 0); body.transform.localScale = new Vector3(0.2f, 0.2f, 0.28f); body.GetComponent<Renderer>().sharedMaterial = feathers[i % 3];
                var tail = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(tail.GetComponent<Collider>()); tail.transform.SetParent(hen.transform, false); tail.transform.localPosition = new Vector3(0, 0.27f, -0.14f); tail.transform.localScale = new Vector3(0.04f, 0.14f, 0.1f); tail.transform.localRotation = Quaternion.Euler(-25f, 0, 0); tail.GetComponent<Renderer>().sharedMaterial = feathers[(i + 2) % 3];
                var pk = hen.AddComponent<Pecker>(); pk.home = Ground(yard, 0.02f); pk.range = 4f; pk.world = world;
                Hens++;
            }
            if (stable)
            {
                var plank = Planks;
                var hay = ArtLibrary.ColorMat(new Color(0.78f, 0.68f, 0.38f), 0.05f);
                var c = t.home + new Vec2(30f, 30f);
                float y = world.HeightAt(c);
                Vector3 S(float x, float yy, float z) => new Vector3(c.x + x, y + yy, c.y + z);
                Part(parent, PrimitiveType.Cube, plank, S(0, 1.4f, 2.2f), new Vector3(8f, 2.8f, 0.2f), Quaternion.identity);      // the back
                Part(parent, PrimitiveType.Cube, plank, S(-4f, 1.4f, 0.5f), new Vector3(0.2f, 2.8f, 3.6f), Quaternion.identity);
                Part(parent, PrimitiveType.Cube, plank, S(4f, 1.4f, 0.5f), new Vector3(0.2f, 2.8f, 3.6f), Quaternion.identity);
                for (int i = 1; i < 4; i++) Part(parent, PrimitiveType.Cube, plank, S(-4f + i * 2f, 1.2f, 0.5f), new Vector3(0.12f, 2.4f, 3.2f), Quaternion.identity);      // the stalls
                Part(parent, PrimitiveType.Cube, plank, S(0, 3.0f, 0.4f), new Vector3(8.6f, 0.15f, 4.4f), Quaternion.Euler(-10f, 0, 0));      // the roof
                for (int i = 0; i < 4; i++) Part(parent, PrimitiveType.Cube, hay, S(-3f + i * 2f, 0.25f, 1.5f), new Vector3(1.2f, 0.5f, 0.7f), Quaternion.Euler(0, (i * 37) % 20 - 10, 0));      // hay bales
                Stables++;
            }
        }

        /// <summary>Walls round a people that has known war: a palisade of sharpened stakes, or a stone wall with round
        /// towers and a gate facing the way to the nearest neighbour.</summary>
        public static int WallPieces, Castles; public static Vector3 CastleAt;
        void Walls(Transform parent, Tribe t, int n, int kind)
        {
            float r = Mathf.Clamp(26f + n * 0.6f, 26f, 48f);
            var wood = Wood;
            var stone = StructureVisuals.Mat("stacked_stone_wall", 1.2f, new Color(1.45f, 1.4f, 1.32f), 0.08f, "Building", 0.88f);
            float gate = (t.id * 73) % 360 * Mathf.Deg2Rad;
            if (kind == 1)
            {
                int stakes = (int)(2f * Mathf.PI * r / 0.34f);      // logs side by side, no gaps
                for (int i = 0; i < stakes; i++)
                {
                    float a = i / (float)stakes * Mathf.PI * 2f;
                    if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, gate * Mathf.Rad2Deg)) < 4f) continue;      // the gate
                    var q = t.home + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (!world.IsWalkable(q)) continue;
                    float h = 2.2f + Mathf.Sin(i * 7.3f) * 0.25f;
                    Part(parent, PrimitiveType.Cylinder, wood, Ground(q, h * 0.5f - 0.2f), new Vector3(0.34f, h * 0.5f, 0.34f), Quaternion.Euler(Mathf.Sin(i) * 2f, 0, Mathf.Cos(i) * 2f));
                    WallPieces++;
                }
            }
            else
            {
                int segs = (int)(2f * Mathf.PI * r / 5f);
                for (int i = 0; i < segs; i++)
                {
                    float a0 = i / (float)segs * Mathf.PI * 2f, a1 = (i + 1) / (float)segs * Mathf.PI * 2f, am = (a0 + a1) * 0.5f;
                    if (Mathf.Abs(Mathf.DeltaAngle(am * Mathf.Rad2Deg, gate * Mathf.Rad2Deg)) < 7f) continue;
                    var p0 = t.home + new Vec2(Mathf.Cos(a0), Mathf.Sin(a0)) * r; var p1 = t.home + new Vec2(Mathf.Cos(a1), Mathf.Sin(a1)) * r;
                    var m = (p0 + p1) * 0.5f; if (!world.IsWalkable(m)) continue;
                    float yaw = Mathf.Atan2(p1.x - p0.x, p1.y - p0.y) * Mathf.Rad2Deg;
                    Part(parent, PrimitiveType.Cube, stone, Ground(m, 1.4f), new Vector3(1.1f, 3.6f, Vec2.Dist(p0, p1) + 0.3f), Quaternion.Euler(0, yaw, 0));
                    if (i % 6 == 0) Part(parent, PrimitiveType.Cylinder, stone, Ground(p0, 2.4f), new Vector3(3f, 2.8f, 3f), Quaternion.identity);      // a round tower
                    WallPieces++;
                }
            }
        }

        /// <summary>A kingdom's castle on the high ground near home: a square keep, a curtain wall, four corner towers.</summary>
        void Castle(Transform parent, Tribe t)
        {
            var stone = StructureVisuals.Mat("stacked_stone_wall", 1.3f, new Color(1.45f, 1.4f, 1.32f), 0.08f, "Building", 0.88f);
            var r = new System.Random(t.id * 911 + 7);
            Vec2 best = t.home; float bh = float.MinValue;
            for (int k = 0; k < 80; k++)
            {
                float a = (float)r.NextDouble() * Mathf.PI * 2f, d = 150f + (float)r.NextDouble() * 250f;
                var q = t.home + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                if (!world.IsWalkable(q) || world.InCave(q)) continue;
                float h = world.HeightAt(q), slope = 0f;
                for (int j = 0; j < 4; j++) slope = Mathf.Max(slope, Mathf.Abs(world.HeightAt(q + new Vec2(Mathf.Cos(j * 1.571f), Mathf.Sin(j * 1.571f)) * 12f) - h));
                if (slope > 4f) continue;      // not on a knife-edge ridge: the rock under it came out as a great wedge
                h -= slope * 12f;
                if (h > bh) { bh = h; best = q; }
            }
            float lo = float.MaxValue; for (int j = 0; j < 4; j++) lo = Mathf.Min(lo, world.HeightAt(best + new Vec2(Mathf.Cos(j * 1.571f + 0.785f), Mathf.Sin(j * 1.571f + 0.785f)) * 14f));
            float y0 = world.HeightAt(best);
            Vector3 C(float x, float y, float z) => new Vector3(best.x + x, y0 + y, best.y + z);
            Part(parent, PrimitiveType.Cube, stone, C(0, (lo - y0) * 0.5f, 0), new Vector3(22f, Mathf.Abs(lo - y0) + 1f, 22f), Quaternion.identity);      // the rock it stands on
            Part(parent, PrimitiveType.Cube, stone, C(0, 7f, 0), new Vector3(8f, 14f, 8f), Quaternion.identity);      // the keep
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -10f : 10f, sz = i < 2 ? -10f : 10f;
                Part(parent, PrimitiveType.Cylinder, stone, C(sx, 5f, sz), new Vector3(3.6f, 5f, 3.6f), Quaternion.identity);
                Part(parent, PrimitiveType.Cube, stone, i < 2 ? C(0, 3f, sz) : C(sx, 3f, 0), i < 2 ? new Vector3(20f, 6f, 1.4f) : new Vector3(1.4f, 6f, 20f), Quaternion.identity);
            }
            Castles++; CastleAt = C(0, 0, 0);
        }

        /// <summary>The fever shelter: a lean-to of poles and hides away from the camp, sleeping skins under it, a pot of
        /// herbs steaming on a small fire beside it.</summary>
        public static int FeverShelters;
        void FeverShelter(Transform parent, Tribe t)
        {
            var c = sim.SickHut(t);
            var wood = StructureVisuals.Mat("rough_wood", 0.6f, new Color(0.5f, 0.36f, 0.22f), 0.1f);
            var hide = StructureVisuals.Mat("clay_plaster", 1f, new Color(0.55f, 0.42f, 0.3f), 0.05f);
            var skin = StructureVisuals.Mat("clay_plaster", 1f, new Color(0.45f, 0.34f, 0.24f), 0.05f);
            for (int i = 0; i < 3; i++) Part(parent, PrimitiveType.Cylinder, wood, Ground(c + new Vec2(-2f + i * 2f, 1.2f), 1.0f), new Vector3(0.1f, 1.05f, 0.1f), Quaternion.identity);
            Part(parent, PrimitiveType.Cube, hide, Ground(c + new Vec2(0f, 0f), 1.1f), new Vector3(4.6f, 0.06f, 3.0f), Quaternion.Euler(35f, 0, 0));
            for (int i = 0; i < 3; i++) Part(parent, PrimitiveType.Cube, skin, Ground(c + new Vec2(-1.5f + i * 1.5f, -0.3f), 0.04f), new Vector3(0.8f, 0.05f, 1.8f), Quaternion.identity);
            var fire = new GameObject("Herb fire"); fire.transform.SetParent(parent, false); fire.transform.position = Ground(c + new Vec2(0f, -2.6f), 0.2f);
            Puff(fire.transform, Vector3.zero, 0.35f, new Color(0.85f, 0.85f, 0.82f, 0.5f), 6f);
            FeverShelters++;
        }

        /// <summary>A concrete sea wall along the shore in front of a low town: wherever the land meets the risen sea
        /// within 700 m, a wall 3 m high on the land side of the water line.</summary>
        public static int SeaWallPieces;
        void SeaWall(Transform parent, Tribe t)
        {
            var concrete = StructureVisuals.Mat("clay_plaster", 2.5f, new Color(1.05f, 1.03f, 1.0f), 0.08f, "Building", 0.8f);
            Vec2? prev = null;
            for (int i = 0; i < 180; i++)
            {
                float a = i / 180f * Mathf.PI * 2f; var d = new Vec2(Mathf.Cos(a), Mathf.Sin(a));
                // walk out from home until the water: the wall stands a few metres before it
                Vec2? shore = null;
                for (float r = 20f; r < 700f; r += 6f) if (world.IsWaterAt(t.home + d * r)) { shore = t.home + d * Mathf.Max(20f, r - 5f); break; }
                if (shore == null) { prev = null; continue; }
                var q = shore.Value;
                if (prev.HasValue && Vec2.Dist(prev.Value, q) < 40f)
                {
                    var m = (prev.Value + q) * 0.5f; float len = Vec2.Dist(prev.Value, q);
                    var yaw = Mathf.Atan2(q.x - prev.Value.x, q.y - prev.Value.y) * Mathf.Rad2Deg;
                    Part(parent, PrimitiveType.Cube, concrete, Ground(m, 0.8f), new Vector3(1.2f, 3.2f, len + 0.4f), Quaternion.Euler(0, yaw, 0));
                    SeaWallPieces++;
                }
                prev = q;
            }
        }

        /// <summary>A stone raised for the dead: a tall dressed slab on a low step, with offerings at its foot.</summary>
        public static int MemorialsShown, RaidFires;
        void MemorialStone(Transform parent, Memorial m, Tribe t)
        {
            var stone = StructureVisuals.Mat("stacked_stone_wall", 0.9f, new Color(1.2f, 1.18f, 1.14f), 0.08f, "Building", 0.85f);
            float yaw = (m.year * 53 + t.id * 17) % 360;
            var q = Quaternion.Euler(0, yaw, 0);
            Part(parent, PrimitiveType.Cube, stone, Ground(m.pos, 0.12f), new Vector3(1.6f, 0.3f, 1.1f), q);
            Part(parent, PrimitiveType.Cube, stone, Ground(m.pos, 1.15f), new Vector3(0.75f, 1.8f, 0.28f), q);
            var flower = StructureVisuals.Mat("clay_plaster", 2f, new Color(0.85f, 0.2f, 0.25f));
            for (int i = 0; i < 4; i++) Part(parent, PrimitiveType.Sphere, flower, Ground(m.pos + new Vec2(Mathf.Cos(i * 1.7f + yaw) * 0.55f, Mathf.Sin(i * 1.7f + yaw) * 0.55f), 0.32f), Vector3.one * 0.12f, Quaternion.identity);
            MemorialsShown++;
        }

        /// <summary>The days after a raid: a hut burnt to its frame, still smoking.</summary>
        void RaidSmoke(Transform parent, Tribe t)
        {
            var at = t.home + new Vec2(7f + t.id % 3, -5f);
            var charred = StructureVisuals.Mat("rough_wood", 0.8f, new Color(0.08f, 0.07f, 0.06f), 0.1f);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                Part(parent, PrimitiveType.Cylinder, charred, Ground(at + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * 1.3f, 0.7f), new Vector3(0.12f, 0.75f, 0.12f), Quaternion.Euler(Mathf.Sin(a) * 25f, 0, Mathf.Cos(a) * 25f));
            }
            var go = new GameObject("Raid smoke"); go.transform.SetParent(parent, false); go.transform.position = Ground(at, 0.5f);
            Puff(go.transform, Vector3.zero, 2.6f, new Color(0.42f, 0.4f, 0.38f, 0.6f), 14f);
            var ash = StructureVisuals.Mat("clay_plaster", 2f, new Color(0.1f, 0.09f, 0.08f), 0.02f);
            Part(parent, PrimitiveType.Cylinder, ash, Ground(at, 0.02f), new Vector3(3.4f, 0.02f, 3.4f), Quaternion.identity);
            RaidFires++;
        }

        /// <summary>The town the walls could not save: houses burning through the night, smoke over everything.</summary>
        public static bool TestFallen; public static int Burning;
        void FallenFires(Transform parent, Tribe t)
        {
            var charred = StructureVisuals.Mat("rough_wood", 0.8f, new Color(0.08f, 0.07f, 0.06f), 0.1f);
            var flame = ArtLibrary.ColorMat(new Color(1f, 0.45f, 0.1f) * 3f, 0f);
            var flame2 = ArtLibrary.ColorMat(new Color(1f, 0.8f, 0.3f) * 3.5f, 0f);
            for (int k = 0; k < 4; k++)
            {
                float a = k * 1.7f + t.id;
                var at = t.home + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (8f + k * 2.5f);
                if (!world.IsWalkable(at)) continue;
                for (int i = 0; i < 5; i++)
                {
                    float b = i / 5f * Mathf.PI * 2f;
                    Part(parent, PrimitiveType.Cylinder, charred, Ground(at + new Vec2(Mathf.Cos(b), Mathf.Sin(b)) * 1.2f, 0.8f), new Vector3(0.13f, 0.85f, 0.13f), Quaternion.Euler(Mathf.Sin(b) * 20f, 0, Mathf.Cos(b) * 20f));
                }
                var go = new GameObject("Burning"); go.transform.SetParent(parent, false); go.transform.position = Ground(at, 0f);
                var fl = go.AddComponent<BurnFlicker>();
                for (int j = 0; j < 4; j++)
                {
                    var f = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(f.GetComponent<Collider>());
                    f.transform.SetParent(go.transform, false); f.transform.localPosition = new Vector3(Mathf.Sin(j * 1.9f) * 0.6f, 0.7f + j * 0.35f, Mathf.Cos(j * 1.9f) * 0.6f);
                    f.transform.localScale = new Vector3(0.9f, 1.6f, 0.9f) * (1f - j * 0.15f);
                    f.GetComponent<Renderer>().sharedMaterial = j % 2 == 0 ? flame : flame2;
                    f.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    fl.parts.Add(f.transform);
                }
                if (k == 0)
                {
                    var lg = new GameObject("FireLight"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = Vector3.up * 2.5f;
                    var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.55f, 0.25f); l.range = 26f; l.intensity = 2.5f; fl.light = l;
                }
                Puff(go.transform, Vector3.up * 1.5f, 3.5f, new Color(0.2f, 0.19f, 0.18f, 0.7f), 22f);
                Burning++;
            }
        }

        static Vec2 RotV(Quaternion r, float along) { var v = r * Vector3.right * along; return new Vec2(v.x, v.z); }

        readonly Dictionary<Simulation.Fair, GameObject> fairGos = new Dictionary<Simulation.Fair, GameObject>();

        /// <summary>A market day: six hides on the grass, each with a little heap of goods (pots, bundles of sticks,
        /// baskets of food), and a couple of stakes with a hide hung up as a windbreak.</summary>
        GameObject BuildFair(Simulation.Fair f)
        {
            var go = new GameObject("MarketDay");
            go.transform.SetParent(transform, false);
            var rnd = new System.Random(f.a * 31 + f.b * 7 + (int)(f.start % 1000));
            var potMat = StructureVisuals.Mat("clay_plaster", 0.8f, new Color(0.86f, 0.62f, 0.45f));
            var foodMat = StructureVisuals.Mat("clay_plaster", 0.6f, new Color(0.85f, 0.78f, 0.45f));
            var hideMat = StructureVisuals.Mat("clay_plaster", 1.2f, new Color(0.86f, 0.76f, 0.6f));
            for (int i = 0; i < 6; i++)
            {
                float ang = i / 6f * Mathf.PI * 2f + (float)rnd.NextDouble() * 0.3f, r = 3.4f + (float)rnd.NextDouble() * 1f;
                var q = f.spot + new Vec2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                if (!world.IsWalkable(q)) continue;
                var rot = Quaternion.Euler(0, ang * Mathf.Rad2Deg + 90f, 0);
                // a trestle board above the grass, a hide thrown over it
                Part(go.transform, PrimitiveType.Cube, Planks, Ground(q, 0.62f), new Vector3(1.7f, 0.06f, 0.8f), rot);
                Part(go.transform, PrimitiveType.Cube, hideMat, Ground(q, 0.66f), new Vector3(1.5f, 0.03f, 0.9f), rot);
                for (int lg = -1; lg <= 1; lg += 2) Part(go.transform, PrimitiveType.Cube, Wood, Ground(q + new Vec2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0f + RotV(rot, lg * 0.7f), 0.3f), new Vector3(0.06f, 0.6f, 0.7f), rot);
                for (int k = 0; k < 3; k++)
                {
                    var o = q + new Vec2((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f) * 0.9f;
                    int kind = (i + k) % 3;
                    o = q + RotV(rot, ((float)rnd.NextDouble() - 0.5f) * 1.2f);
                    float top = world.HeightAt(q) + 0.68f;
                    if (kind == 0) Part(go.transform, PrimitiveType.Sphere, potMat, new Vector3(o.x, top + 0.17f, o.y), new Vector3(0.3f, 0.34f, 0.3f), rot);
                    else if (kind == 1) Part(go.transform, PrimitiveType.Cylinder, foodMat, new Vector3(o.x, top + 0.05f, o.y), new Vector3(0.36f, 0.05f, 0.36f), rot);
                    else Part(go.transform, PrimitiveType.Cylinder, Wood, new Vector3(o.x, top + 0.07f, o.y), new Vector3(0.1f, 0.3f, 0.1f), rot * Quaternion.Euler(0, 0, 90));
                }
            }
            // a hide windbreak on two stakes
            var w0 = f.spot + new Vec2(-1.5f, 2f); var w1 = f.spot + new Vec2(1.5f, 2.4f);
            foreach (var w in new[] { w0, w1 }) Part(go.transform, PrimitiveType.Cylinder, Wood, Ground(w, 0.9f), new Vector3(0.08f, 0.9f, 0.08f), Quaternion.identity);
            var mid = (w0 + w1) * 0.5f;
            Part(go.transform, PrimitiveType.Cube, hideMat, Ground(mid, 1.1f), new Vector3(3f, 1.1f, 0.08f), Quaternion.Euler(0, -Mathf.Atan2(w1.y - w0.y, w1.x - w0.x) * Mathf.Rad2Deg, 0));
            return go;
        }

        /// <summary>Hundreds of posts, rails and jars become a few combined meshes (one draw per material), leaving out
        /// anything that moves (mill wheels, boats on the swell).</summary>
        static void Batch(GameObject root)
        {
            var list = new List<GameObject>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.GetComponentInParent<Spinner>() != null || r.GetComponentInParent<Bob>() != null || r.GetComponentInParent<Shuttle>() != null || r.GetComponentInParent<Circler>() != null || r.GetComponentInParent<FishingBoat>() != null || r.GetComponentInParent<Pecker>() != null || r.GetComponentInParent<BurnFlicker>() != null) continue;
                list.Add(r.gameObject);
            }
            if (list.Count > 1) StaticBatchingUtility.Combine(list.ToArray(), root);
        }

        Vector3 Ground(Vec2 p, float lift = 0f) => new Vector3(p.x, world.HeightAt(p) + lift, p.y);

        GameObject Part(Transform parent, PrimitiveType type, Material m, Vector3 worldPos, Vector3 scale, Quaternion rot)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(worldPos, rot);
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        /// <summary>A pole between two points on the ground, at a height above it.</summary>
        void Rail(Transform parent, Vec2 a, Vec2 b, float h, float thick, Material m)
        {
            Vector3 pa = Ground(a, h), pb = Ground(b, h);
            Vector3 mid = (pa + pb) * 0.5f, d = pb - pa;
            if (d.sqrMagnitude < 0.01f) return;
            Part(parent, PrimitiveType.Cylinder, m, mid, new Vector3(thick, d.magnitude * 0.5f, thick), Quaternion.FromToRotation(Vector3.up, d.normalized));
        }

        /// <summary>A wattle fence along a closed loop of points, posts every couple of metres, a gap for the gate.</summary>
        void Fence(Transform parent, List<Vec2> loop, int gateAt)
        {
            for (int i = 0; i < loop.Count; i++)
            {
                Vec2 a = loop[i], b = loop[(i + 1) % loop.Count];
                Part(parent, PrimitiveType.Cylinder, Wood, Ground(a, 0.55f), new Vector3(0.09f, 0.6f, 0.09f), Quaternion.Euler(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f)));
                if (i == gateAt) continue;
                for (int k = 0; k < 3; k++) Rail(parent, a, b, 0.3f + k * 0.28f, 0.045f, Withy);
            }
        }

        GameObject BuildPlot(ResourceNode field)
        {
            var go = new GameObject("Plot " + field.id);
            go.transform.SetParent(transform, false);
            float yaw = -((field.id * 137.5f) % 360f) * Mathf.Deg2Rad;     // lined up with the grain drawn by WorldView
            Vec2 ax = new Vec2(Mathf.Cos(yaw), Mathf.Sin(yaw)), ay = new Vec2(-ax.y, ax.x);
            const float hx = 5.6f, hy = 5f;
            // furrowed soil that follows the ground
            var v = new List<Vector3>(); var t = new List<int>();
            int nx = 20, ny = 18;
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float u = -hx + 2 * hx * i / nx, w = -hy + 2 * hy * j / ny;
                    Vec2 p = field.pos + ax * u + ay * w;
                    float ridge = (i % 2 == 0) ? 0.13f : 0.02f;
                    v.Add(Ground(p, ridge));
                }
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            var m = new Mesh { name = "Plot" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals();
            if (m.normals[0].y < 0) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); }
            m.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Soil; mr.shadowCastingMode = ShadowCastingMode.Off;
            // a fence to keep the deer and the goats out, once the tribe has animals or the field is an old one
            var loop = new List<Vec2>();
            float fx = hx + 0.8f, fy = hy + 0.8f;
            var corners = new[] { new Vector2(-fx, -fy), new Vector2(fx, -fy), new Vector2(fx, fy), new Vector2(-fx, fy) };
            for (int e = 0; e < 4; e++)
            {
                Vec2 c0 = field.pos + ax * corners[e].x + ay * corners[e].y, c1 = field.pos + ax * corners[(e + 1) % 4].x + ay * corners[(e + 1) % 4].y;
                int seg = Mathf.CeilToInt(Vec2.Dist(c0, c1) / 2.2f);
                for (int k = 0; k < seg; k++) loop.Add(c0 + (c1 - c0) * (k / (float)seg));
            }
            Fence(go.transform, loop, 2);
            return go;
        }

        static Material Stone => StructureVisuals.Mat("stacked_stone_wall", 2.2f, Color.white);
        static Material Planks => StructureVisuals.Mat("weathered_planks", 1.6f, new Color(0.85f, 0.75f, 0.65f));
        static Material Linen => StructureVisuals.Mat("clay_plaster", 2f, new Color(0.95f, 0.9f, 0.8f));
        static Material IronMat => StructureVisuals.Mat("rusty_metal_02", 1f, new Color(0.55f, 0.55f, 0.55f), 0.3f);

        GameObject Local(Transform parent, string name, Vec2 at, float lift, float yawDeg)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation(Ground(at, lift), Quaternion.Euler(0, yawDeg, 0));
            return g;
        }
        static GameObject LPart(Transform parent, PrimitiveType type, Material m, Vector3 pos, Vector3 scale, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type); Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale; go.transform.localRotation = Quaternion.Euler(euler);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        /// <summary>A wooden wheel: a disc rim, hub and spokes (iron-tyred once they smith iron).</summary>
        static void Wheel(Transform parent, Vector3 pos, float r, bool ironTyre)
        {
            var w = new GameObject("Wheel"); w.transform.SetParent(parent, false); w.transform.localPosition = pos;
            LPart(w.transform, PrimitiveType.Cylinder, ironTyre ? IronMat : Wood, Vector3.zero, new Vector3(r * 2f, 0.04f, r * 2f), new Vector3(0, 0, 90));
            LPart(w.transform, PrimitiveType.Cylinder, Planks, Vector3.zero, new Vector3(r * 1.8f, 0.05f, r * 1.8f), new Vector3(0, 0, 90));
            LPart(w.transform, PrimitiveType.Cylinder, Wood, Vector3.zero, new Vector3(0.18f, 0.12f, 0.18f), new Vector3(0, 0, 90));
        }

        /// <summary>The look of the Bronze and Iron Ages and after: carts by the houses, sailing boats instead of dugouts,
        /// a stone well, a plough left at the field's edge, and a water mill turning on the nearest river.</summary>
        void LaterAges(Transform parent, Tribe t, int n, bool wheel, bool sail, bool mill, bool well, bool plough, bool iron)
        {
            Vec2 home = t.home;
            Vec2 Spot(float dist, float ang) { var q = home + new Vec2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist; return world.IsWalkable(q) && !world.InCave(q) ? q : home + new Vec2(Mathf.Cos(ang + 1f), Mathf.Sin(ang + 1f)) * (dist + 4f); }
            if (wheel)
            {
                int carts = 1 + Mathf.Min(3, n / 15);
                for (int i = 0; i < carts; i++)
                {
                    // a two-wheeled cart, shafts resting on the ground
                    var c = Local(parent, "Cart", Spot(14f + i * 4f, 0.7f + i * 0.5f), 0f, 40f + i * 70f);
                    float wr = iron ? 0.62f : 0.55f;
                    LPart(c.transform, PrimitiveType.Cube, Planks, new Vector3(0, wr + 0.1f, 0), new Vector3(1.3f, 0.08f, 2.2f));
                    LPart(c.transform, PrimitiveType.Cube, Planks, new Vector3(-0.63f, wr + 0.35f, 0), new Vector3(0.05f, 0.45f, 2.2f));
                    LPart(c.transform, PrimitiveType.Cube, Planks, new Vector3(0.63f, wr + 0.35f, 0), new Vector3(0.05f, 0.45f, 2.2f));
                    LPart(c.transform, PrimitiveType.Cube, Planks, new Vector3(0, wr + 0.35f, -1.08f), new Vector3(1.3f, 0.45f, 0.05f));
                    LPart(c.transform, PrimitiveType.Cylinder, Wood, new Vector3(0, wr, 0), new Vector3(0.08f, 0.85f, 0.08f), new Vector3(0, 0, 90));    // axle
                    Wheel(c.transform, new Vector3(-0.85f, wr, 0), wr, iron);
                    Wheel(c.transform, new Vector3(0.85f, wr, 0), wr, iron);
                    for (int s = -1; s <= 1; s += 2)
                        LPart(c.transform, PrimitiveType.Cylinder, Wood, new Vector3(s * 0.45f, wr * 0.5f + 0.05f, 2.0f), new Vector3(0.06f, 1.0f, 0.06f), new Vector3(90f - Mathf.Atan2(wr, 2f) * Mathf.Rad2Deg, 0, 0));
                }
            }
            if (well)
            {
                // a round stone well with a wooden frame and a bucket
                var w = Local(parent, "Well", Spot(11f, 3.4f), 0f, 0f);
                LPart(w.transform, PrimitiveType.Cylinder, Stone, new Vector3(0, 0.45f, 0), new Vector3(1.7f, 0.45f, 1.7f));
                LPart(w.transform, PrimitiveType.Cylinder, StructureVisuals.Mat("rough_wood", 1f, new Color(0.03f, 0.04f, 0.05f)), new Vector3(0, 0.88f, 0), new Vector3(1.25f, 0.02f, 1.25f));
                for (int s = -1; s <= 1; s += 2) LPart(w.transform, PrimitiveType.Cylinder, Wood, new Vector3(s * 0.8f, 1.3f, 0), new Vector3(0.1f, 0.85f, 0.1f));
                LPart(w.transform, PrimitiveType.Cylinder, Wood, new Vector3(0, 2.05f, 0), new Vector3(0.1f, 0.85f, 0.1f), new Vector3(0, 0, 90));
                LPart(w.transform, PrimitiveType.Cylinder, Planks, new Vector3(0.3f, 1.3f, 0), new Vector3(0.28f, 0.16f, 0.28f));
            }
            if (plough)
            {
                // an ard leaning by the nearest field
                ResourceNode field = null; float bd = float.MaxValue;
                foreach (var nd in world.nodes) if (nd.alive && nd.kind == NodeKind.Field && nd.plantedByTribe == t.id) { float d = Vec2.Dist(nd.pos, home); if (d < bd) { bd = d; field = nd; } }
                if (field != null)
                {
                    var a = Local(parent, "Ard", field.pos + new Vec2(7.5f, 2f), 0.1f, 25f);
                    LPart(a.transform, PrimitiveType.Cylinder, Wood, new Vector3(0, 0.25f, 0.6f), new Vector3(0.09f, 1.5f, 0.09f), new Vector3(80, 0, 0));
                    LPart(a.transform, PrimitiveType.Cylinder, iron ? IronMat : Wood, new Vector3(0, 0.15f, -0.9f), new Vector3(0.12f, 0.35f, 0.12f), new Vector3(40, 0, 0));
                    LPart(a.transform, PrimitiveType.Cylinder, Wood, new Vector3(0, 0.6f, -1.05f), new Vector3(0.06f, 0.45f, 0.06f), new Vector3(-20, 0, 0));
                }
            }
            if (sail)
            {
                // planked boats with a mast and a furled linen sail, moored just off the beach
                Vec2 shore = home, sea = home; float best = float.MaxValue;
                for (int i = 0; i < 64; i++)
                {
                    float a = i / 64f * Mathf.PI * 2f;
                    for (float d = 30f; d < 900f; d += 10f)
                    {
                        Vec2 q = home + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                        if (world.IsWaterAt(q)) { if (d < best) { best = d; shore = q; sea = home + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (d + 25f); } break; }
                    }
                }
                if (best < 900f)
                {
                    Vec2 dir = (sea - shore).Normalized, side = new Vec2(-dir.y, dir.x);
                    int count = 1 + Mathf.Min(3, n / 12);
                    for (int i = 0; i < count; i++)
                    {
                        Vec2 p = shore + dir * (10f + (i % 2) * 6f) + side * ((i - (count - 1) * 0.5f) * 7f);
                        var b = new GameObject("SailBoat"); b.transform.SetParent(parent, false);
                        b.transform.SetPositionAndRotation(new Vector3(p.x, World.SeaLevel + 0.15f, p.y), Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)) * Quaternion.Euler(0, 20 * i, 0));
                        LPart(b.transform, PrimitiveType.Sphere, Planks, new Vector3(0, 0.1f, 0), new Vector3(2f, 0.9f, 6.5f));
                        LPart(b.transform, PrimitiveType.Cube, StructureVisuals.Mat("rough_wood", 1f, new Color(0.08f, 0.06f, 0.05f)), new Vector3(0, 0.52f, 0), new Vector3(1.5f, 0.06f, 5.2f));
                        LPart(b.transform, PrimitiveType.Cylinder, Wood, new Vector3(0, 3.2f, 0.4f), new Vector3(0.14f, 2.9f, 0.14f));
                        LPart(b.transform, PrimitiveType.Cylinder, Wood, new Vector3(0, 5.6f, 0.4f), new Vector3(0.09f, 1.9f, 0.09f), new Vector3(0, 0, 90));
                        LPart(b.transform, PrimitiveType.Cylinder, Linen, new Vector3(0, 5.45f, 0.4f), new Vector3(0.32f, 1.75f, 0.32f), new Vector3(0, 0, 90));    // furled sail
                        // the sail set ready to go out, hidden while she lies at her mooring
                        var sailUp = LPart(b.transform, PrimitiveType.Cube, Linen, new Vector3(0, 3.6f, 0.55f), new Vector3(0.04f, 3.6f, 3.0f));
                        sailUp.name = "Sail set"; sailUp.SetActive(false);
                        var fb = b.AddComponent<FishingBoat>(); fb.seaDir = new Vector3(dir.x, 0, dir.y); fb.seed = i * 1.7f + t.id;
                    }
                }
            }
            if (mill)
            {
                // a water mill on the bank of the nearest river: stone house, undershot wheel turning in the current
                Vec2 bank = default; Vec2 flow = default; float bd = 2500f; float level = 0f;
                foreach (var rv in world.rivers)
                    for (int i = 1; i < rv.path.Count - 1; i++)
                    {
                        float d = Vec2.Dist(rv.path[i], home);
                        if (d >= bd) continue;
                        // the real bank: walk out from mid-stream, on either side, to the first ground clear of the water
                        // (the river's nominal width is narrower than the water in its shallows and flats)
                        Vec2 f0 = (rv.path[i + 1] - rv.path[i - 1]).Normalized;
                        float dry = -1f; int side = 1;
                        for (float dd = rv.width[i] * 0.5f; dd < rv.width[i] * 0.5f + 30f && dry < 0f; dd += 0.5f)
                            foreach (int sg in new[] { 1, -1 })
                            {
                                Vec2 q = rv.path[i] + new Vec2(-f0.y, f0.x) * (dd * sg);
                                if (world.HeightAt(q) > rv.level[i] + 0.25f && !world.IsWaterAt(q)) { dry = dd; side = sg; break; }
                            }
                        if (dry < 0f) continue;
                        bd = d; flow = f0 * side; level = rv.level[i];
                        bank = rv.path[i] + new Vec2(-flow.y, flow.x) * (dry - 2f);
                    }
                if (bd < 2500f)
                {
                    Vec2 across = new Vec2(-flow.y, flow.x);
                    var m = new GameObject("WaterMill"); m.transform.SetParent(parent, false);
                    m.transform.SetPositionAndRotation(new Vector3(bank.x, level, bank.y), Quaternion.LookRotation(new Vector3(flow.x, 0, flow.y)));
                    var house = new GameObject("House"); house.transform.SetParent(m.transform, false);
                    house.transform.localPosition = new Vector3(-3.2f, Mathf.Max(0f, world.HeightAt(bank + across * 3.2f) - level), 0);      // local +x points out over the river (across is to the land)
                    LPart(house.transform, PrimitiveType.Cube, Stone, new Vector3(0, 1.6f, 0), new Vector3(4f, 3.2f, 5f));
                    LPart(house.transform, PrimitiveType.Cube, Stone, new Vector3(0, -1.6f, 0), new Vector3(4.1f, 3.2f, 5.1f));      // footing down into the bank
                    LPart(house.transform, PrimitiveType.Cube, StructureVisuals.Mat("thatch_roof_angled", 2.2f, new Color(0.95f, 0.9f, 0.8f)), new Vector3(0, 3.6f, 0), new Vector3(4.6f, 0.9f, 5.6f));
                    var hub = new GameObject("MillWheel"); hub.transform.SetParent(m.transform, false);
                    hub.transform.localPosition = new Vector3(1.4f, 0.9f, 0);      // the wheel out in the current
                    LPart(hub.transform, PrimitiveType.Cylinder, Wood, Vector3.zero, new Vector3(0.3f, 1.1f, 0.3f), new Vector3(0, 0, 90));
                    for (int k = 0; k < 10; k++)
                    {
                        var arm = new GameObject("Paddle"); arm.transform.SetParent(hub.transform, false);
                        arm.transform.localRotation = Quaternion.Euler(k * 36f, 0, 0);
                        LPart(arm.transform, PrimitiveType.Cube, Planks, new Vector3(0, 1.25f, 0), new Vector3(0.9f, 0.08f, 0.5f));
                        LPart(arm.transform, PrimitiveType.Cube, Wood, new Vector3(0, 0.65f, 0), new Vector3(0.08f, 1.3f, 0.08f));
                    }
                    var sp = hub.AddComponent<Spinner>(); sp.axis = Vector3.right; sp.degreesPerSecond = 30f;
                    // the rims either side holding the paddles, the axle into the wall
                    foreach (float side in new[] { -0.48f, 0.48f })
                        for (int k = 0; k < 20; k++)
                        {
                            var rim = new GameObject("Rim"); rim.transform.SetParent(hub.transform, false);
                            rim.transform.localRotation = Quaternion.Euler(k * 18f + 9f, 0, 0);
                            LPart(rim.transform, PrimitiveType.Cube, Wood, new Vector3(side, 1.5f, 0), new Vector3(0.07f, 0.1f, 0.5f));
                        }
                    LPart(m.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.1f, 0.9f, 0), new Vector3(0.16f, 1.3f, 0.16f), new Vector3(0, 0, 90));
                    // water thrown up where the paddles bite, dripping off them as they rise
                    var spray = Puff(m.transform, new Vector3(1.4f, 0.05f, 0.9f), 0.35f, new Color(0.92f, 0.95f, 1f, 0.55f), 22f);
                    var smn = spray.main; smn.startLifetime = 0.9f; smn.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f); smn.gravityModifier = 0.9f; smn.maxParticles = 120;
                    var ssh = spray.shape; ssh.angle = 35f;
                    // a door and a window in the mill house, sacks of flour stacked by the door
                    var dark = StructureVisuals.Mat("rough_wood", 1f, new Color(0.06f, 0.05f, 0.04f));
                    LPart(house.transform, PrimitiveType.Cube, dark, new Vector3(0, 1.0f, -2.52f), new Vector3(1.1f, 2f, 0.06f));
                    LPart(house.transform, PrimitiveType.Cube, dark, new Vector3(2.02f, 2.0f, 0.8f), new Vector3(0.06f, 0.7f, 0.8f));
                    var sack = StructureVisuals.Mat("rough_wood", 1f, new Color(0.85f, 0.8f, 0.68f));
                    for (int k = 0; k < 5; k++)
                        LPart(house.transform, PrimitiveType.Capsule, sack, new Vector3(-1.0f - (k % 3) * 0.55f, 0.32f + (k / 3) * 0.45f, -3.1f), new Vector3(0.45f, 0.35f, 0.45f), new Vector3(90, 0, 0));
                    var miller = house.gameObject.AddComponent<MillerWork>();
                    miller.door = new Vector3(0, 0, -2.9f); miller.pile = new Vector3(-4.2f, 0, -4.2f);      // the pile on the landward side
                    MillAt = m.transform;
                }
            }
        }

        public static Transform MillAt;

        internal static ParticleSystem Puff(Transform parent, Vector3 localPos, float size, Color col, float rate)
        {
            var ps = new GameObject("Steam").AddComponent<ParticleSystem>();
            ps.transform.SetParent(parent, false); ps.transform.localPosition = localPos; ps.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var m = ps.main; m.startLifetime = 5f; m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f); m.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            m.startColor = col; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 250;
            var e = ps.emission; e.rateOverTime = rate;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 3f));
            var c = ps.colorOverLifetime; c.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(col.a, 0), new GradientAlphaKey(0, 1) });
            c.color = g;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = WorldView.SmokeParticleMaterial;
            return ps;
        }

        /// <summary>The end of the journey: a puffing locomotive running on a short line from the works to the shore, a paddle
        /// steamer circling off the coast, and (with electricity) lamps that light the paths at night.</summary>
        void SteamAge(Transform parent, Tribe t, int n, bool electric)
        {
            Vec2 home = t.home;
            // where the shore is
            Vec2 shore = home; float best = float.MaxValue; Vec2 dirSea = new Vec2(1, 0);
            for (int i = 0; i < 64; i++)
            {
                float a = i / 64f * Mathf.PI * 2f;
                for (float d = 30f; d < 1200f; d += 10f)
                {
                    Vec2 q = home + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    if (world.IsWaterAt(q)) { if (d < best) { best = d; shore = home + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (d - 12f); dirSea = new Vec2(Mathf.Cos(a), Mathf.Sin(a)); } break; }
                }
            }
            if (best < 1200f)
            {
                // the railway: sleepers and two iron rails laid over the ground from the camp to the landing
                // start beyond the last house near the line, so the rails never run through one
                float from = 35f, far = Vec2.Dist(home, shore);
                foreach (var st in world.structures)
                {
                    if (st.kind == StructureKind.Grave || st.kind == StructureKind.Painting) continue;
                    var rel = st.pos - home; float along = rel.x * dirSea.x + rel.y * dirSea.y, lat = Mathf.Abs(rel.x * dirSea.y - rel.y * dirSea.x);
                    if (along > 0f && along < far && lat < 9f) from = Mathf.Max(from, along + 9f);
                }
                Vec2 start = home + dirSea * from, end = shore;
                float len = Vec2.Dist(start, end);
                if (len > 40f)
                {
                    var line = new GameObject("Railway"); line.transform.SetParent(parent, false);
                    Vec2 dir = (end - start) * (1f / len), side = new Vec2(-dir.y, dir.x);
                    var pts = new List<Vector3>();
                    for (float d = 0; d <= len; d += 0.9f)
                    {
                        Vec2 q = start + dir * d;
                        Vector3 g = Ground(q, 0.05f);
                        pts.Add(g);
                        var sl = LPart(line.transform, PrimitiveType.Cube, Wood, Vector3.zero, new Vector3(2.2f, 0.12f, 0.25f));
                        sl.transform.SetPositionAndRotation(g, Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)));
                    }
                    for (int s2 = -1; s2 <= 1; s2 += 2)
                        for (int i = 1; i < pts.Count; i++)
                        {
                            Vector3 off = new Vector3(side.x, 0, side.y) * 0.72f * s2;
                            Vector3 a0 = pts[i - 1] + off + Vector3.up * 0.1f, a1 = pts[i] + off + Vector3.up * 0.1f;
                            var r = LPart(line.transform, PrimitiveType.Cube, IronMat, Vector3.zero, new Vector3(0.08f, 0.1f, Vector3.Distance(a0, a1) + 0.02f));
                            r.transform.SetPositionAndRotation((a0 + a1) * 0.5f, Quaternion.LookRotation(a1 - a0));
                        }
                    // the engine: boiler, cab, chimney and wheels, shuttling up and down the line
                    var loco = new GameObject("Locomotive"); loco.transform.SetParent(parent, false);
                    var body = new GameObject("Body"); body.transform.SetParent(loco.transform, false);
                    var black = StructureVisuals.Mat("rusty_metal_02", 1f, new Color(0.18f, 0.18f, 0.2f), 0.4f);
                    LPart(body.transform, PrimitiveType.Cylinder, black, new Vector3(0, 1.25f, 0.5f), new Vector3(1.2f, 1.7f, 1.2f), new Vector3(90, 0, 0));
                    LPart(body.transform, PrimitiveType.Cube, black, new Vector3(0, 1.4f, -1.7f), new Vector3(1.7f, 1.9f, 1.4f));
                    LPart(body.transform, PrimitiveType.Cube, Planks, new Vector3(0, 2.45f, -1.7f), new Vector3(1.9f, 0.12f, 1.6f));
                    LPart(body.transform, PrimitiveType.Cylinder, black, new Vector3(0, 2.35f, 1.6f), new Vector3(0.35f, 0.55f, 0.35f));
                    LPart(body.transform, PrimitiveType.Cube, StructureVisuals.Mat("red_brick", 1f, new Color(0.55f, 0.12f, 0.1f)), new Vector3(0, 0.55f, 0), new Vector3(1.5f, 0.3f, 4.6f));
                    for (int w = 0; w < 3; w++) for (int s2 = -1; s2 <= 1; s2 += 2) Wheel(body.transform, new Vector3(s2 * 0.78f, 0.55f, 1.4f - w * 1.3f), 0.5f, true);
                    var smokeP = Puff(body.transform, new Vector3(0, 2.7f, 1.6f), 1.2f, new Color(0.25f, 0.25f, 0.25f, 0.5f), 10f);
                    var sh = loco.AddComponent<Shuttle>(); sh.points = pts; sh.speed = 6f;
                    Railway.Lines.Clear(); Railway.Lines.Add(pts);
                }
                // the paddle steamer, circling off the coast
                Vec2 c = shore + dirSea * 90f;
                if (world.IsWaterAt(c))
                {
                    var boat = new GameObject("Steamer"); boat.transform.SetParent(parent, false);
                    var hull = new GameObject("Hull"); hull.transform.SetParent(boat.transform, false);
                    LPart(hull.transform, PrimitiveType.Sphere, StructureVisuals.Mat("rusty_metal_02", 1f, new Color(0.15f, 0.15f, 0.17f), 0.3f), new Vector3(0, 0.3f, 0), new Vector3(4.2f, 1.6f, 16f));
                    LPart(hull.transform, PrimitiveType.Cube, Planks, new Vector3(0, 1f, 0), new Vector3(3.6f, 0.15f, 13f));
                    LPart(hull.transform, PrimitiveType.Cube, Linen, new Vector3(0, 1.9f, -1.5f), new Vector3(2.6f, 1.6f, 5f));
                    LPart(hull.transform, PrimitiveType.Cylinder, StructureVisuals.Mat("red_brick", 1f, new Color(0.6f, 0.1f, 0.08f)), new Vector3(0, 4f, 1f), new Vector3(0.7f, 1.6f, 0.7f));
                    for (int s2 = -1; s2 <= 1; s2 += 2)
                    {
                        var wheel = new GameObject("Paddle"); wheel.transform.SetParent(hull.transform, false); wheel.transform.localPosition = new Vector3(s2 * 2.3f, 0.9f, 0.5f);
                        for (int k = 0; k < 8; k++) { var arm = new GameObject("Blade"); arm.transform.SetParent(wheel.transform, false); arm.transform.localRotation = Quaternion.Euler(k * 45f, 0, 0); LPart(arm.transform, PrimitiveType.Cube, Wood, new Vector3(0, 1.1f, 0), new Vector3(0.5f, 0.08f, 0.7f)); }
                        var sp = wheel.AddComponent<Spinner>(); sp.axis = Vector3.right; sp.degreesPerSecond = 90f;
                    }
                    Puff(hull.transform, new Vector3(0, 5.8f, 1f), 1.6f, new Color(0.22f, 0.22f, 0.22f, 0.5f), 8f);
                    var loop = boat.AddComponent<Circler>(); loop.centre = new Vector3(c.x, World.SeaLevel + 0.1f, c.y); loop.radius = 60f; loop.speed = 4f;
                }
            }
            if (electric)
            {
                // lamp posts around the camp paths, glowing after dark
                int lamps = 6 + Mathf.Min(10, n / 6);
                for (int i = 0; i < lamps; i++)
                {
                    float a = i / (float)lamps * Mathf.PI * 2f;
                    Vec2 q = home + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * 26f;
                    if (!world.IsWalkable(q)) continue;
                    var post = Local(parent, "Lamp", q, 0f, 0f);
                    LPart(post.transform, PrimitiveType.Cylinder, IronMat, new Vector3(0, 1.8f, 0), new Vector3(0.12f, 1.8f, 0.12f));
                    var glass = LPart(post.transform, PrimitiveType.Sphere, Linen, new Vector3(0, 3.7f, 0), Vector3.one * 0.45f);
                    var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(post.transform, false); l.transform.localPosition = new Vector3(0, 3.6f, 0);
                    l.type = LightType.Point; l.color = new Color(1f, 0.85f, 0.6f); l.range = 14f; l.intensity = 0f; l.shadows = LightShadows.None;
                    post.AddComponent<NightLamp>().lamp = l;
                }
            }
        }

        GameObject BuildCamp(Tribe t, int n, bool pen, bool dry, bool fish, bool hide, bool pots, bool boats)
        {
            var go = new GameObject("Camp " + t.name);
            go.transform.SetParent(transform, false);
            Vec2 home = t.home;
            var rnd = new System.Random(t.id * 7 + 3);
            Vec2 Spot(float dist, float ang) { var q = home + new Vec2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist; return world.IsWalkable(q) && !world.InCave(q) ? q : home + new Vec2(Mathf.Cos(ang + 1f), Mathf.Sin(ang + 1f)) * (dist + 4f); }

            // the everyday camp from the first days: firewood stacked near the fire, skins to sit and sleep on round it,
            // a bark basket of gathered berries, a knapping stone with its flakes, a heap of bones and an antler
            {
                var hideM = StructureVisuals.Mat("clay_plaster", 1.2f, new Color(0.62f, 0.48f, 0.34f));
                var stoneM = StructureVisuals.Mat("clay_plaster", 1.5f, new Color(0.52f, 0.5f, 0.47f));
                var barkM = StructureVisuals.Mat("rough_wood", 1f, new Color(0.45f, 0.33f, 0.22f));
                var boneM = StructureVisuals.Mat("clay_plaster", 1f, new Color(0.86f, 0.82f, 0.72f));
                Vec2 wp = Spot(5.5f, 0.6f);
                int logs = Mathf.Clamp(t.woodpile / 3, 4, 14);
                float wyaw = (float)rnd.NextDouble() * 360f;
                for (int i = 0; i < logs; i++)
                {
                    int row = i / 5, col = i % 5;
                    var off = RotV(Quaternion.Euler(0, wyaw, 0), (col - 2) * 0.17f + row * 0.08f);
                    Part(go.transform, PrimitiveType.Cylinder, Wood, Ground(wp + off, 0.08f + row * 0.15f), new Vector3(0.11f + (i % 3) * 0.015f, 0.55f + (i % 4) * 0.06f, 0.11f), Quaternion.Euler(90f, wyaw + 90f + (i % 3 - 1) * 4f, 0f));
                }
                int skins = Mathf.Clamp(n / 2, 2, 6);
                for (int i = 0; i < skins; i++)
                {
                    float ang = 0.9f + i * (Mathf.PI * 2f / skins) * 0.55f;
                    Vec2 q = Spot(3.4f + (i % 2) * 0.5f, ang);
                    Part(go.transform, PrimitiveType.Cylinder, hideM, Ground(q, 0.02f), new Vector3(1.0f + (i % 3) * 0.15f, 0.012f, 0.7f), Quaternion.Euler(0f, ang * Mathf.Rad2Deg, 0f));
                }
                Vec2 bq = Spot(4.2f, 2.7f);
                Part(go.transform, PrimitiveType.Cylinder, barkM, Ground(bq, 0.12f), new Vector3(0.38f, 0.12f, 0.38f), Quaternion.identity);
                for (int i = 0; i < 9; i++)
                {
                    var o = new Vec2(((i * 37) % 7 - 3) * 0.04f, ((i * 53) % 7 - 3) * 0.04f);
                    Part(go.transform, PrimitiveType.Sphere, i % 3 == 0 ? Flesh : StructureVisuals.Mat("clay_plaster", 0.5f, new Color(0.18f, 0.16f, 0.35f)), Ground(bq + o, 0.25f), Vector3.one * 0.055f, Quaternion.identity);
                }
                Vec2 kq = Spot(6.5f, 4.1f);
                Part(go.transform, PrimitiveType.Sphere, stoneM, Ground(kq, 0.1f), new Vector3(0.55f, 0.28f, 0.48f), Quaternion.Euler(0f, 30f, 0f));
                for (int i = 0; i < 7; i++)
                {
                    var o = new Vec2(Mathf.Cos(i * 1.7f) * (0.35f + (i % 3) * 0.12f), Mathf.Sin(i * 1.7f) * (0.35f + (i % 3) * 0.12f));
                    Part(go.transform, PrimitiveType.Cube, stoneM, Ground(kq + o, 0.01f), new Vector3(0.05f, 0.01f, 0.035f), Quaternion.Euler(0f, i * 47f, 0f));
                }
                Vec2 hq = Spot(8.5f, 5.0f);
                for (int i = 0; i < 6; i++)
                    Part(go.transform, PrimitiveType.Capsule, boneM, Ground(hq + new Vec2((i % 3 - 1) * 0.2f, (i / 3) * 0.18f), 0.04f), new Vector3(0.05f, 0.18f, 0.05f), Quaternion.Euler(90f, i * 61f, 0f));
                Part(go.transform, PrimitiveType.Cylinder, boneM, Ground(hq + new Vec2(0.3f, 0.3f), 0.12f), new Vector3(0.04f, 0.3f, 0.04f), Quaternion.Euler(70f, 20f, 15f));
            }
            if (pen)
            {
                // the tame herd grazes around home + (40, 25): a round pen with a gate towards the huts
                Vec2 c = home + new Vec2(40, 25);
                float r = 12f + Mathf.Min(14f, n * 0.4f);
                var loop = new List<Vec2>();
                int seg = Mathf.CeilToInt(2 * Mathf.PI * r / 2.4f);
                for (int i = 0; i < seg; i++) { float a = i * 2 * Mathf.PI / seg; loop.Add(c + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
                int gate = Mathf.RoundToInt((Mathf.Atan2(home.y - c.y, home.x - c.x) + 2 * Mathf.PI) % (2 * Mathf.PI) / (2 * Mathf.PI) * seg) % seg;
                Fence(go.transform, loop, gate);
            }
            if (dry || fish)
            {
                // A-frame racks hung with strips of meat or split fish, drying in the wind and smoke
                int racks = 1 + Mathf.Min(3, n / 8);
                for (int i = 0; i < racks; i++)
                {
                    Vec2 p = Spot(9f + i * 3.2f, 2.2f + i * 0.35f);
                    Vec2 dir = new Vec2(Mathf.Cos(1.3f + i), Mathf.Sin(1.3f + i)), side = new Vec2(-dir.y, dir.x);
                    Vec2 a = p - side * 1.4f, b = p + side * 1.4f;
                    foreach (var end in new[] { a, b })
                    {
                        Rail(go.transform, end - dir * 0.45f, end, 0.75f, 0.05f, Wood);
                        Rail(go.transform, end + dir * 0.45f, end, 0.75f, 0.05f, Wood);
                    }
                    Rail(go.transform, a, b, 1.45f, 0.04f, Wood);
                    for (int k = 0; k < 7; k++)
                    {
                        Vec2 q = a + (b - a) * ((k + 0.5f) / 7f);
                        bool isFish = fish && (k + i) % 2 == 0;
                        Part(go.transform, PrimitiveType.Cube, isFish ? FishMat : Flesh, Ground(q, 1.2f), isFish ? new Vector3(0.12f, 0.45f, 0.03f) : new Vector3(0.09f, 0.5f, 0.02f),
                             Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)) * Quaternion.Euler(0, 0, rnd.Next(-8, 8)));
                    }
                }
            }
            if (hide)
            {
                // a hide stretched on a square frame to dry, propped against two poles
                Vec2 p = Spot(7.5f, 4.1f);
                var frame = new GameObject("HideFrame"); frame.transform.SetParent(go.transform, false);
                frame.transform.SetPositionAndRotation(Ground(p, 0.9f), Quaternion.Euler(-18f, rnd.Next(0, 360), 0));
                var f = frame.transform;
                for (int k = 0; k < 4; k++)
                {
                    var bar = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(bar.GetComponent<Collider>());
                    bar.transform.SetParent(f, false);
                    bar.transform.localPosition = k < 2 ? new Vector3(k == 0 ? -0.8f : 0.8f, 0, 0) : new Vector3(0, k == 2 ? -0.8f : 0.8f, 0);
                    bar.transform.localRotation = k < 2 ? Quaternion.identity : Quaternion.Euler(0, 0, 90);
                    bar.transform.localScale = new Vector3(0.06f, 0.9f, 0.06f);
                    bar.GetComponent<MeshRenderer>().sharedMaterial = Wood;
                }
                var skin = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(skin.GetComponent<Collider>());
                skin.transform.SetParent(f, false); skin.transform.localScale = new Vector3(1.35f, 1.3f, 0.02f);
                skin.GetComponent<MeshRenderer>().sharedMaterial = Hide;
            }
            if (pots)
            {
                // storage jars by the huts and the fire, more as the camp grows
                int jars = 3 + Mathf.Min(12, n / 3);
                var pm = ToolMeshes.Pot();
                for (int i = 0; i < jars; i++)
                {
                    Vec2 p = Spot(5f + (i % 4) * 1.1f + rnd.Next(0, 3), 5.2f + i * 0.21f);
                    var j = new GameObject("Jar"); j.transform.SetParent(go.transform, false);
                    j.transform.SetPositionAndRotation(Ground(p, 0.18f * (2.2f + (i % 3) * 0.6f) * 0.5f), Quaternion.Euler(0, rnd.Next(0, 360), 0));
                    j.transform.localScale = Vector3.one * (2.2f + (i % 3) * 0.6f);
                    j.AddComponent<MeshFilter>().sharedMesh = pm;
                    var r = j.AddComponent<MeshRenderer>(); r.sharedMaterial = VertexColour();
                }
            }
            if (boats)
            {
                // dugouts pulled up on the nearest beach, bows towards the water
                Vec2 shore = home; bool found = false; float best = float.MaxValue; Vec2 sea = home;
                for (int i = 0; i < 64 && !found; i++)
                {
                    float a = i / 64f * Mathf.PI * 2f;
                    for (float d = 30f; d < 700f; d += 10f)
                    {
                        Vec2 q = home + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                        if (world.IsWaterAt(q)) { if (d < best) { best = d; shore = home + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (d - 6f); sea = q; } break; }
                    }
                }
                if (best < 700f)
                {
                    Vec2 toSea = (sea - shore).Normalized, side = new Vec2(-toSea.y, toSea.x);
                    int count = 1 + Mathf.Min(4, n / 8);
                    var cm = ToolMeshes.Canoe();
                    for (int i = 0; i < count; i++)
                    {
                        Vec2 p = shore + side * ((i - (count - 1) * 0.5f) * 1.6f) - toSea * (i % 2) * 1.2f;
                        var b = new GameObject("Dugout"); b.transform.SetParent(go.transform, false);
                        b.transform.SetPositionAndRotation(Ground(p, 0.32f), Quaternion.LookRotation(new Vector3(toSea.x, 0, toSea.y)) * Quaternion.Euler(0, rnd.Next(-12, 12), rnd.Next(-6, 6)));
                        b.AddComponent<MeshFilter>().sharedMesh = cm;
                        b.AddComponent<MeshRenderer>().sharedMaterial = StructureVisuals.Mat("rough_wood", 1.2f, new Color(0.75f, 0.6f, 0.45f));
                    }
                    // by day, when the weather allows, some of them are out on the water with a fisher in each
                    if (fish)
                    {
                        var fleet = new GameObject("Fishing boats"); fleet.transform.SetParent(go.transform, false);
                        fleet.AddComponent<FishingTrip>();
                        int outCount = Mathf.Min(3, count);
                        var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
                        for (int i = 0; i < outCount; i++)
                        {
                            Vec2 q = sea + toSea * (50f + i * 35f) + side * ((i - 1) * 40f + rnd.Next(-10, 10));
                            if (!world.IsWaterAt(q)) continue;
                            var bt = new GameObject("Fishing dugout"); bt.transform.SetParent(fleet.transform, false);
                            bt.transform.SetPositionAndRotation(new Vector3(q.x, World.SeaLevel + world.seaRise - 0.05f, q.y), Quaternion.Euler(0, rnd.Next(0, 360), 0));
                            bt.AddComponent<MeshFilter>().sharedMesh = cm;
                            bt.AddComponent<MeshRenderer>().sharedMaterial = StructureVisuals.Mat("rough_wood", 1.2f, new Color(0.75f, 0.6f, 0.45f));
                            bt.AddComponent<Bob>();
                            var fisher = cv != null ? cv.MakeExtra(t.id * 77 + i, (int)t.era, bt.transform) : null;
                            if (fisher != null)
                            {
                                fisher.transform.localPosition = new Vector3(0, 0.15f, -0.3f);
                                fisher.transform.localRotation = Quaternion.Euler(0, i % 2 == 0 ? 90f : -90f, 0);
                                cv.PlayExtra(fisher, "Sitting_Idle_Loop", i * 0.4f);
                            }
                        }
                    }
                }
            }
            return go;
        }
    }

    /// <summary>The village's fishing boats are out from dawn to mid-afternoon, but not in a storm or at night.</summary>
    public class FishingTrip : MonoBehaviour
    {
        float next;
        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 2f;
            var sim = EvolutionGame.Instance != null ? EvolutionGame.Instance.Sim : null; if (sim == null) return;
            var w = sim.world; float h = w.HourOfDay;
            bool outAtSea = h > 5.5f && h < 15f && !w.storm && w.wind < 0.75f;
            foreach (Transform c in transform) if (c.gameObject.activeSelf != outAtSea) c.gameObject.SetActive(outAtSea);
        }
    }

    /// <summary>A boat riding the swell.</summary>
    /// <summary>A hen scratching about: short runs to a new spot near where it lives, then pecking at the ground.</summary>
    /// <summary>Flames that lick up and die back, with their light.</summary>
    public class BurnFlicker : MonoBehaviour
    {
        public readonly List<Transform> parts = new List<Transform>(); public Light light;
        readonly List<Vector3> rest = new List<Vector3>();
        void Update()
        {
            if (rest.Count != parts.Count) { rest.Clear(); foreach (var p in parts) rest.Add(p.localScale); }
            float t = Time.time;
            for (int i = 0; i < parts.Count; i++)
            {
                float n = Mathf.PerlinNoise(t * 4f + i * 3.1f, i);
                parts[i].localScale = new Vector3(rest[i].x * (0.85f + n * 0.3f), rest[i].y * (0.7f + n * 0.6f), rest[i].z * (0.85f + n * 0.3f));
            }
            if (light != null) light.intensity = 2f + Mathf.PerlinNoise(t * 6f, 0.5f) * 1.5f;
        }
    }

    public class Pecker : MonoBehaviour
    {
        public Vector3 home; public float range = 4f; public World world;
        Vector3 to; float next, peck; Transform head;
        void Start() { to = transform.position; head = transform.childCount > 0 ? transform.GetChild(0) : null; next = Time.time + Random.Range(0f, 3f); }
        void Update()
        {
            if (Time.time > next)
            {
                next = Time.time + Random.Range(1.5f, 4.5f);
                var d = Random.insideUnitCircle * range; to = home + new Vector3(d.x, 0, d.y);
                if (world != null) to.y = world.HeightAt(new Vec2(to.x, to.z)) + 0.02f;
            }
            var v = to - transform.position; v.y = 0;
            if (v.sqrMagnitude > 0.01f)
            {
                transform.position += v.normalized * Mathf.Min(v.magnitude, Time.deltaTime * 0.9f);
                if (world != null) { var p = transform.position; p.y = world.HeightAt(new Vec2(p.x, p.z)) + 0.02f; transform.position = p; }
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(v), Time.deltaTime * 6f);
                peck = 0f;
            }
            else peck += Time.deltaTime;
            if (head != null) head.localRotation = Quaternion.Euler(v.sqrMagnitude > 0.01f ? 0f : Mathf.Max(0f, Mathf.Sin(peck * 9f)) * 55f, 0, 0);
        }
    }

    public class Bob : MonoBehaviour
    {
        Vector3 basePos; Quaternion baseRot; float seed;
        void Start() { basePos = transform.position; baseRot = transform.rotation; seed = basePos.x * 0.13f; }
        void Update()
        {
            float t = Time.time + seed;
            transform.SetPositionAndRotation(basePos + Vector3.up * Mathf.Sin(t * 0.9f) * 0.12f, baseRot * Quaternion.Euler(Mathf.Sin(t * 0.7f) * 2.5f, 0, Mathf.Sin(t * 0.8f) * 4f));
        }
    }

    /// <summary>Moves back and forth along a line of points at a steady speed, slowing at the ends (a train on its line).</summary>
    public class Shuttle : MonoBehaviour
    {
        public List<Vector3> points; public float speed = 5f;
        float dist, total; int dirSign = 1; float wait; AudioSource chug;
        void Start() { for (int i = 1; i < points.Count; i++) total += Vector3.Distance(points[i - 1], points[i]); chug = AudioManager.Spatial(gameObject, SfxSynth.Train(), 15f, 350f); }
        void Update()
        {
            if (points == null || points.Count < 2) return;
            if (chug != null) chug.volume = (wait > 0f ? 0.15f : 0.8f) * AudioManager.Level;
            if (wait > 0f) { wait -= Time.deltaTime; return; }
            float ends = Mathf.Min(dist, total - dist);
            float v = speed * Mathf.Clamp(ends / 12f, 0.15f, 1f);
            dist += dirSign * v * Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f);
            if (dist >= total) { dist = total; dirSign = -1; wait = 20f; }
            if (dist <= 0f) { dist = 0f; dirSign = 1; wait = 20f; }
            float left = dist; int i = 1;
            while (i < points.Count - 1 && left > Vector3.Distance(points[i - 1], points[i])) { left -= Vector3.Distance(points[i - 1], points[i]); i++; }
            Vector3 a = points[i - 1], b = points[i];
            float seg = Mathf.Max(0.01f, Vector3.Distance(a, b));
            transform.position = Vector3.Lerp(a, b, Mathf.Clamp01(left / seg)) + Vector3.up * 0.15f;
            transform.rotation = Quaternion.LookRotation((b - a).normalized * dirSign);
        }
    }

    /// <summary>Sails in a slow circle (the steamer off the coast).</summary>
    public class Circler : MonoBehaviour
    {
        public Vector3 centre; public float radius = 50f, speed = 4f;
        float ang;
        void Update()
        {
            ang += speed / radius * Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f);
            Vector3 p = centre + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * radius;
            transform.position = p + Vector3.up * Mathf.Sin(Time.time * 0.8f) * 0.15f;
            transform.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(ang), 0, Mathf.Cos(ang)));
        }
    }

    /// <summary>Electric lamps light up at dusk and go out at dawn.</summary>
    public class NightLamp : MonoBehaviour
    {
        public Light lamp;
        void Update()
        {
            var g = EvolutionGame.Instance;
            if (lamp == null || g == null || g.Sim == null) return;
            float h = g.Sim.world.HourOfDay;
            lamp.intensity = h > 19.5f || h < 5.5f ? 1.6f : 0f;
        }
    }
}
namespace Evolution.Game
{
    /// <summary>
    /// A sailing boat that goes out fishing: at first light the furled sail is set and she stands out to sea, works the
    /// grounds a few hundred metres off in slow loops, and comes home to her mooring before dusk. Rocks on the swell.
    /// </summary>
    public class FishingBoat : MonoBehaviour
    {
        public Vector3 seaDir = Vector3.forward; public float seed;
        Vector3 mooring; Quaternion mooringRot; bool init; Transform furled, setSail;
        Vector3 pos; float yaw, speed; float loop; bool snapped;
        public static int Out; public static Transform FirstOut; public static bool TestOut; static int lastFrame;

        void Update()
        {
            var g = EvolutionGame.Instance;
            if (g == null || g.Sim == null) return;
            var world = g.Sim.world;
            if (!init)
            {
                init = true; mooring = transform.position; mooringRot = transform.rotation; pos = mooring; yaw = transform.eulerAngles.y;
                foreach (Transform c in transform) { if (c.name == "Sail set") setSail = c; }
                foreach (Transform c in transform) if (c.localPosition.y > 5.3f && c.localPosition.y < 5.5f) furled = c;
            }
            float dt = Kit.Dt, h = world.HourOfDay;
            bool fishingTime = TestOut || (h > 6.5f + seed % 1f && h < 16.5f && !world.storm && world.wind < 0.8f);
            Vector3 grounds = mooring + seaDir * (160f + (seed * 37f) % 140f) + Vector3.Cross(Vector3.up, seaDir) * ((seed * 53f) % 120f - 60f);
            Vector3 goal;
            if (TestOut && !snapped) { snapped = true; pos = grounds - seaDir * 20f; speed = 2f; yaw = Mathf.Atan2(seaDir.x, seaDir.z) * Mathf.Rad2Deg; }
            if (fishingTime)
            {
                // out to the grounds, then slow circles there
                if ((pos - grounds).sqrMagnitude > 40f * 40f) goal = grounds;
                else { loop += dt * 0.05f; goal = grounds + new Vector3(Mathf.Cos(loop + seed), 0, Mathf.Sin(loop + seed)) * 35f; }
            }
            else goal = mooring;
            Vector3 d = goal - pos; d.y = 0f;
            float dist = d.magnitude;
            bool atMooring = !fishingTime && dist < 2f;
            if (atMooring) { pos = mooring; speed = 0f; yaw = Mathf.MoveTowardsAngle(yaw, mooringRot.eulerAngles.y, 20f * dt); }
            else
            {
                float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                yaw = Mathf.MoveTowardsAngle(yaw, want, 12f * dt);
                speed = Mathf.MoveTowards(speed, Mathf.Min(2.6f, dist * 0.2f + 0.3f), 0.3f * dt);
                pos += Quaternion.Euler(0, yaw, 0) * Vector3.forward * speed * dt;
                // keep to open water
                if (!world.IsWaterAt(new Vec2(pos.x, pos.z)) && !fishingTime) pos = Vector3.MoveTowards(pos, mooring, speed * dt);
            }
            if (setSail != null) setSail.gameObject.SetActive(!atMooring);
            if (furled != null) furled.gameObject.SetActive(atMooring);
            if (lastFrame != Time.frameCount) { lastFrame = Time.frameCount; Out = 0; }
            if (!atMooring) { Out++; if (FirstOut == null) FirstOut = transform; }
            float t = Time.time + seed * 3f;
            float heel = atMooring ? 0f : Mathf.Clamp(speed * 3f, 0f, 9f);
            transform.SetPositionAndRotation(new Vector3(pos.x, World.SeaLevel + (atMooring ? 0.15f : 0.4f) + Mathf.Sin(t * 0.9f) * 0.12f, pos.z),
                Quaternion.Euler(Mathf.Sin(t * 0.7f) * 2.5f, yaw, Mathf.Sin(t * 0.8f) * 4f + heel));
        }

    }

    /// <summary>
    /// The smith at work by day: hammer rising and falling on the anvil, a burst of sparks and a clang at each blow,
    /// now and then a turn to the hearth.
    /// </summary>
    public class SmithWork : MonoBehaviour
    {
        GameObject smith; ParticleSystem sparks; float next; bool tried;
        public static int Working; public static Vector3 FirstSmith; public static bool TestWork; static int lastFrame;
        static AudioClip[] clangs;

        void Update()
        {
            var g = EvolutionGame.Instance;
            if (g == null || g.Sim == null) return;
            var cam = Camera.main;
            float h = g.Sim.world.HourOfDay;
            bool day = TestWork || (h > 7.5f && h < 17.5f);
            bool near = cam != null && (cam.transform.position - transform.position).sqrMagnitude < 120f * 120f;
            if (!tried && near && day && g.Creatures != null)
            {
                tried = true;
                smith = g.Creatures.MakeExtra((int)(transform.position.x * 7f), 3, transform);
                if (smith != null)
                {
                    smith.transform.localPosition = new Vector3(1.4f, 0f, 1.35f);
                    smith.transform.localRotation = Quaternion.Euler(0, 180f, 0);      // facing the anvil
                    g.Creatures.PlayExtra(smith, "TreeChopping_Loop", 0f, 0.8f);
                }
                sparks = VillageView.Puff(transform, new Vector3(1.4f, 0.75f, 0.6f), 0.05f, new Color(1f, 0.7f, 0.25f, 1f), 0f);
                var m = sparks.main; m.startLifetime = 0.5f; m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4.5f); m.gravityModifier = 1.2f; m.maxParticles = 200;
                m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
                var sh = sparks.shape; sh.angle = 60f;
                var r = sparks.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = CityView.Glow(new Color(1f, 0.6f, 0.2f) * 4f);
                sparks.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            }
            if (smith != null) smith.SetActive(day && near);
            if (smith == null || !day || !near) return;
            if (lastFrame != Time.frameCount) { lastFrame = Time.frameCount; Working = 0; }
            Working++; if (FirstSmith == Vector3.zero) FirstSmith = smith.transform.position;
            next -= Time.deltaTime;
            if (next <= 0f)
            {
                next = 0.95f;      // the chopping clip's swing at 0.8 speed
                if (sparks != null) sparks.Emit(18);
                if (clangs == null) clangs = new[] { SfxSynth.Anvil(0), SfxSynth.Anvil(1), SfxSynth.Anvil(2) };
                AudioManager.Instance?.PlaySynthAt(clangs[Random.Range(0, 3)], transform.position + transform.rotation * new Vector3(1.4f, 0.7f, 0.6f), 0.6f);
            }
        }

    }
}

namespace Evolution.Game
{
    /// <summary>The miller by day: carrying sacks of flour out of the mill door to the pile by the track and back.</summary>
    public class MillerWork : MonoBehaviour
    {
        public Vector3 door, pile;
        GameObject man, sack; bool tried; float u; int leg;
        void Update()
        {
            var g = EvolutionGame.Instance;
            if (g == null || g.Sim == null) return;
            var cam = Camera.main;
            float h = g.Sim.world.HourOfDay;
            bool day = SmithWork.TestWork || (h > 7f && h < 18f);
            bool near = cam != null && (cam.transform.position - transform.position).sqrMagnitude < 120f * 120f;
            if (!tried && near && day && g.Creatures != null)
            {
                tried = true;
                man = g.Creatures.MakeExtra((int)(transform.position.z * 11f), 4, transform);
                if (man != null)
                {
                    sack = GameObject.CreatePrimitive(PrimitiveType.Capsule); Destroy(sack.GetComponent<Collider>());
                    sack.transform.SetParent(man.transform, false); sack.transform.localPosition = new Vector3(0f, 1.15f, 0.32f);
                    sack.transform.localRotation = Quaternion.Euler(0, 0, 90); sack.transform.localScale = new Vector3(0.4f, 0.32f, 0.4f);
                    sack.GetComponent<MeshRenderer>().sharedMaterial = StructureVisuals.Mat("rough_wood", 1f, new Color(0.85f, 0.8f, 0.68f));
                }
            }
            if (man == null) return;
            man.SetActive(day && near);
            if (!day || !near) return;
            // out with a sack, back without; a short pause at each end
            float len = Vector3.Distance(door, pile);
            u += Time.deltaTime * 1.1f / len;
            if (u > 1.25f) { u = 0f; leg = 1 - leg; }
            float t = Mathf.Clamp01(u);
            Vector3 a = leg == 0 ? door : pile, b = leg == 0 ? pile : door;
            Vector3 p = Vector3.Lerp(a, b, t);
            var world = g.Sim.world;
            var wp = transform.TransformPoint(p);
            wp.y = world.HeightAt(new Vec2(wp.x, wp.z));
            man.transform.position = wp;
            man.transform.rotation = Quaternion.LookRotation(transform.TransformDirection(b - a));
            bool walking = u < 1f;
            if (sack != null) sack.SetActive(leg == 0);
            g.Creatures.PlayExtra(man, walking ? (leg == 0 ? "Walk_Carry_Loop" : "Walk_Loop") : "Idle_Loop", 0f, 1f);
            Working = Time.frameCount;
        }
        public static int Working;
    }
}
