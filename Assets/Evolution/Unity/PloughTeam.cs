using UnityEngine;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>
    /// Ploughing time: on the tribe's field nearest the watcher, a yoke of two oxen draws the plough furrow by
    /// furrow at a slow walk, the ploughman walking behind with his hands on the handles. Spring and early autumn,
    /// by day, for a people who know the plough. Looks only.
    /// </summary>
    public class PloughTeam : MonoBehaviour
    {
        World world;
        CreatureView.Steed oxL, oxR;
        GameObject team, plough, man;
        ResourceNode field; float scan;
        int furrow; float along; int dirSign = 1; float yaw; bool placed;
        public static bool TestPlough; public static int Ploughing; public static Vector3 TeamAt;

        public void Init(World w) { world = w; }

        void Update()
        {
            var g = EvolutionGame.Instance;
            var cam = Camera.main;
            if (world == null || g == null || g.Sim == null || cam == null || SpaceView.Active) return;
            Ploughing = 0;
            float d = world.DayOfYear, h = world.HourOfDay;
            bool season = TestPlough || ((d > 18f && d < 60f || d > 200f && d < 232f) && h > 7f && h < 17f && world.snow < 0.3f && !world.storm);
            if (TestPlough && field == null) scan = 0f;
            scan -= Time.deltaTime;
            if (scan <= 0f)
            {
                scan = 3f;
                ResourceNode best = null; float bd = 150f * 150f;
                if (season)
                    foreach (var nd in world.nodes)
                    {
                        if (!nd.alive || nd.kind != NodeKind.Field || nd.plantedByTribe < 0 || !TestPlough && !g.Sim.TribeHas(nd.plantedByTribe, Idea.Plough)) continue;
                        float dd = (WorldView.ToWorld(world, nd.pos) - cam.transform.position).sqrMagnitude;
                        if (dd < bd) { bd = dd; best = nd; }
                    }
                if (best != field) { field = best; placed = false; furrow = 0; along = -4.6f; dirSign = 1; }
            }
            if (field == null || !field.alive) { if (team != null && team.activeSelf) team.SetActive(false); return; }
            if (team == null) Build(g.Creatures);
            if (team == null) return;
            if (!team.activeSelf) team.SetActive(true);
            bool paused = g.CurrentSpeed() <= 0f && !TestPlough;
            // the plot's frame, as VillageView lays it out: furrows run along ay, one every 0.56 m across ax
            float fy = -((field.id * 137.5f) % 360f) * Mathf.Deg2Rad;
            Vec2 ax = new Vec2(Mathf.Cos(fy), Mathf.Sin(fy)), ay = new Vec2(-ax.y, ax.x);
            float dt = Mathf.Min(Time.deltaTime, 0.5f);
            if (!paused)
            {
                along += dirSign * 0.8f * dt;
                if (along > 4.6f || along < -4.6f)
                {
                    // the headland: turn round and take the next furrow back
                    along = Mathf.Clamp(along, -4.6f, 4.6f); dirSign = -dirSign;
                    furrow = (furrow + 1) % 19;
                }
            }
            float u = -5.04f + furrow * 0.56f;
            Vec2 at = field.pos + ax * u + ay * along;
            Vector3 fwd3 = new Vector3(ay.x, 0f, ay.y) * dirSign;
            float want = Mathf.Atan2(fwd3.x, fwd3.z) * Mathf.Rad2Deg;
            yaw = placed ? Mathf.MoveTowardsAngle(yaw, want, dt * 70f) : want; placed = true;
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 f = rot * Vector3.forward, right = rot * Vector3.right;
            // the oxen pull ahead of the share; the plough cuts at 'at'; the man walks behind it
            Vector3 front = new Vector3(at.x, 0f, at.y) + f * 2.6f;
            Place(oxL.Root.transform, front - right * 0.62f, rot);
            Place(oxR.Root.transform, front + right * 0.62f, rot);
            Place(plough.transform, new Vector3(at.x, 0f, at.y), rot);
            if (man != null) Place(man.transform, new Vector3(at.x, 0f, at.y) - f * 1.25f, rot);
            string clip = paused ? "Idle" : "Walk";
            float rate = paused ? 1f : Mathf.Clamp(0.8f / Mathf.Max(0.3f, g.Creatures.SteedStride(oxL, "Walk")), 0.3f, 1.5f);
            oxL.Play(clip, rate); oxR.Play(clip, rate * 1.03f);
            if (man != null) g.Creatures.PlayExtra(man, paused ? "Idle_Loop" : "Walk_Loop", 0f, 0.7f);
            Ploughing = 1; TeamAt = new Vector3(front.x, world.HeightAt(new Vec2(front.x, front.z)), front.z);
        }

        void Place(Transform t, Vector3 p, Quaternion rot)
        {
            p.y = world.HeightAt(new Vec2(p.x, p.z));
            t.SetPositionAndRotation(p, rot);
        }

        void Build(CreatureView cv)
        {
            if (cv == null) return;
            team = new GameObject("Plough team"); team.transform.SetParent(transform, false);
            oxL = cv.MakeSteed(team.transform, 11, true); oxR = cv.MakeSteed(team.transform, 12, true);
            if (oxL == null || oxR == null) { Destroy(team); team = null; return; }
            var wood = new Material(Shader.Find("Standard")) { color = new Color(0.4f, 0.28f, 0.17f) }; wood.SetFloat("_Glossiness", 0.15f);
            var iron = new Material(Shader.Find("Standard")) { color = new Color(0.25f, 0.25f, 0.27f) }; iron.SetFloat("_Glossiness", 0.4f); iron.SetFloat("_Metallic", 0.6f);
            // the yoke across the two necks, and the pole back to the plough
            var yoke = Part(oxL.Root.transform, PrimitiveType.Cube, wood, new Vector3(0.62f, 1.3f, 0.75f), new Vector3(1.9f, 0.12f, 0.14f));
            yoke.transform.localScale = new Vector3(1.9f, 0.12f, 0.14f) / Mathf.Max(0.001f, oxL.Root.transform.lossyScale.x);
            plough = new GameObject("Plough"); plough.transform.SetParent(team.transform, false);
            Part(plough.transform, PrimitiveType.Cylinder, wood, new Vector3(0f, 0.55f, 1.3f), new Vector3(0.08f, 1.35f, 0.08f), new Vector3(82f, 0f, 0f));     // the beam
            Part(plough.transform, PrimitiveType.Cube, iron, new Vector3(0f, 0.08f, 0.05f), new Vector3(0.12f, 0.16f, 0.55f), new Vector3(15f, 0f, 0f));        // the share in the soil
            for (int s = -1; s <= 1; s += 2) Part(plough.transform, PrimitiveType.Cylinder, wood, new Vector3(s * 0.22f, 0.55f, -0.45f), new Vector3(0.05f, 0.5f, 0.05f), new Vector3(-35f, 0f, 0f));   // handles
            man = cv.MakeExtra(31337, 2, team.transform);
        }

        static GameObject Part(Transform parent, PrimitiveType type, Material m, Vector3 pos, Vector3 scale, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type); Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale; go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }
    }
}
