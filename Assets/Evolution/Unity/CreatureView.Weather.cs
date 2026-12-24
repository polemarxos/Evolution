using System.Collections.Generic;
using UnityEngine;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>The weather on people: hair and clothes darken and shine when soaked, snow settles on them in a fall,
    /// they hunch into a storm with a hand up against it, and leave footprints in lying snow.</summary>
    public partial class CreatureView
    {
        public static bool TestRain, TestSnowfall;      // for the visual test
        public static int FootprintsMade;
        ParticleSystem prints;
        static readonly int GlossId = Shader.PropertyToID("_Glossiness");

        bool Snowfall(Person p) => (world.raining || TestSnowfall) && (TestSnowfall || world.TemperatureAt(p.pos) < 0.5f);
        bool Rainfall(Person p) => (world.raining || TestRain) && !Snowfall(p);

        /// <summary>Soaking, drying, snow settling and melting, by game time. Asleep counts as under cover.</summary>
        void Weather(Person p, Body b, float dt)
        {
            float gm = dt * Mathf.Max(0f, EvolutionGame.Instance != null ? EvolutionGame.Instance.CurrentSpeed() : 0f);      // game minutes
            if (TestRain || TestSnowfall) gm = Mathf.Max(gm, dt * 20f);
            bool covered = sim.IsAsleep(p);
            bool nearFire = false;
            foreach (var f in world.fires) if (f.alive && f.kind != FireKind.Wild && Vec2.SqrDist(f.pos, p.pos) < 9f) { nearFire = true; break; }
            if (!covered && Rainfall(p)) b.wet = Mathf.Min(1f, b.wet + gm / 8f);
            else b.wet = Mathf.Max(0f, b.wet - gm / (nearFire ? 25f : 90f));
            if (!covered && Snowfall(p)) b.snowy = Mathf.Min(1f, b.snowy + gm / 20f);
            else b.snowy = Mathf.Max(0f, b.snowy - gm / (nearFire || world.TemperatureAt(p.pos) > 1f ? 10f : 120f));
            if (b.snowy > 0.3f && world.TemperatureAt(p.pos) > 1f) b.wet = Mathf.Max(b.wet, b.snowy * 0.6f);      // melting snow soaks in
            SeasonOnSkin(p, b, gm);
        }

        /// <summary>Wet hair and cloth are darker and glossier; snow lies on hair and shoulders as a pale dusting.</summary>
        static Color Weathered(Color c, float wet, float snowy) =>
            Color.Lerp(c * (1f - 0.35f * wet), new Color(0.85f, 0.87f, 0.9f, c.a), snowy * 0.28f);

        /// <summary>A storm: walking into it head down, shoulders forward, a hand up to keep it out of the eyes.</summary>
        void StormPose(Body b, Person p, float t)
        {
            if (b.spine == null || b.neck == null || b.rig.current == null) return;
            bool storm = (world.storm || world.wind > 0.65f || TestRain || TestSnowfall) && (Rainfall(p) || Snowfall(p)) && !sim.IsAsleep(p);
            b.hunch = Mathf.MoveTowards(b.hunch, storm && p.AgeYears >= 3f ? 1f : 0f, Time.deltaTime * 0.8f);
            if (b.hunch < 0.01f) return;
            var f = b.rig.facing;
            string c = b.rig.current;
            if (c.StartsWith("Sitting") || c == "LayToIdle" || c.StartsWith("Crouch") || c.Contains("Swim")) return;
            b.spine.rotation = Quaternion.AngleAxis(9f * b.hunch, f * Vector3.right) * b.spine.rotation;
            b.neck.rotation = Quaternion.AngleAxis(16f * b.hunch, f * Vector3.right) * b.neck.rotation;
            // the free left hand shades the eyes (not with a baby in her arms, a log on the shoulder or a toddler's hand in it)
            if (b.babyMode == 0 && b.handWith < 0 && !HoldsToddler(b) && b.head != null && b.handL != null && b.upperArmL != null && (!b.props.TryGetValue("log", out var lg) || !lg.activeSelf))
            {
                float sc = b.rig.scale;
                Vector3 brow = b.head.position + f * Vector3.forward * 0.1f * sc + Vector3.up * 0.05f * sc + f * Vector3.left * 0.03f * sc;
                TwoBoneIK(b.upperArmL, b.lowerArmL, b.handL, brow, f * Vector3.left + Vector3.down, b.hunch * 0.9f);
            }
        }

        bool HoldsToddler(Body grownUp)
        {
            foreach (var other in bodies.Values) if (other.handWith >= 0 && bodies.TryGetValue(other.handWith, out var g) && g == grownUp) return true;
            return false;
        }

        /// <summary>Footprints left in lying snow by anyone walking near the camera: a dent every stride, left and right,
        /// that fills in again over a couple of minutes.</summary>
        void Footprints(Person p, Body b, Vector3 camPos)
        {
            bool snowPrints = world.snow >= 0.35f || TestSnowfall;
            bool mud = !snowPrints && (world.wet > 0.45f || TestMud) && MuddyAt(p.pos, p.tribe);
            if (!snowPrints && !mud) return;
            // anyone on their feet who moves leaves prints (not carried, in a boat, lying or sitting); going by the
            // movement, not the clip, since a long frame can carry someone the whole way while the clip says idle
            if (p.onBoat || b.carried || b.rig.current == null || b.rig.current.StartsWith("Sitting") || b.rig.current == "LayToIdle" || b.rig.current.Contains("Swim"))
            { b.printLast = Vector3.zero; return; }
            Vector3 at = b.rig.root.transform.position;
            if ((at - camPos).sqrMagnitude > 45f * 45f) return;
            if (b.printLast == Vector3.zero) { b.printLast = at; return; }
            float stride = 0.72f * b.rig.scale;
            if ((at - b.printLast).sqrMagnitude < stride * stride) return;
            Vector3 dir = at - b.printLast; dir.y = 0;
            float run = dir.magnitude;
            Vector3 from = b.printLast;
            b.printLast = at;
            if (run < 1e-2f || run > 60f) return;      // a jump (teleport, load) leaves no trail
            dir /= run;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            // a slow frame can carry someone several strides: lay every print along the way
            int steps = Mathf.Max(1, Mathf.FloorToInt(run / stride));
            for (int k = 1; k <= steps; k++)
            {
                Vector3 at2 = Vector3.Lerp(from, at, k / (float)steps);
                b.printSide = !b.printSide;
                Vector3 side = Vector3.Cross(Vector3.up, dir) * (b.printSide ? 0.09f : -0.09f) * b.rig.scale;
                EmitPrint(at2 + side, yaw, new Vector3(0.1f, 1f, 0.26f) * b.rig.scale, mud);
                FootprintsMade++;
            }
        }

        public static int TracksMade;
        /// <summary>Tracks in mud after rain: dark, wet prints on bare earth, grass and the beach (not on paved streets).</summary>
        public static bool TestMud; public static int MudPrints;
        bool MuddyAt(Vec2 q, int tribe)
        {
            var bio = world.BiomeAt(q);
            if (bio != Biome.Grassland && bio != Biome.Beach && bio != Biome.Forest && bio != Biome.Hills) return false;
            foreach (var kv in CityView.Layout) if (CityView.HasCity(kv.Key) && Vec2.Dist(kv.Value.centre, q) < kv.Value.maxR + 10f) return false;
            return true;
        }

        void EmitPrint(Vector3 pos, float yaw, Vector3 size, bool mud = false)
        {
            if (prints == null) MakePrints();
            pos.y = world.HeightAt(new Vec2(pos.x, pos.z)) + 0.03f;
            var ep = new ParticleSystem.EmitParams { position = pos, rotation3D = new Vector3(0f, yaw, 0f), startSize3D = size, applyShapeToPosition = false };
            if (mud) { ep.startColor = new Color(0.2f, 0.15f, 0.1f, 0.6f); ep.startLifetime = 150f; MudPrints++; }
            prints.Emit(ep, 1);
            TracksMade++;
        }

        void MakePrints()
        {
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Footprint", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    // a sole: an oval with a narrower waist, darker where the heel and ball pressed in
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    float w = 0.62f - 0.18f * Mathf.Exp(-v * v * 9f);
                    float d = (u * u) / (w * w) + v * v;
                    float a = Mathf.Clamp01((1f - d) * 4f) * (0.55f + 0.45f * Mathf.Exp(-Mathf.Pow((Mathf.Abs(v) - 0.6f) / 0.25f, 2f)));
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply(true);
            prints = new GameObject("Footprints").AddComponent<ParticleSystem>();
            prints.transform.SetParent(transform);
            var m = prints.main; m.startLifetime = 300f; m.startSpeed = 0f; m.gravityModifier = 0f; m.maxParticles = 6000;
            m.startColor = new Color(0.5f, 0.57f, 0.7f, 0.65f); m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startRotation3D = true; m.startSize3D = true;
            var e = prints.emission; e.enabled = false;
            var col = prints.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            var pr = prints.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Mesh;
            pr.mesh = FootQuad();
            pr.alignment = ParticleSystemRenderSpace.World;
            pr.sharedMaterial = new Material(WorldView.SmokeParticleMaterial) { name = "Footprint", mainTexture = tex };
        }

        /// <summary>A flat quad lying on the ground (x across, z along the foot), for the footprint particles.</summary>
        static Mesh FootQuad()
        {
            var m = new Mesh { name = "FootQuad" };
            m.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.RecalculateBounds();
            return m;
        }
    }
}
