using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    public partial class AgeLife
    {
        IEnumerable<Action> SkyBuilders()
        {
            yield return LaunchCrowd; yield return MarsShips; yield return DomedCity; yield return WeatherTowers;
            yield return Starships; yield return LastLights;
        }

        /// <summary>The sky shader's wonders of the space age, from what any town knows (whichever town the camera is at).</summary>
        float skyCheck;
        void SkyGlobals()
        {
            skyCheck -= Time.unscaledDeltaTime; if (skyCheck > 0f) return; skyCheck = 3f;
            bool Any(Idea i) { foreach (var t in sim.tribes) if (!t.extinct && sim.TribeHas(t.id, i)) return true; return false; }
            Era top = Era.OldStoneAge; foreach (var t in sim.tribes) if (!t.extinct && t.era > top) top = t.era;
            Shader.SetGlobalFloat("_EvoFlares", Any(Idea.Satellites) || TestSky ? 1f : 0f);
            Shader.SetGlobalFloat("_EvoMoonBase", Any(Idea.MoonBase) || TestSky ? 1f : 0f);
            Shader.SetGlobalFloat("_EvoMiners", Any(Idea.AsteroidMining) || TestSky ? 1f : 0f);
            // Mars: always there as a red point; once starships fly it is settled, and in the far future it turns blue-green
            float mars = 1f;
            if (Any(Idea.Starships)) mars = 1.3f;
            if (top >= Era.FarBeyond) mars = 2f;
            if (TestSky) mars = 2f;
            Shader.SetGlobalFloat("_EvoMars", mars);
            Mirrors = Any(Idea.DysonSwarm) || TestSky;
            Shader.SetGlobalFloat("_EvoMirrors", Mirrors ? 1f : 0f);
            Shader.SetGlobalFloat("_EvoMoon2", Any(Idea.Interstellar) || TestSky ? 1f : 0f);
        }
        /// <summary>The orbital mirrors light the night: WorldView lifts the night's ambient light while this is set.</summary>
        public static bool Mirrors, TestSky;

        void LateUpdate() { LateUpdate0(); if (sim != null) SkyGlobals(); HeadsUp(); }

        void LaunchCrowd()
        {
            if (!In(7, 11) || CityView.Instance == null || !CityView.Instance.Launchpad(tribe.id, out var pad, out _)) return;
            // a crowd at a safe distance on the nearest open ground, all facing the pad
            var dir = new Vec2(centre.x - pad.x, centre.y - pad.z).Normalized; if (dir.SqrLength < 0.1f) dir = new Vec2(1, 0);
            Vec2 at = new Vec2(pad.x, pad.z) + dir * 420f;
            for (int k = 0; k < 40 && !Clear(at, 6f); k++) at = new Vec2(pad.x, pad.z) + new Vec2(Mathf.Cos(k * 0.6f), Mathf.Sin(k * 0.6f)) * (380f + k * 6f);
            var v = V("86 crowd watching the launch", 7, 11, () => true, G(at), 1500f); if (v == null) return;
            var tr = v.go.transform; float yaw = Yaw(v.at, pad);
            for (int i = 0; i < 18; i++)
            {
                var p = new Vector3((i % 6 - 2.5f) * 1.5f + (float)rnd.NextDouble() * 0.5f, 0, (i / 6) * 1.6f);
                var q = Quaternion.Euler(0, yaw, 0) * p;
                Person(tr, i % 4 == 0 ? "Idle_FoldArms_Loop" : "Idle_Loop", q + new Vector3(0, world.HeightAt(new Vec2(v.at.x + q.x, v.at.z + q.z)) - v.at.y, 0), yaw + (float)rnd.NextDouble() * 20f - 10f, i % 5 == 2);
            }
            for (int s = -1; s <= 1; s += 2) P(tr, PrimitiveType.Cube, Paint(new Color(0.9f, 0.9f, 0.9f)), Quaternion.Euler(0, yaw, 0) * new Vector3(s * 6f, 0.5f, -2f), new Vector3(0.1f, 1f, 0.1f));
            v.look = v.at + Vector3.up * 1.6f; v.view = 14f;
            // looking from behind the crowd at the pad
            v.at = v.at; Vector3 toPad = (pad - v.at).normalized;
            v.look = v.at + toPad * 30f + Vector3.up * 8f;
        }

        void MarsShips()
        {
            var v = V("91 Mars ships departing", 10, 11, () => Night || TestAll, G(centre) + Vector3.up * 400f, 5000f); if (v == null) return;
            var ships = new List<(Transform t, ParticleSystem trail, float phase)>();
            for (int i = 0; i < 2; i++)
            {
                var s = new GameObject("MarsShip").transform; s.SetParent(v.go.transform, false);
                P(s, PrimitiveType.Sphere, Glow(new Color(1f, 0.9f, 0.75f) * 8f), Vector3.zero, Vector3.one * 3f, default, false);
                var tr = Smoke(s, Vector3.zero, 30f, 3f, new Color(1f, 0.75f, 0.5f, 0.7f), 6f, 0f);
                tr.GetComponent<ParticleSystemRenderer>().sharedMaterial = WorldView.FireParticleMaterial;
                ships.Add((s, tr, i * 0.5f));
            }
            float tt = 0f;
            v.tick = dt =>
            {
                tt += dt;
                for (int i = 0; i < ships.Count; i++)
                {
                    // rising out of the far horizon and curving east on a long burn, one after the other
                    float u = ((tt / 70f) + ships[i].phase) % 1f;
                    var p = new Vector3(Mathf.Lerp(-900f, 300f, u), Mathf.Lerp(-380f, 1200f, Mathf.Pow(u, 0.7f)), 1400f + i * 200f);
                    ships[i].t.localPosition = p;
                }
            };
            v.look = v.at + new Vector3(-300f, 300f, 1400f); v.view = 200f;
        }

        void DomedCity()
        {
            var v = Place("93 domed city", 10, 11, () => true, 30f, 120f, 30f); if (v == null) return;
            var tr = v.go.transform;
            var glass = new Material(Shader.Find("Standard")) { name = "DomeGlass" };
            glass.SetFloat("_Mode", 3f); glass.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One); glass.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            glass.SetInt("_ZWrite", 0); glass.EnableKeyword("_ALPHAPREMULTIPLY_ON"); glass.renderQueue = 3000;
            glass.SetColor("_Color", new Color(0.55f, 0.7f, 0.8f, 0.1f)); glass.SetFloat("_Glossiness", 0.7f);      // less mirror: at 0.95 the dome read as a white shell in daylight
            var dome = P(tr, PrimitiveType.Sphere, glass, new Vector3(0, 0, 0), new Vector3(70f, 44f, 70f), default, false);
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.8f, 0.82f, 0.85f), 0.5f), new Vector3(0, 0.5f, 0), new Vector3(71f, 0.5f, 71f));
            // towers and gardens under the glass
            var pal = new[] { new Color(0.92f, 0.93f, 0.95f), new Color(0.75f, 0.85f, 0.9f), new Color(0.85f, 0.8f, 0.75f) };
            for (int i = 0; i < 14; i++)
            {
                float a = i * 2.4f, r = 4f + (i % 5) * 5f; float hgt = 6f + (14 - i) * 1.3f;
                P(tr, PrimitiveType.Cylinder, Paint(pal[i % 3], 0.8f), new Vector3(Mathf.Cos(a) * r, hgt * 0.5f, Mathf.Sin(a) * r), new Vector3(3.2f, hgt * 0.5f, 3.2f));
                P(tr, PrimitiveType.Sphere, M("rough_wood", new Color(0.3f, 0.6f, 0.25f)), new Vector3(Mathf.Cos(a + 1.2f) * (r + 3f), 1.5f, Mathf.Sin(a + 1.2f) * (r + 3f)), new Vector3(3f, 3f, 3f));
            }
            Lamp(tr, new Vector3(0, 12f, 0), new Color(0.9f, 0.95f, 1f), 50f, 1.2f);
            v.look = v.at + Vector3.up * 10f; v.view = 70f; v.range = 2000f;
        }

        void WeatherTowers()
        {
            if (!In(10, 11)) return;
            for (int n = 0; n < 2; n++)
            {
                var v = Place("94 weather-control tower " + n, 10, 11, () => true, 60f + n * 80f, 160f + n * 80f, 8f); if (v == null) return;
                var tr = v.go.transform;
                P(tr, PrimitiveType.Cylinder, Paint(new Color(0.88f, 0.9f, 0.93f), 0.8f), new Vector3(0, 60f, 0), new Vector3(3f, 60f, 3f));
                P(tr, PrimitiveType.Cylinder, Paint(new Color(0.75f, 0.78f, 0.82f), 0.6f), new Vector3(0, 2f, 0), new Vector3(9f, 2f, 9f));
                var ring = new GameObject("Ring").transform; ring.SetParent(tr, false); ring.localPosition = new Vector3(0, 118f, 0);
                for (int i = 0; i < 16; i++) { float a = i / 16f * Mathf.PI * 2f; P(ring, PrimitiveType.Sphere, Glow(new Color(0.45f, 0.8f, 1f) * 4f), new Vector3(Mathf.Cos(a) * 9f, 0, Mathf.Sin(a) * 9f), new Vector3(1.6f, 0.8f, 1.6f), default, false); }
                Lamp(tr, new Vector3(0, 118f, 0), new Color(0.45f, 0.8f, 1f), 70f, 2f);
                // a slow swirl of cloud gathered over the top
                var sw = Smoke(tr, new Vector3(0, 125f, 0), 6f, 18f, new Color(0.9f, 0.92f, 0.95f, 0.45f), 22f, 0.6f);
                var shp = sw.shape; shp.shapeType = ParticleSystemShapeType.Circle; shp.radius = 25f; shp.rotation = new Vector3(-90, 0, 0);
                var vel = sw.velocityOverLifetime; vel.orbitalY = new ParticleSystem.MinMaxCurve(0.15f);
                v.tick = dt => ring.Rotate(0, 25f * dt, 0);
                v.look = v.at + Vector3.up * 90f; v.view = 160f; v.range = 3000f;
            }
        }

        void Starships()
        {
            var v = V("96 starships leaving at dawn", 10, 11, () => H > 4.5f && H < 7.5f || TestAll, G(centre) + Vector3.up * 200f, 6000f); if (v == null) return;
            var ship = new GameObject("Starship").transform; ship.SetParent(v.go.transform, false);
            var hull = Paint(new Color(0.85f, 0.86f, 0.88f), 0.85f);
            P(ship, PrimitiveType.Cylinder, hull, Vector3.zero, new Vector3(18f, 60f, 18f), new Vector3(90, 0, 0));
            P(ship, PrimitiveType.Sphere, hull, new Vector3(0, 0, 60f), new Vector3(18f, 18f, 30f));
            for (int i = 0; i < 3; i++) P(ship, PrimitiveType.Cylinder, hull, new Vector3(0, 0, -20f + i * 25f), new Vector3(46f, 1.5f, 46f), new Vector3(90, 0, 0));
            var glow = P(ship, PrimitiveType.Sphere, Glow(new Color(0.6f, 0.8f, 1f) * 10f), new Vector3(0, 0, -62f), new Vector3(16f, 16f, 10f), default, false);
            var trail = Smoke(ship, new Vector3(0, 0, -66f), 40f, 14f, new Color(0.7f, 0.85f, 1f, 0.6f), 8f, 0f);
            trail.GetComponent<ParticleSystemRenderer>().sharedMaterial = WorldView.FireParticleMaterial;
            float tt = 0f;
            v.tick = dt =>
            {
                tt += dt;
                float u = (tt / 90f) % 1f; if (TestAll) u = 0.25f;
                var p = new Vector3(Mathf.Lerp(-200f, 1600f, u), Mathf.Lerp(60f, 2200f, u * u * 0.6f + u * 0.4f), Mathf.Lerp(600f, 1800f, u));
                ship.localPosition = p;
                ship.localRotation = Quaternion.LookRotation(new Vector3(1800f, 2200f * (1.2f * u + 0.4f), 1200f).normalized);
            };
            v.look = v.at + new Vector3(250f, 400f, 900f); v.view = 400f;
        }

        void LastLights()
        {
            if (!In(11, 11) || !Has(Idea.Transcendence)) return;
            var v = V("100 the last lights going up", 11, 11, () => Night || Dusk || TestAll, G(centre), 4000f); if (v == null) return;
            var go = new GameObject("Ascent"); go.transform.SetParent(v.go.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 30f; main.startSpeed = new ParticleSystem.MinMaxCurve(18f, 40f); main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.8f, 1f), new Color(0.6f, 0.8f, 1f, 1f)); main.maxParticles = 3000; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 70f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = Mathf.Max(60f, townR); sh.rotation = new Vector3(-90, 0, 0);
            var tr = ps.trails; tr.enabled = true; tr.lifetime = 0.08f; tr.widthOverTrail = 0.4f;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = WorldView.FireParticleMaterial; r.trailMaterial = WorldView.FireParticleMaterial;
            ps.Simulate(20f, true, true); ps.Play();
            v.look = v.at + Vector3.up * 200f; v.view = 500f;
        }
    }
}
