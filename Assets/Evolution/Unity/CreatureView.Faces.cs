using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// Faces close up: warm cheeks, nose and ears that redden in the cold and after hard work; freckles on fair skin;
    /// lines of age on the brow and at the eyes; red ochre bars for a dance in the Stone Age; tattooed lines on chins and
    /// arms; grey first at the temples; earth on children's cheeks; hands darkened by work; sweat shining on the brow in
    /// the heat and dust climbing the legs after a day in the fields. The skin and hair shaders do the drawing from a few
    /// numbers set on each body here (only for people near the camera).
    /// </summary>
    public partial class CreatureView
    {
        static readonly int HeadId = Shader.PropertyToID("_EvoHead"), HeadFId = Shader.PropertyToID("_EvoHeadF"),
            HandRId = Shader.PropertyToID("_EvoHandR"), HandLId = Shader.PropertyToID("_EvoHandL"), ElbRId = Shader.PropertyToID("_EvoElbR"), ElbLId = Shader.PropertyToID("_EvoElbL"),
            FaceAId = Shader.PropertyToID("_EvoFaceA"), FaceBId = Shader.PropertyToID("_EvoFaceB"), FaceCId = Shader.PropertyToID("_EvoFaceC");
        readonly MaterialPropertyBlock facePb = new MaterialPropertyBlock();
        readonly Dictionary<int, Vector3> faceState = new Dictionary<int, Vector3>();      // flush, dust, sweat (eased)
        public static bool TestFaces; public static int FacesDrawn;
        /// <summary>For the visual test: force the looks on everyone near the camera (freckles, lines, paint, tattoo, cold, dirt, sweat, dust, grey, hands).</summary>
        public static Vector4 TestFaceA = -Vector4.one, TestFaceB = -Vector4.one, TestFaceC = -Vector4.one;

        static float Hash01(int id, int salt) { unchecked { uint h = (uint)(id * 73856093) ^ (uint)(salt * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xffff) / 65535f; } }

        void Faces(Vector3 camPos, float dt)
        {
            FacesDrawn = 0;
            float hour = world.HourOfDay;
            foreach (var kv in bodies)
            {
                var b = kv.Value;
                if (!b.rig.root.activeSelf || b.head == null) continue;
                bool near = (b.rig.root.transform.position - camPos).sqrMagnitude < 26f * 26f;
                if (!near) { if (b.faceOn) { ClearFace(b); b.faceOn = false; } continue; }
                var p = sim.Get(kv.Key); if (p == null || !p.alive) continue;
                int era = p.tribe >= 0 && p.tribe < sim.tribes.Count ? (int)sim.tribes[p.tribe].era : 0;
                float k = b.pelvis != null ? Mathf.Clamp(Vector3.Distance(b.head.position, b.pelvis.position) / 0.62f, 0.35f, 1.3f) : 1f;
                var fwd = b.rig.root.transform.forward;
                var headC = b.head.position + Vector3.up * 0.085f * k + fwd * 0.03f * k;
                float age = p.AgeYears;
                bool asleep = sim.IsAsleep(p);
                var a = p.action.kind;
                float temp = world.TemperatureAt(p.pos);
                // how hard they are working, and how dirty that is
                bool hard = a == ActionKind.Build || a == ActionKind.Hunt || a == ActionKind.Flee || a == ActionKind.Dance || a == ActionKind.Plant || a == ActionKind.Bury || (a == ActionKind.Work && era <= 6);
                bool earthy = a == ActionKind.Build || a == ActionKind.Plant || a == ActionKind.Gather || a == ActionKind.Forage || a == ActionKind.Bury || (a == ActionKind.Work && era <= 5);
                faceState.TryGetValue(kv.Key, out var st);
                float gm = dt * Mathf.Max(1f, EvolutionGame.Instance != null ? EvolutionGame.Instance.CurrentSpeed() : 1f);
                st.x = Mathf.MoveTowards(st.x, hard && b.rig.visSpeed > 0.6f || a == ActionKind.Dance ? 1f : 0f, gm / 120f);
                st.y = asleep || (hour > 20f && a == ActionKind.Idle) ? Mathf.MoveTowards(st.y, 0f, gm / 600f) : Mathf.MoveTowards(st.y, earthy && era <= 6 ? 1f : st.y, gm / 900f);
                st.z = Mathf.MoveTowards(st.z, b.heat * (hard ? 1f : 0.55f), gm / 200f);
                faceState[kv.Key] = st;
                float freck = b.tone == 0 ? (Hash01(p.id, 1) < 0.38f ? 0.55f + Hash01(p.id, 2) * 0.45f : 0f) : b.tone == 1 && Hash01(p.id, 1) < 0.1f ? 0.4f : 0f;
                if (age < 4f) freck *= 0.2f;
                float lines = Mathf.Clamp01((age - 34f) / 32f);
                bool festival = a == ActionKind.Dance;
                float ochre = era <= 1 && festival && age >= 8f ? 1f : 0f;
                float tattoo = era <= 3 && age >= 16f && Hash01(p.id, 3) < 0.28f ? 0.75f : 0f;
                float cold = asleep ? 0f : Mathf.Clamp01((6f - temp) / 14f);
                float cheekDirt = age >= 2f && age < 12f && era <= 4 && Hash01(p.id, 4) < 0.6f ? 0.5f + Hash01(p.id, 5) * 0.5f : 0f;
                float grey = Mathf.Clamp01((age - 33f) / 16f) * (0.5f + Hash01(p.id, 6) * 0.5f);
                float hands = age >= 15f && (era <= 4 ? Hash01(p.id, 7) < 0.8f : era <= 6 ? Hash01(p.id, 7) < 0.4f : Hash01(p.id, 7) < 0.1f) ? 0.75f : 0f;
                var A = new Vector4(freck, lines, ochre, tattoo);
                var B = new Vector4(cold, st.x, cheekDirt, st.z);
                var C = new Vector4(st.y, grey, hands, 0f);
                if (TestFaceA.x >= 0f) A = TestFaceA; if (TestFaceB.x >= 0f) B = TestFaceB; if (TestFaceC.x >= 0f) C = TestFaceC;
                Vector3 hr = b.handR != null ? b.handR.position : Vector3.one * 9999f, hl = b.handL != null ? b.handL.position : Vector3.one * 9999f;
                Vector3 er = b.lowerArmR != null ? b.lowerArmR.position : Vector3.one * 9999f, el = b.lowerArmL != null ? b.lowerArmL.position : Vector3.one * 9999f;
                float r = 0.115f * k;
                foreach (var smr in b.skin) if (smr != null) SetFace(smr, headC, r, fwd, hr, hl, er, el, A, B, C);
                foreach (var hx in new Renderer[] { b.hair, b.hairFringe }) if (hx != null) SetFace(hx, headC, r, fwd, hr, hl, er, el, A, B, C);
                foreach (var hx in b.hairExtras) if (hx != null) SetFace(hx, headC, r, fwd, hr, hl, er, el, A, B, C);
                b.faceOn = true; FacesDrawn++;
            }
        }

        void SetFace(Renderer smr, Vector3 headC, float r, Vector3 fwd, Vector3 hr, Vector3 hl, Vector3 er, Vector3 el, Vector4 A, Vector4 B, Vector4 C)
        {
            smr.GetPropertyBlock(facePb);
            facePb.SetVector(HeadId, new Vector4(headC.x, headC.y, headC.z, r));
            facePb.SetVector(HeadFId, fwd);
            facePb.SetVector(HandRId, hr); facePb.SetVector(HandLId, hl); facePb.SetVector(ElbRId, er); facePb.SetVector(ElbLId, el);
            facePb.SetVector(FaceAId, A); facePb.SetVector(FaceBId, B); facePb.SetVector(FaceCId, C);
            smr.SetPropertyBlock(facePb);
        }

        void ClearFace(Body b)
        {
            void Off(Renderer smr) { if (smr == null) return; smr.GetPropertyBlock(facePb); facePb.SetVector(HeadId, Vector4.zero); facePb.SetVector(FaceCId, Vector4.zero); smr.SetPropertyBlock(facePb); }
            foreach (var smr in b.skin) Off(smr);
            Off(b.hair); Off(b.hairFringe); foreach (var hx in b.hairExtras) Off(hx);
        }

        /// <summary>For the visual test: what the face numbers are for a person.</summary>
        public string FaceReport(int id)
        {
            if (!bodies.TryGetValue(id, out var b) || b.skin.Count == 0 || b.skin[0] == null) return "no body";
            b.skin[0].GetPropertyBlock(facePb);
            return $"head {facePb.GetVector(HeadId)} A {facePb.GetVector(FaceAId)} B {facePb.GetVector(FaceBId)} C {facePb.GetVector(FaceCId)}";
        }
    }
}

