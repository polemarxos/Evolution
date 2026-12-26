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
        public static int Marching, Fighting;
        public void Init(Simulation s) { sim = s; world = s.world; }

        void Update()
        {
            if (sim == null) return;
            var cam = Camera.main; if (cam == null) return;
            var cp = new Vec2(cam.transform.position.x, cam.transform.position.z);
            var c = sim.CampaignNear(cp, 700f);
            if (c != shown) { if (army != null) Destroy(army); attackers.Clear(); defenders.Clear(); shown = c; if (c != null) Build(c); }
            Marching = Fighting = 0;
            if (shown == null || army == null) return;
            var head = sim.CampaignPos(shown, out int phase);
            var dir = (shown.to - shown.from).Normalized; if (phase == 2) dir = dir * -1f;
            var side = new Vec2(-dir.y, dir.x);
            var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
            int alive = phase == 2 ? Mathf.Max(2, attackers.Count * (shown.won ? 3 : 1) / 4) : attackers.Count;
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

        void Build(Campaign c)
        {
            var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
            if (cv == null) return;
            army = new GameObject("Army"); army.transform.SetParent(transform, false);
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
