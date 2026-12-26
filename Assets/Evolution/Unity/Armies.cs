using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Wars you can watch: a column of soldiers of the age marching two by two from one people to the other,
    /// the two lines meeting at the edge of the defenders' home, and the survivors walking back. Spears and round
    /// shields, bronze helmets from the bronze age, iron later, rifles from the age of engines.</summary>
    public class Armies : MonoBehaviour
    {
        Simulation sim; World world;
        Campaign shown; GameObject army; readonly List<GameObject> attackers = new List<GameObject>(), defenders = new List<GameObject>();
        float nextFight;
        public static int Marching, Fighting, Besieging, Tents, Ladders, Rams;
        readonly List<Transform> ladders = new List<Transform>(); Transform ram; Vector3 ramRest; Light campFire;
        public void Init(Simulation s) { sim = s; world = s.world; }

        void Update()
        {
            if (sim == null) return;
            var cam = Camera.main; if (cam == null) return;
            var cp = new Vec2(cam.transform.position.x, cam.transform.position.z);
            var c = sim.CampaignNear(cp, 700f);
            if (c != shown) { if (army != null) Destroy(army); attackers.Clear(); defenders.Clear(); ladders.Clear(); ram = null; shown = c; if (c != null) Build(c); }
            Marching = Fighting = Besieging = 0;
            if (shown == null || army == null) return;
            var head = sim.CampaignPos(shown, out int phase);
            var dir = (shown.to - shown.from).Normalized; if (phase == 2) dir = dir * -1f;
            var side = new Vec2(-dir.y, dir.x);
            var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
            int alive = phase == 2 ? Mathf.Max(2, attackers.Count * (shown.won ? 3 : 1) / 4) : attackers.Count;
            if (shown.siege && phase == 1) { Siege(cv); return; }
            if (army != null) foreach (Transform ch in army.transform) if (ch.name == "Siege") ch.gameObject.SetActive(false);
            for (int i = 0; i < attackers.Count; i++)
            {
                var s = attackers[i]; if (s == null) continue;
                bool fallen = phase == 2 && i >= alive;
                s.SetActive(!fallen);
                if (fallen) continue;
                Vec2 at; Vec2 face;
                if (phase == 1)
                {
                    // a line facing the defenders, a little ragged
                    at = shown.to - dir * 2.5f + side * ((i - attackers.Count / 2f) * 1.3f) + dir * Mathf.Sin(Time.time * 0.7f + i) * 0.4f;
                    face = dir;
                }
                else
                {
                    at = head - dir * (i / 2) * 1.8f + side * ((i % 2) * 1.2f - 0.6f);
                    face = dir;
                }
                s.transform.position = new Vector3(at.x, world.HeightAt(at), at.y);
                s.transform.rotation = Quaternion.LookRotation(new Vector3(face.x, 0, face.y));
                if (phase == 1) Fighting++; else Marching++;
            }
            for (int i = 0; i < defenders.Count; i++)
            {
                var d = defenders[i]; if (d == null) continue;
                d.SetActive(phase == 1);
                if (phase != 1) continue;
                var at = shown.to + dir * 1.2f + side * ((i - defenders.Count / 2f) * 1.3f);
                d.transform.position = new Vector3(at.x, world.HeightAt(at), at.y);
                d.transform.rotation = Quaternion.LookRotation(new Vector3(-dir.x, 0, -dir.y));
            }
            if (cv != null && Time.time > nextFight)
            {
                nextFight = Time.time + 1.4f;
                string clip = phase == 1 ? null : shown.era >= Era.IronAge ? "Walk_Formal_Loop" : "Walk_Loop";
                foreach (var s in attackers) if (s != null && s.activeSelf) cv.PlayExtra(s, clip ?? (Random.value < 0.5f ? "Sword_Attack" : "Push_Loop"), Random.value);
                foreach (var d in defenders) if (d != null && d.activeSelf) cv.PlayExtra(d, Random.value < 0.5f ? "Sword_Attack" : "Push_Loop", Random.value);
            }
        }

        /// <summary>A day before the walls: the attackers' tents and fire, the defenders up on the walls, ladders and a ram
        /// made ready, and in the last part of the day the assault.</summary>
        void Siege(CreatureView cv)
        {
            var def = sim.tribes[shown.defender];
            var home = def.home; float wr = sim.WallRadius(def);
            int walls = Mathf.Max(1, sim.Walls(def)); float top = walls == 2 ? 3.6f : 0f;
            var dir = (shown.to - shown.from).Normalized; var side = new Vec2(-dir.y, dir.x);
            float f = Mathf.Clamp01((world.minute - shown.arrive) / (float)Mathf.Max(1, shown.battleEnd - shown.arrive));
            bool assault = f > 0.82f;
            foreach (Transform ch in army.transform) if (ch.name == "Siege") ch.gameObject.SetActive(true);
            var wallPt = home - dir * wr;
            for (int i = 0; i < attackers.Count; i++)
            {
                var s = attackers[i]; if (s == null) continue; s.SetActive(true);
                Vec2 at, face;
                if (assault)
                {
                    // at the foot of the walls, round the ladders and the ram
                    at = wallPt - dir * (1.5f + (i % 3) * 1.1f) + side * ((i - attackers.Count / 2f) * 1.0f);
                    face = dir;
                }
                else
                {
                    // round the camp: some by the fire, some keeping watch on the walls
                    float a = i / (float)attackers.Count * Mathf.PI - Mathf.PI * 0.5f;
                    at = shown.to - dir * 10f + new Vec2(dir.x * Mathf.Cos(a) - side.x * Mathf.Sin(a), dir.y * Mathf.Cos(a) - side.y * Mathf.Sin(a)) * -(4f + (i % 3) * 2.2f);
                    face = i % 3 == 0 ? dir : (shown.to - dir * 10f - at).Normalized;
                }
                s.transform.position = new Vector3(at.x, world.HeightAt(at), at.y);
                if (face.x * face.x + face.y * face.y > 0.01f) s.transform.rotation = Quaternion.LookRotation(new Vector3(face.x, 0, face.y));
                Besieging++; if (assault) Fighting++;
            }
            for (int i = 0; i < defenders.Count; i++)
            {
                var d = defenders[i]; if (d == null) continue; d.SetActive(true);
                // spread along the wall facing the camp, up on the walk behind a stone wall, behind the stakes of a palisade
                var at = home - dir * (wr - 1.2f) + side * ((i - defenders.Count / 2f) * 2.2f);
                var n = (at - home).Normalized; at = home + n * (wr - (walls == 2 ? 0f : 1.2f));
                d.transform.position = new Vector3(at.x, world.HeightAt(at) + top, at.y);
                d.transform.rotation = Quaternion.LookRotation(new Vector3(n.x, 0, n.y));
            }
            if (ram != null)
            {
                float hit = assault ? Mathf.Max(0f, Mathf.Sin(Time.time * 2.2f)) : 0f;
                var rp = wallPt - dir * (assault ? 3.2f - hit * 1.2f : 14f);
                ram.position = new Vector3(rp.x, world.HeightAt(rp), rp.y);
                ram.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            }
            for (int i = 0; i < ladders.Count; i++)
            {
                var lp = wallPt + side * ((i - 1) * 5f) - dir * (assault ? 1.1f : 16f + i * 1.5f);
                float h = world.HeightAt(lp);
                ladders[i].position = new Vector3(lp.x, h, lp.y);
                ladders[i].position += Vector3.up * 0.05f;
                ladders[i].rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)) * Quaternion.Euler(assault ? -72f : 0f, 0, 0);
            }
            if (campFire != null) campFire.intensity = (world.IsDark ? 2.2f : 0.6f) * (0.85f + Mathf.PerlinNoise(Time.time * 3f, 0f) * 0.3f);
            if (cv != null && Time.time > nextFight)
            {
                nextFight = Time.time + 1.4f;
                for (int i = 0; i < attackers.Count; i++) { var s = attackers[i]; if (s != null) cv.PlayExtra(s, assault ? (Random.value < 0.5f ? "Sword_Attack" : "Push_Loop") : i % 3 == 0 ? "Idle_Loop" : "Sitting_Idle_Loop", Random.value); }
                foreach (var d in defenders) if (d != null) cv.PlayExtra(d, assault ? (Random.value < 0.5f ? "Sword_Attack" : "Push_Loop") : "Idle_Loop", Random.value);
            }
        }

        void BuildSiege(Campaign c)
        {
            var root = new GameObject("Siege"); root.transform.SetParent(army.transform, false);
            var dir = (c.to - c.from).Normalized; var side = new Vec2(-dir.y, dir.x);
            var canvas = StructureVisuals.Mat("clay_plaster", 1.5f, new Color(1.25f, 1.2f, 1.08f), 0.05f, "Building", 0.92f);
            var timber = StructureVisuals.Mat("rough_wood", 0.8f, new Color(0.72f, 0.6f, 0.47f));
            GameObject Prim(PrimitiveType t, Transform parent, Material m, Vector3 pos, Vector3 sc, Quaternion rot)
            {
                var g = GameObject.CreatePrimitive(t); Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = sc; g.transform.localRotation = rot;
                g.GetComponent<Renderer>().sharedMaterial = m; return g;
            }
            // the camp: ridge tents in a half ring behind the fire
            var campC = c.to - dir * 10f;
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 5f - 0.5f) * 2.4f;
                var q = campC - dir * (9f * Mathf.Cos(a)) + side * (9f * Mathf.Sin(a));
                var tent = new GameObject("Tent"); tent.transform.SetParent(root.transform, false);
                tent.transform.position = new Vector3(q.x, world.HeightAt(q), q.y);
                tent.transform.rotation = Quaternion.LookRotation(new Vector3((campC - q).x, 0, (campC - q).y));
                Prim(PrimitiveType.Cube, tent.transform, canvas, new Vector3(-0.62f, 0.75f, 0), new Vector3(0.05f, 1.75f, 2.6f), Quaternion.Euler(0, 0, -35f));
                Prim(PrimitiveType.Cube, tent.transform, canvas, new Vector3(0.62f, 0.75f, 0), new Vector3(0.05f, 1.75f, 2.6f), Quaternion.Euler(0, 0, 35f));
                Tents++;
            }
            var fire = new GameObject("CampFire"); fire.transform.SetParent(root.transform, false);
            fire.transform.position = new Vector3(campC.x, world.HeightAt(campC), campC.y);
            for (int k = 0; k < 5; k++) Prim(PrimitiveType.Cylinder, fire.transform, timber, new Vector3(0, 0.08f, 0), new Vector3(0.1f, 0.45f, 0.1f), Quaternion.Euler(80f, k * 72f, 0));
            Prim(PrimitiveType.Sphere, fire.transform, ArtLibrary.ColorMat(new Color(1f, 0.55f, 0.15f) * 2.5f, 0f), new Vector3(0, 0.3f, 0), new Vector3(0.5f, 0.6f, 0.5f), Quaternion.identity);
            var lgo = new GameObject("Light"); lgo.transform.SetParent(fire.transform, false); lgo.transform.localPosition = Vector3.up * 1.2f;
            campFire = lgo.AddComponent<Light>(); campFire.type = LightType.Point; campFire.color = new Color(1f, 0.62f, 0.3f); campFire.range = 14f;
            // ladders (two poles and rungs) and, from the iron age, a ram under a roof on wheels
            for (int i = 0; i < 3; i++)
            {
                var lad = new GameObject("Ladder"); lad.transform.SetParent(root.transform, false);
                for (int sgn = -1; sgn <= 1; sgn += 2) Prim(PrimitiveType.Cube, lad.transform, timber, new Vector3(sgn * 0.25f, 0, 2.4f), new Vector3(0.07f, 0.07f, 4.8f), Quaternion.identity);
                for (int r = 0; r < 12; r++) Prim(PrimitiveType.Cube, lad.transform, timber, new Vector3(0, 0, 0.3f + r * 0.38f), new Vector3(0.5f, 0.04f, 0.04f), Quaternion.identity);
                ladders.Add(lad.transform); Ladders++;
            }
            if (c.era >= Era.IronAge)
            {
                var r = new GameObject("Ram"); r.transform.SetParent(root.transform, false);
                Prim(PrimitiveType.Cylinder, r.transform, timber, new Vector3(0, 0.9f, 0.6f), new Vector3(0.4f, 2.6f, 0.4f), Quaternion.Euler(90f, 0, 0));      // the log
                Prim(PrimitiveType.Sphere, r.transform, ArtLibrary.ColorMat(new Color(0.4f, 0.41f, 0.43f), 0.6f), new Vector3(0, 0.9f, 3.2f), new Vector3(0.5f, 0.5f, 0.5f), Quaternion.identity);      // its iron head
                Prim(PrimitiveType.Cube, r.transform, timber, new Vector3(-0.7f, 1.7f, 0.4f), new Vector3(0.06f, 1.3f, 4.6f), Quaternion.Euler(0, 0, -30f));       // the roof
                Prim(PrimitiveType.Cube, r.transform, timber, new Vector3(0.7f, 1.7f, 0.4f), new Vector3(0.06f, 1.3f, 4.6f), Quaternion.Euler(0, 0, 30f));
                for (int w = 0; w < 4; w++) Prim(PrimitiveType.Cylinder, r.transform, timber, new Vector3(w % 2 == 0 ? -0.9f : 0.9f, 0.35f, w < 2 ? -1f : 1.8f), new Vector3(0.7f, 0.06f, 0.7f), Quaternion.Euler(0, 0, 90f));
                ram = r.transform; Rams++;
            }
        }

        void Build(Campaign c)
        {
            var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
            if (cv == null) return;
            army = new GameObject("Army"); army.transform.SetParent(transform, false);
            if (c.siege) BuildSiege(c);
            int era = (int)c.era;
            for (int i = 0; i < c.soldiers; i++) { var s = Soldier(cv, c.attacker * 1000 + i, era, true); if (s != null) attackers.Add(s); }
            Era dEra = c.defender >= 0 && c.defender < sim.tribes.Count ? sim.tribes[c.defender].era : c.era;
            for (int i = 0; i < Mathf.Max(4, c.soldiers * 3 / 4); i++) { var s = Soldier(cv, c.defender * 1000 + 500 + i, (int)dEra, false); if (s != null) defenders.Add(s); }
        }

        static Material wood, bronze, iron, hideA, hideB, gun;
        GameObject Soldier(CreatureView cv, int seed, int era, bool side)
        {
            var go = cv.MakeExtra(seed, Mathf.Max(era, 2), army.transform);
            if (go == null) return null;
            if (wood == null)
            {
                wood = ArtLibrary.ColorMat(new Color(0.45f, 0.32f, 0.2f), 0.1f);
                bronze = ArtLibrary.ColorMat(new Color(0.72f, 0.5f, 0.22f), 0.6f);
                iron = ArtLibrary.ColorMat(new Color(0.45f, 0.46f, 0.48f), 0.6f);
                hideA = ArtLibrary.ColorMat(new Color(0.62f, 0.16f, 0.12f), 0.1f);
                hideB = ArtLibrary.ColorMat(new Color(0.18f, 0.28f, 0.5f), 0.1f);
                gun = ArtLibrary.ColorMat(new Color(0.15f, 0.13f, 0.12f), 0.3f);
            }
            GameObject P(PrimitiveType t, Material m, Vector3 pos, Vector3 sc, Vector3 eu)
            {
                var g = GameObject.CreatePrimitive(t); Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(go.transform, false); g.transform.localPosition = pos; g.transform.localScale = sc; g.transform.localRotation = Quaternion.Euler(eu);
                g.GetComponent<Renderer>().sharedMaterial = m; return g;
            }
            if (era >= (int)Era.EnginesAndWires)
                P(PrimitiveType.Cube, gun, new Vector3(0.25f, 1.25f, 0.15f), new Vector3(0.05f, 0.05f, 1.1f), new Vector3(-60f, 0, 0));      // a rifle on the shoulder
            else
            {
                P(PrimitiveType.Cylinder, wood, new Vector3(0.28f, 1.3f, 0.1f), new Vector3(0.04f, 1.2f, 0.04f), new Vector3(8f, 0, 0));      // the spear
                P(PrimitiveType.Cylinder, era >= (int)Era.BronzeAge ? bronze : wood, new Vector3(0.28f, 2.5f, 0.27f), new Vector3(0.05f, 0.08f, 0.05f), new Vector3(8f, 0, 0));
                P(PrimitiveType.Cylinder, side ? hideA : hideB, new Vector3(-0.3f, 1.05f, 0.12f), new Vector3(0.6f, 0.03f, 0.6f), new Vector3(0, 0, 90f));      // the round shield
            }
            if (era >= (int)Era.BronzeAge)
                P(PrimitiveType.Sphere, era >= (int)Era.IronAge ? iron : bronze, new Vector3(0f, 1.72f, 0f), new Vector3(0.25f, 0.2f, 0.27f), default);      // a helmet
            return go;
        }
    }
}