namespace Evolution.Game
{
    public partial class CreatureView
    {
        // ------------------------------------------------------------ night at the fire

        readonly Dictionary<int, (long hour, int id)> watch = new Dictionary<int, (long, int)>();
        public static int NightWatchers, Dozers, WarmHands;

        /// <summary>In the Stone Age camps one grown-up sits up by the fire in the first hours of the night, keeping it
        /// in and an eye out (shown sitting; the simulation counts the rest as sleep).</summary>
        bool NightWatch(Person p)
        {
            if (p.tribe < 0 || p.tribe >= sim.tribes.Count) return false;
            var t = sim.tribes[p.tribe];
            float h = world.HourOfDay;
            if (((int)t.era > 1 && !sim.Raided(t)) || !t.HasFire || !(h > 21f || h < 1.5f) || p.AgeYears < 18f || p.AgeYears > 50f) return false;
            if (Vec2.Dist(p.pos, t.fire.pos) > 9f) return false;
            long hr = world.minute / 60;
            if (!watch.TryGetValue(t.id, out var w) || w.hour != hr)
            {
                // the same one all night (chosen by the night), the nearest fit adult asleep near the fire
                int best = -1; long night = world.minute / 1440; float bd = float.MaxValue;
                foreach (var q in sim.Members(t.id))
                {
                    if (!q.alive || !sim.IsAsleep(q) || q.AgeYears < 18f || q.AgeYears > 50f || Vec2.Dist(q.pos, t.fire.pos) > 9f) continue;
                    float score = Hash01(q.id, (int)night);
                    if (score < bd) { bd = score; best = q.id; }
                }
                w = (hr, best); watch[t.id] = w;
            }
            if (w.id != p.id) return false;
            NightWatchers++;
            return true;
        }

