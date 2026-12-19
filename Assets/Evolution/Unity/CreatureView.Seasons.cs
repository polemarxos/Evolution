using System.Collections.Generic;
using UnityEngine;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>The seasons on people: flushed and sweating in summer heat, sunburnt after long days in the open sun
    /// (fair skin only), rosy in the cold; and children in the snow throwing snowballs and building a snowman by camp.</summary>
    public partial class CreatureView
    {
        public static bool TestHeat, TestSunburn, TestSnowPlay, TestFreezeSnowballs; public static Vector3 FirstSnowball; public static int SnowballsInAir;      // for the visual test
        public static int SnowballsThrown, SnowmenBuilt;

        /// <summary>Heat and sun build up and fade by game time. Hard work in the heat makes it come on faster.</summary>
        void SeasonOnSkin(Person p, Body b, float gm)
        {
            float temp = world.TemperatureAt(p.pos), hr = world.HourOfDay;
            bool asleep = sim.IsAsleep(p);
            string c = b.rig.current ?? "";
            bool hard = c == "Sprint_Loop" || c == "Jog_Fwd_Loop" || c == "TreeChopping_Loop" || c == "Farm_Harvest" || c.Contains("Pickaxe");
            bool sunny = !world.raining && hr > 10.5f && hr < 16.5f && !asleep;
            float heatWant = temp < 26f ? 0f : Mathf.Clamp01((temp - 26f) / 8f) * (hard ? 1f : sunny ? 0.6f : 0.35f);
            b.heat = Mathf.MoveTowards(b.heat, heatWant, gm / (heatWant > b.heat ? (hard ? 15f : 40f) : 25f));
            // sunburn: hours bare in the strong summer sun; the fair-skinned redden, it fades over a couple of days
            bool bare = !p.wearsClothes || world.Season == Season.Summer;
            float strength = sunny && temp > 18f ? Mathf.Clamp01(1f - Mathf.Abs(hr - 13.5f) / 3f) : 0f;
            if (b.tone == 0 && strength > 0f && bare) b.sun = Mathf.Min(1f, b.sun + gm * strength / 240f);
            else b.sun = Mathf.Max(0f, b.sun - gm / 2880f);
            if (TestSunburn) b.sun = 1f;
            if (TestHeat) b.heat = 1f;
        }

        /// <summary>The skin look for the weather: "#hot" flushed and sweaty, "#burnt" sun-reddened, "#cold" rosy.</summary>
        string SkinWeather(Person p, Body b)
        {
            if (b.babyBody) return "";
            bool hot = b.heat > 0.5f, burnt = b.sun > 0.6f && b.tone == 0;
            if (hot && burnt) return "#hotburnt";
            if (hot) return "#hot";
            if (burnt) return "#burnt";
            if (world.TemperatureAt(p.pos) < -2f && !sim.IsAsleep(p)) return "#cold";
            return "";
        }

        static void SkinWeatherTint(Material m, string look)
        {
            Color c = m.color;
            switch (look)
            {
                case "hot": c *= new Color(1.07f, 0.95f, 0.93f); m.SetFloat("_Glossiness", 0.55f); break;      // flushed, a sheen of sweat
                case "burnt": c *= new Color(1.12f, 0.9f, 0.85f); break;
                case "hotburnt": c *= new Color(1.15f, 0.88f, 0.83f); m.SetFloat("_Glossiness", 0.55f); break;
                case "cold": c *= new Color(1.04f, 0.96f, 0.97f); break;
            }
            c.a = 1f; m.color = c;
        }

        // ------------------------------------------------------------ sledging

        public static int Sledders; public static Vector3 FirstSled;
        static Mesh sledMesh; static Material sledMat;

        bool Sledging(Person p) => p.alive && p.AgeYears < 13f && p.action != null && p.action.kind == ActionKind.Wander && p.action.reason != null && p.action.reason.StartsWith("Wheee");
        bool SledDown(Person p) => Sledging(p) && !p.action.arrived && world.HeightAt(p.action.target) < world.HeightAt(p.pos) - 0.5f;

        /// <summary>A child sledging: sat on the sledge going down, towing it back up on its rope.</summary>
        void UpdateSled(Person p, Body b)
        {
            if (!Sledging(p)) { if (b.sled != null && b.sled.activeSelf) b.sled.SetActive(false); return; }
            if (b.sled == null)
            {
                if (sledMesh == null) { sledMesh = SledMesh(); sledMat = new Material(Shader.Find("Standard")) { color = new Color(0.55f, 0.36f, 0.2f) }; sledMat.SetFloat("_Glossiness", 0.25f); }
                b.sled = new GameObject("Sledge"); b.sled.transform.SetParent(transform, false);
                b.sled.AddComponent<MeshFilter>().sharedMesh = sledMesh;
                b.sled.AddComponent<MeshRenderer>().sharedMaterial = sledMat;
            }
            if (!b.sled.activeSelf) b.sled.SetActive(true);
            var f = b.rig.facing * Vector3.forward;
            Vector3 root = b.rig.root.transform.position;
            Vector3 at = b.sledDown ? root - f * 0.15f : root - f * 1.3f;
            at.y = world.HeightAt(new Vec2(at.x, at.z)) + 0.01f;
            // lying along the slope
            float h0 = world.HeightAt(new Vec2(at.x - f.x * 0.6f, at.z - f.z * 0.6f)), h1 = world.HeightAt(new Vec2(at.x + f.x * 0.6f, at.z + f.z * 0.6f));
            var rot = b.rig.facing * Quaternion.Euler(-Mathf.Atan2(h1 - h0, 1.2f) * Mathf.Rad2Deg, 0f, 0f);
            b.sled.transform.SetPositionAndRotation(at, rot);
            Sledders++; FirstSled = at;
        }

        /// <summary>A wooden sledge, 1.1 m: two curled runners and a slatted seat.</summary>
        static Mesh SledMesh()
        {
            var cb = new CombineInstance[0]; var list = new List<CombineInstance>();
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); var cm = cube.GetComponent<MeshFilter>().sharedMesh; Object.Destroy(cube);
            void Box(Vector3 pos, Vector3 size, Vector3 euler) => list.Add(new CombineInstance { mesh = cm, transform = Matrix4x4.TRS(pos, Quaternion.Euler(euler), size) });
            for (int s = -1; s <= 1; s += 2)
            {
                Box(new Vector3(s * 0.2f, 0.03f, 0f), new Vector3(0.035f, 0.035f, 1.0f), Vector3.zero);                 // runner
                Box(new Vector3(s * 0.2f, 0.1f, 0.55f), new Vector3(0.035f, 0.035f, 0.22f), new Vector3(-50f, 0, 0));    // the curl at the front
                for (int k = -1; k <= 1; k++) Box(new Vector3(s * 0.2f, 0.11f, k * 0.35f), new Vector3(0.03f, 0.14f, 0.04f), Vector3.zero);   // uprights
            }
            for (int k = 0; k < 5; k++) Box(new Vector3(0f, 0.19f, -0.4f + k * 0.2f), new Vector3(0.5f, 0.025f, 0.14f), Vector3.zero);       // slats
            var m = new Mesh { name = "Sledge" }; m.CombineMeshes(list.ToArray(), true, true); m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------ children in the snow

        class Snowball { public Vector3 from, to; public float t, dur; }
        readonly List<Snowball> snowballs = new List<Snowball>();
        Mesh snowballMesh; Material snowMat;
        ParticleSystem snowPuffs;
        readonly Dictionary<int, float> snowmen = new Dictionary<int, float>();     // tribe → how far built (0..1)
        readonly Dictionary<int, GameObject> snowmanObjs = new Dictionary<int, GameObject>();

        bool SnowPlayReason(Person p, out bool snowman)
        {
            snowman = false;
            if (!p.alive || p.action.kind != ActionKind.Wander || p.action.reason == null || p.AgeYears >= 12f) return false;
            string r = p.action.reason;
            if (r.StartsWith("Let's make a snowman")) { snowman = true; return true; }
            return r.StartsWith("Snowball") || r.StartsWith("Watch out");
        }

        /// <summary>A child at snowball play throws at the nearest other child every few seconds: arm up, then a ball
        /// arcs across and bursts in a puff. A child at the snowman pats it up, bit by bit.</summary>
        void SnowPlay(Person p, Body b, float t)
        {
            if (!SnowPlayReason(p, out bool snowman)) return;
            if (snowman)
            {
                if (p.tribe < 0 || p.tribe >= sim.tribes.Count) return;
                snowmen.TryGetValue(p.tribe, out float built);
                if (EvolutionGame.Instance != null && EvolutionGame.Instance.CurrentSpeed() > 0f || TestSnowPlay) snowmen[p.tribe] = Mathf.Min(1f, built + Time.deltaTime / 40f);
                return;
            }
            // the throw: arm drawn back over the shoulder for the first part of the cycle, released at the end
            float period = 2.6f + (p.id % 5) * 0.35f;
            float ph = (t + p.id * 0.37f) % period;
            Person target = null; float bd = 14f * 14f;
            foreach (var o in sim.people) if (o != p && o.alive && o.tribe == p.tribe && o.AgeYears >= 3f && o.AgeYears < 14f) { float d = Vec2.SqrDist(o.pos, p.pos); if (d < bd && d > 1.5f) { bd = d; target = o; } }
            if (target == null) return;
            Vector3 me = b.rig.root.transform.position, at = WorldView.ToWorld(world, target.pos, 0.9f);
            Vector3 dir = at - me; dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f && ph < 1.2f) b.rig.facing = Quaternion.Slerp(b.rig.facing, Quaternion.LookRotation(dir), Mathf.Clamp01(Time.deltaTime * 6f));
            if (ph > 0.6f && ph < 1.15f && b.upperArmR != null && b.lowerArmR != null && b.handR != null && b.head != null)
            {
                float sc = b.rig.scale; var f = b.rig.facing;
                Vector3 back = b.head.position + f * Vector3.right * 0.18f * sc - f * Vector3.forward * 0.15f * sc + Vector3.up * 0.08f * sc;
                TwoBoneIK(b.upperArmR, b.lowerArmR, b.handR, back, f * Vector3.right + Vector3.down, Mathf.Sin((ph - 0.6f) / 0.55f * Mathf.PI));
            }
            if (ph >= 1.15f && ph - Time.deltaTime < 1.15f || TestSnowPlay && ph >= 1.15f && b.lastThrow < t - period * 0.9f)
            {
                b.lastThrow = t;
                Vector3 hand = b.handR != null ? b.handR.position : me + Vector3.up * b.rig.scale;
                float dist = Mathf.Sqrt(bd);
                snowballs.Add(new Snowball { from = hand, to = at + Random.insideUnitSphere * 0.4f, t = 0f, dur = Mathf.Clamp(dist / 9f, 0.35f, 1.3f) });
                SnowballsThrown++;
            }
        }

        /// <summary>Snowballs in flight, the puffs where they land, and the snowmen by each camp (built by the children,
        /// gone when the snow melts).</summary>
        void UpdateSnowballs()
        {
            if (snowballs.Count > 0)
            {
                if (snowballMesh == null)
                {
                    var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere); snowballMesh = tmp.GetComponent<MeshFilter>().sharedMesh; Destroy(tmp);
                }
                if (snowMat == null) snowMat = new Material(Shader.Find("Standard")) { color = new Color(0.9f, 0.92f, 0.95f), name = "Snowball", enableInstancing = true };
                for (int i = snowballs.Count - 1; i >= 0; i--)
                {
                    var s = snowballs[i];
                    if (TestFreezeSnowballs) s.t = Mathf.Max(s.t, 0.45f); else s.t += Time.deltaTime / s.dur;      // the test holds them in mid-air
                    if (s.t >= 1f) { Puff(s.to); snowballs.RemoveAt(i); continue; }
                    Vector3 p = Vector3.Lerp(s.from, s.to, s.t) + Vector3.up * Mathf.Sin(s.t * Mathf.PI) * (0.35f + s.dur * 0.8f);
                    Graphics.DrawMesh(snowballMesh, Matrix4x4.TRS(p, Quaternion.identity, Vector3.one * 0.09f), snowMat, 0);
                    if (i == snowballs.Count - 1) FirstSnowball = p;
                    SnowballsInAir = snowballs.Count;
                }
            }
            // snowmen
            foreach (var tr in sim.tribes)
            {
                if (TestSnowPlay) snowmen[tr.id] = 1f;
                snowmen.TryGetValue(tr.id, out float built);
                bool snowLies = world.snow >= 0.25f || TestSnowfall;
                if (!snowLies && built > 0f) { built = Mathf.Max(0f, built - Time.deltaTime / 20f); snowmen[tr.id] = built; }      // melting away
                snowmanObjs.TryGetValue(tr.id, out var go);
                if (built < 0.02f) { if (go != null) go.SetActive(false); continue; }
                if (go == null)
                {
                    go = MakeSnowman(); snowmanObjs[tr.id] = go; SnowmenBuilt++;
                    Vec2 sp = tr.home + new Vec2(9f, 6f);
                    go.transform.position = WorldView.ToWorld(world, sp, -0.05f);
                    go.transform.rotation = Quaternion.Euler(0f, (tr.id * 71) % 360, 0f);
                }
                if (!go.activeSelf) go.SetActive(true);
                // three balls grow in turn: the base, the body, then the head with its stones and stick nose
                for (int k = 0; k < go.transform.childCount; k++)
                {
                    var ch = go.transform.GetChild(k);
                    float stage = k < 3 ? Mathf.Clamp01(built * 3f - k) : Mathf.Clamp01(built * 3f - 2f) > 0.95f ? 1f : 0f;
                    if (!snowLies) stage = k < 3 ? Mathf.Min(stage, built * 1.3f) : built > 0.6f ? 1f : 0f;
                    ch.gameObject.SetActive(stage > 0.02f);
                    ch.localScale = k < 3 ? Vector3.one * (new[] { 0.75f, 0.55f, 0.38f }[k] * Mathf.Lerp(0.3f, 1f, stage)) : ch.localScale;
                }
            }
        }

        GameObject MakeSnowman()
        {
            var root = new GameObject("Snowman");
            root.transform.SetParent(transform);
            if (snowMat == null) snowMat = new Material(Shader.Find("Standard")) { color = new Color(0.9f, 0.92f, 0.95f), name = "Snowball", enableInstancing = true };
            float[] h = { 0.32f, 0.86f, 1.26f };
            for (int k = 0; k < 3; k++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(root.transform, false); g.transform.localPosition = new Vector3(0f, h[k], 0f);
                g.GetComponent<MeshRenderer>().sharedMaterial = snowMat;
            }
            var stone = new Material(Shader.Find("Standard")) { color = new Color(0.08f, 0.08f, 0.08f), name = "Pebble" };
            var wood = new Material(Shader.Find("Standard")) { color = new Color(0.32f, 0.22f, 0.13f), name = "Stick" };
            void Bit(PrimitiveType pt, Vector3 at, Vector3 size, Material m, Vector3 euler)
            {
                var g = GameObject.CreatePrimitive(pt); Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(root.transform, false); g.transform.localPosition = at; g.transform.localScale = size; g.transform.localEulerAngles = euler;
                g.GetComponent<MeshRenderer>().sharedMaterial = m;
            }
            Bit(PrimitiveType.Sphere, new Vector3(-0.06f, 1.31f, 0.17f), Vector3.one * 0.035f, stone, Vector3.zero);     // pebble eyes
            Bit(PrimitiveType.Sphere, new Vector3(0.06f, 1.31f, 0.17f), Vector3.one * 0.035f, stone, Vector3.zero);
            Bit(PrimitiveType.Cylinder, new Vector3(0f, 1.25f, 0.24f), new Vector3(0.025f, 0.07f, 0.025f), wood, new Vector3(90f, 0f, 0f));      // a stick for a nose
            for (int i = 0; i < 3; i++) Bit(PrimitiveType.Sphere, new Vector3(0f, 0.75f + i * 0.12f, 0.27f - Mathf.Abs(i - 1) * 0.02f), Vector3.one * 0.04f, stone, Vector3.zero);
            Bit(PrimitiveType.Cylinder, new Vector3(-0.38f, 0.98f, 0f), new Vector3(0.018f, 0.3f, 0.018f), wood, new Vector3(0f, 0f, 60f));      // twig arms
            Bit(PrimitiveType.Cylinder, new Vector3(0.38f, 0.98f, 0f), new Vector3(0.018f, 0.3f, 0.018f), wood, new Vector3(0f, 0f, -55f));
            return root;
        }

        void Puff(Vector3 at)
        {
            if (snowPuffs == null)
            {
                snowPuffs = new GameObject("Snowball puffs").AddComponent<ParticleSystem>();
                snowPuffs.transform.SetParent(transform);
                var m = snowPuffs.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f); m.gravityModifier = 0.6f; m.maxParticles = 400;
                m.startColor = new Color(0.94f, 0.95f, 0.98f, 0.8f); m.simulationSpace = ParticleSystemSimulationSpace.World;
                var e = snowPuffs.emission; e.enabled = false;
                var sh = snowPuffs.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.05f;
                var col = snowPuffs.colorOverLifetime; col.enabled = true;
                var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
                col.color = gr;
                snowPuffs.GetComponent<ParticleSystemRenderer>().sharedMaterial = WorldView.SmokeParticleMaterial;
            }
            snowPuffs.transform.position = at;
            snowPuffs.Emit(14);
        }
    }
}
