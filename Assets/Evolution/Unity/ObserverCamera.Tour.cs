using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round fifteen: the town tour. The camera drifts from one life scene of the watched town to the next (the
    /// market, the workshop, the park, the disco after dark), circling each slowly for a while, and glides between them.</summary>
    public partial class ObserverCamera
    {
        public bool Tour;
        public string TourStop { get; private set; }
        public static int TourStops;
        float tourTime = 999f, tourAngle;
        AgeLife.Vig tourAt;
        Vector3 tourFromPos; Quaternion tourFromRot;
        readonly List<string> tourSeen = new List<string>();
        const float TourStay = 14f, TourGlide = 2.5f;

        public void SetTour(bool on)
        {
            Tour = on; tourTime = 999f; tourAt = null; tourSeen.Clear();
            if (on) { Director = false; following = false; flying = false; }
        }

        /// <summary>The next scene to visit: a shown one near where we are looking, not seen lately, nearest first.</summary>
        public static int TourNowPicks;      // for the visual test: stops chosen because something was on there
        AgeLife.Vig NextTourStop()
        {
            var al = AgeLife.Instance; if (al == null) return null;
            Vector3 here = tourAt != null ? tourAt.look : transform.position;
            AgeLife.Vig best = null; float bestD = float.MaxValue;
            // what's on now first (a market, a wedding, the boats coming in), then the scenes that are always there
            for (int pass = 0; pass < 3 && best == null; pass++)
            {
                foreach (var v in al.Scenes)
                {
                    if (v == null || v.go == null || !v.go.activeInHierarchy || v == tourAt) continue;
                    if (pass < 2 && tourSeen.Contains(v.name)) continue;
                    if (pass == 0 && (!al.Happening(v) || al.AlwaysThere(v))) continue;
                    float d = (v.look - here).sqrMagnitude;
                    if (d > 900f * 900f) continue;
                    if (d < bestD) { bestD = d; best = v; }
                }
                if (best != null && pass == 0) TourNowPicks++;
                if (best == null && pass == 1) tourSeen.Clear();
            }
            return best;
        }

        void TourUpdate(EvolutionGame game, float dt)
        {
            var world = game.Sim.world;
            tourTime += dt;
            if (tourAt == null || tourAt.go == null || !tourAt.go.activeInHierarchy || tourTime > TourStay)
            {
                var next = NextTourStop();
                if (next == null) { if (tourAt == null) { Tour = false; return; } tourTime = 0f; }
                else
                {
                    tourAt = next; tourTime = 0f; TourStops++;
                    tourSeen.Add(next.name); if (tourSeen.Count > 24) tourSeen.RemoveAt(0);
                    tourFromPos = transform.position; tourFromRot = transform.rotation;
                    tourAngle = Random.Range(0f, 360f);
                    TourStop = Caption(next.name); TourTown = AgeLife.Instance?.Town?.name;
                }
            }
            if (tourAt == null) return;
            // circle the scene slowly at its own viewing distance
            float a = (tourAngle + tourTime * 4f) * Mathf.Deg2Rad, r = tourAt.view * 0.8f;
            var look = tourAt.look;
            var dr = tourAt.go.GetComponentInChildren<Driver>(); if (dr != null) look = dr.transform.position + Vector3.up * 1.2f;
            var pos = look + new Vector3(Mathf.Cos(a) * r, tourAt.view * 0.5f, Mathf.Sin(a) * r);      // high enough to clear the houses round a scene
            if (dr != null) { var fw = dr.transform.forward; fw.y = 0f; if (fw.sqrMagnitude > 0.01f) pos = look - fw.normalized * tourAt.view * 0.8f + Vector3.up * tourAt.view * 0.4f; }      // street scenes: behind them, along the street
            pos.y = Mathf.Max(pos.y, world.HeightAt(new Vec2(pos.x, pos.z)) + 1.8f);
            var rot = Quaternion.LookRotation(look - pos);
            float k = Mathf.Clamp01(tourTime / TourGlide); k = k * k * (3f - 2f * k);
            transform.SetPositionAndRotation(Vector3.Lerp(tourFromPos, pos, k), Quaternion.Slerp(tourFromRot, rot, k));
            yaw = transform.eulerAngles.y; pitch = transform.eulerAngles.x;
            Simulation.WatchPoint = new Vec2(look.x, look.z);
        }

        float lastTownShot = -999f;
        /// <summary>For the visual test: the documentary on, cutting straight to a town scene.</summary>
        public bool ForceTownShot(EvolutionGame game) { SetDirector(true); bool ok = TownShot(game); shotTime = 0f; return ok; }
        public static int TownShots;
        /// <summary>The documentary's town shot: one of the town's scenes on show, circled slowly from above.</summary>
        bool TownShot(EvolutionGame game)
        {
            var al = AgeLife.Instance; if (al == null || al.Town == null) return false;
            var shown = new List<AgeLife.Vig>();
            foreach (var v in al.Scenes) if (v != null && v.go != null && v.go.activeInHierarchy && v.view < 45f) shown.Add(v);
            if (shown.Count == 0) return false;
            var pick = shown[Random.Range(0, shown.Count)];
            shotCenter = pick.look; shotTrack = null; shotKind = 7;
            shotRadius = pick.view * 0.85f; shotHeight = pick.view * 0.35f; shotFov = 50f; shotLength = 12f;
            shotAngle = BestAngle(game, shotCenter, shotRadius, shotHeight);
            Say(Lead(al.Town.name) + Caption(pick.name).ToLowerInvariant());
            TownShots++;
            return true;
        }
        static readonly string[] Leads = { "Meanwhile in {0}:", "In {0}:", "A day in {0}:" };
        /// <summary>A short lead for the narration, already in the game's language (the subtitle text is shown as is).</summary>
        static string Lead(string town) => Loc.T(string.Format(Leads[Random.Range(0, Leads.Length)], town)) + " ";

        /// <summary>"Z8 the disco" → "the disco": the scene's name without its test prefix, for the caption.</summary>
        public static string Caption(string name)
        {
            int sp = name.IndexOf(' ');
            string s = (sp > 0 && sp <= 4 ? name.Substring(sp + 1) : name).Trim();
            s = Loc.T(s);      // the scene names are in el.txt as tour captions
            return s.Length > 0 ? char.ToUpper(s[0]) + s.Substring(1) : s;
        }
        public string TourTown { get; private set; }
    }
}