        /// <summary>Small children kept up late by the fire nod off where they sit and lie down on the spot.</summary>
        bool Dozing(Person p)
        {
            float h = world.HourOfDay;
            if (p.AgeYears < 2f || p.AgeYears >= 9f || !(h > 21.3f || h < 4f)) return false;
            var k = p.action.kind;
            if (k != ActionKind.WarmUp && k != ActionKind.Idle && k != ActionKind.Socialize) return false;
            if (p.tribe < 0 || p.tribe >= sim.tribes.Count || !sim.tribes[p.tribe].HasFire || Vec2.Dist(p.pos, sim.tribes[p.tribe].fire.pos) > 8f) return false;
            Dozers++;
            return true;
        }

        /// <summary>Warming up on a cold night: both hands held out to the flames.</summary>
        void HandsToFire(Vector3 camPos)
        {
            WarmHands = 0;
            int[] why = new int[6];
            float h = world.HourOfDay;
            foreach (var kv in bodies)
            {
                var b = kv.Value;
                if (!b.rig.root.activeSelf || b.upperArmL == null || b.upperArmR == null || b.carried) { why[0]++; continue; }
                if ((b.rig.root.transform.position - camPos).sqrMagnitude > 40f * 40f) { why[1]++; continue; }
                var p = sim.Get(kv.Key);
                if (p == null || p.action.kind != ActionKind.WarmUp) { why[2]++; continue; }
                if (p.AgeYears < 4f || b.babyMode != 0 || StoryTeller(p)) { why[3]++; continue; }
                if (world.TemperatureAt(p.pos) > 12f && !(h > 20f || h < 6f)) { why[4]++; continue; }
                Fire near = null; float nd = 4.5f * 4.5f;
                foreach (var f in world.fires) if (f.alive && f.kind != FireKind.Wild) { float d = Vec2.SqrDist(f.pos, p.pos); if (d < nd) { nd = d; near = f; } }
                if (near == null) { why[5]++; continue; }
                var fp = WorldView.ToWorld(world, near.pos, 0.6f);
                var rot = b.rig.facing;
                var toF = fp - b.rig.root.transform.position; toF.y = 0f; if (toF.sqrMagnitude < 0.01f) continue;
                toF.Normalize();
                // turned to face the flames
                b.rig.facing = Quaternion.Slerp(b.rig.facing, Quaternion.LookRotation(toF), Mathf.Clamp01(Time.deltaTime * 2f)); rot = b.rig.facing;
                float sc = b.pelvis != null && b.head != null ? Mathf.Clamp(Vector3.Distance(b.head.position, b.pelvis.position) / 0.62f, 0.35f, 1.3f) : 1f;
                float wave = 0.85f + Mathf.Sin(Time.time * 0.6f + p.id) * 0.1f;
                Vector3 side = Vector3.Cross(Vector3.up, toF);
                var chest = b.upperArmL.position * 0.5f + b.upperArmR.position * 0.5f;
                Vector3 l = chest + toF * 0.42f * sc + side * -0.12f * sc - Vector3.up * 0.05f * sc, r = chest + toF * 0.42f * sc + side * 0.12f * sc - Vector3.up * 0.05f * sc;
                TwoBoneIK(b.upperArmL, b.lowerArmL, b.handL, l, rot * Vector3.left + Vector3.down, wave);
                TwoBoneIK(b.upperArmR, b.lowerArmR, b.handR, r, rot * Vector3.right + Vector3.down, wave);
                WarmHands++;
            }
            WarmWhy = $"inactive {why[0]} far {why[1]} not warming {why[2]} child/story {why[3]} warm day {why[4]} no fire {why[5]}";
        }
        public static string WarmWhy = "";
    }
}
