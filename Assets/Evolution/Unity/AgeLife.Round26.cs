using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round twenty-six: autumn and the olive press by age (the olive mill, chestnuts on the corner, back to school
    /// at the stationer's, boiling the must); work on the roads and the railway by age (road menders and the steam
    /// roller, the level crossing, the signal box, the tram depot, laying asphalt); and elections (posters going up, the
    /// rally under the balcony, the queue to vote, the count by lamplight with the winners cheering and the losers glum).</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round26Builders()
        {
            yield return OliveMill; yield return Chestnuts; yield return Stationer; yield return MustBoiling;
            yield return RoadMenders; yield return LevelCrossing; yield return SignalBox; yield return TramDepot; yield return Asphalt;
            yield return Posters; yield return Rally; yield return VoteQueue; yield return TheCount;
        }

        bool OliveSeason => D >= 300 || D <= 30;
        bool ChestnutSeason => D >= 270 || D <= 60;
        /// <summary>Every fourth year, the month before the vote (days 270-300); the count on the last evening.</summary>
        bool ElectionSeason => world.Year % 4 == 2 && D >= 270 && D <= 300;
        bool VotingDay => world.Year % 4 == 2 && D >= 299 && D <= 300;

        // ------------------------------------------------------------ autumn and the olive press

        void OliveMill()
        {
            var v = PlaceRetry("F1 the olive mill", 4, 10, () => (OliveSeason && (Day || Dusk)) || TestAll, 6f, 80f, 7f, 7f, 2f); if (v == null) return;
            Paved(v, 7f); FaceFront(v); var tr = v.go.transform;
            // the mill house open at the front; the fruit pressed by age: millstones turned by a horse, then the iron
            // hydraulic press with its stack of round mats, then steel tanks and a centrifuge; oil running green-gold into a vat
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, 0.05f, 1f), new Vector3(9f, 0.1f, 7f));
            P(tr, PrimitiveType.Cube, era >= 7 ? Whitewash : PaleStone, new Vector3(0, 2f, 4.4f), new Vector3(9f, 4f, 0.3f));
            foreach (float x in new[] { -4.4f, 4.4f }) P(tr, PrimitiveType.Cube, era >= 7 ? Whitewash : PaleStone, new Vector3(x, 2f, 1.2f), new Vector3(0.3f, 4f, 6.6f));
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 4.2f, 1.6f), new Vector3(9.4f, 0.3f, 7.4f));
            var oil = GlowMat(new Color(0.75f, 0.7f, 0.15f), 0.6f);
            Transform turn = null;
            if (era <= 5)
            {
                P(tr, PrimitiveType.Cylinder, PaleStone, new Vector3(-1.5f, 0.45f, 2f), new Vector3(3.2f, 0.4f, 3.2f));      // the basin
                turn = new GameObject("Stones").transform; turn.SetParent(tr, false); turn.localPosition = new Vector3(-1.5f, 0.85f, 2f);
                foreach (float s in new[] { -0.7f, 0.7f }) P(turn, PrimitiveType.Cylinder, PaleStone, new Vector3(s, 0.55f, 0), new Vector3(1.2f, 0.25f, 1.2f), new Vector3(0, 0, 90f));
                P(turn, PrimitiveType.Cylinder, Wood, new Vector3(0, 0.55f, 0), new Vector3(0.12f, 1.6f, 0.12f), new Vector3(0, 0, 90f));
                P(turn, PrimitiveType.Cylinder, Wood, new Vector3(0, 0.55f, -1.7f), new Vector3(0.1f, 1.2f, 0.1f), new Vector3(90f, 0, 0));      // the beam the horse pulls
                Horse(turn, new Vector3(0, -0.85f, -3f), 90f, 401, "Walk");
                // the press beside it: mats of pulp stacked under a wooden screw
                P(tr, PrimitiveType.Cube, Wood, new Vector3(2.4f, 1.6f, 2.6f), new Vector3(0.25f, 3.2f, 0.25f)); P(tr, PrimitiveType.Cube, Wood, new Vector3(3.8f, 1.6f, 2.6f), new Vector3(0.25f, 3.2f, 0.25f));
                P(tr, PrimitiveType.Cube, Wood, new Vector3(3.1f, 3.1f, 2.6f), new Vector3(1.7f, 0.3f, 0.3f));
            }
            else if (era <= 6)
            {
                // the hydraulic press: an iron frame, a stack of round mats of pulp, oil trickling down into the stone trough
                foreach (float x in new[] { -1.9f, -0.5f }) P(tr, PrimitiveType.Cylinder, Metal(new Color(0.3f, 0.3f, 0.32f)), new Vector3(x, 1.6f, 2.4f), new Vector3(0.18f, 1.6f, 0.18f));
                P(tr, PrimitiveType.Cube, Metal(new Color(0.3f, 0.3f, 0.32f)), new Vector3(-1.2f, 3.2f, 2.4f), new Vector3(1.8f, 0.3f, 0.5f));
                for (int m = 0; m < 14; m++) P(tr, PrimitiveType.Cylinder, m % 2 == 0 ? Straw : Paint(new Color(0.35f, 0.3f, 0.12f), 0.6f), new Vector3(-1.2f, 0.5f + m * 0.12f, 2.4f), new Vector3(1.1f, 0.05f, 1.1f), default, false);
                P(tr, PrimitiveType.Cube, PaleStone, new Vector3(-1.2f, 0.2f, 2.4f), new Vector3(1.8f, 0.4f, 1.6f));
            }
            else
            {
                var steel = Metal(new Color(1.05f, 1.05f, 1.08f));
                for (int k = 0; k < 3; k++) P(tr, PrimitiveType.Cylinder, steel, new Vector3(-3f + k * 1.5f, 1.3f, 3f), new Vector3(1.1f, 1.3f, 1.1f));
                P(tr, PrimitiveType.Cube, steel, new Vector3(1.2f, 0.7f, 2.6f), new Vector3(2.4f, 1.2f, 1f));      // the decanter
                P(tr, PrimitiveType.Cube, Paint(new Color(0.3f, 0.6f, 0.35f), 0.5f), new Vector3(3f, 0.9f, 3.2f), new Vector3(1f, 1.6f, 0.6f));      // the washer and hopper
            }
            // the oil running into the vat, the miller, sacks of olives and the people waiting with them
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(1.5f, 0.45f, 0.8f), new Vector3(1f, 0.45f, 1f));
            P(tr, PrimitiveType.Cylinder, oil, new Vector3(1.5f, 0.88f, 0.8f), new Vector3(0.9f, 0.02f, 0.9f), default, false);
            P(tr, PrimitiveType.Cylinder, oil, new Vector3(1.5f, 1.2f, 1.2f), new Vector3(0.05f, 0.4f, 0.05f), default, false);
            var miller = Person(tr, "Idle_Talking_Loop", new Vector3(0.4f, 0.1f, 0.6f), 180f); if (miller != null) Dress(miller, Cloth(new Color(0.55f, 0.5f, 0.42f)), false);
            var sack = Cloth(new Color(0.75f, 0.65f, 0.45f));
            for (int s = 0; s < 8; s++) P(tr, PrimitiveType.Capsule, sack, new Vector3(-3.5f + (s % 4) * 0.7f, 0.45f, -1.2f - (s / 4) * 0.8f), new Vector3(0.55f, 0.4f, 0.55f));
            for (int p = 0; p < 3; p++) Person(tr, p == 1 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-0.8f + p * 0.9f, 0.1f, -1.4f), 10f - p * 15f, p == 2);
            float t = 0f; v.tick = dt => { t += dt; if (turn != null) turn.localRotation = Quaternion.Euler(0, t * 14f, 0); };
            v.look = L(v, new Vector3(0, 1.2f, 1.5f)); v.view = 13f;
        }

        void Chestnuts()
        {
            var v = PlaceRetry("F2 roast chestnuts on the corner", 4, 10, () => (ChestnutSeason && (Dusk || (H > 15f && H < 21.5f))) || TestAll, 4f, 60f, 3f, 3f, 2f); if (v == null) return;
            Paved(v, 3f); FaceFront(v); var tr = v.go.transform;
            // the chestnut man's cart with its charcoal brazier, chestnuts split and roasting on the grill, smoke curling up,
            // paper cones, people stopping with collars up
            var cart = Metal(new Color(0.2f, 0.2f, 0.22f));
            P(tr, PrimitiveType.Cube, cart, new Vector3(0, 0.6f, 0.6f), new Vector3(1.4f, 0.8f, 0.8f));
            foreach (float s in new[] { -0.75f, 0.75f }) P(tr, PrimitiveType.Cylinder, Paint(new Color(0.12f, 0.12f, 0.12f), 0.3f), new Vector3(s, 0.35f, 0.6f), new Vector3(0.6f, 0.04f, 0.6f), new Vector3(0, 0, 90f), false);
            P(tr, PrimitiveType.Cylinder, GlowMat(new Color(1f, 0.38f, 0.1f), 1.6f), new Vector3(0, 1.02f, 0.6f), new Vector3(1f, 0.02f, 0.6f), default, false);      // the glowing coals
            var nut = Paint(new Color(0.42f, 0.24f, 0.13f), 0.5f);
            for (int n = 0; n < 16; n++) P(tr, PrimitiveType.Sphere, nut, new Vector3(-0.4f + (n % 6) * 0.16f, 1.07f, 0.45f + (n / 6) * 0.14f), new Vector3(0.09f, 0.06f, 0.08f), default, false);
            Smoke(tr, new Vector3(0, 1.2f, 0.6f), 3f, 0.6f, new Color(0.75f, 0.75f, 0.75f, 0.5f), 4f, 0.5f);
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.3f, 0.3f, 0.3f)), new Vector3(0.55f, 1.6f, 0.85f), new Vector3(0.12f, 0.6f, 0.12f), default, false);      // the little chimney
            var man = Person(tr, "Idle_Talking_Loop", new Vector3(0, 0.05f, 1.4f), 180f); if (man != null) Dress(man, Cloth(new Color(0.25f, 0.22f, 0.2f)), false);
            for (int p = 0; p < 3; p++)
            {
                var c = Person(tr, p == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-0.9f + p * 0.9f, 0.05f, -0.4f - (p % 2) * 0.3f), 0f, p == 2);
                if (c != null && p == 1) P(c.transform, PrimitiveType.Cylinder, Paint(new Color(1.1f, 1.08f, 1f), 0.3f), new Vector3(0.25f, 1.05f, 0.25f), new Vector3(0.08f, 0.14f, 0.08f), default, false);
            }
            v.look = L(v, new Vector3(0, 1.1f, 0.4f)); v.view = 7f;
        }

        void Stationer()
        {
            var v = PlaceRetry("F3 back to school at the stationer's", 5, 10, () => (D >= 250 && D <= 262 && Day) || TestAll, 4f, 60f, 4f, 4f, 2f); if (v == null) return;
            Paved(v, 4f); FaceFront(v); var tr = v.go.transform;
            // the stationer's window full of exercise books, pencils and satchels hanging by the door, a mother and children
            // choosing, a boy trying a satchel on
            P(tr, PrimitiveType.Cube, Paint(new Color(0.95f, 0.8f, 0.62f), 0.4f), new Vector3(0, 1.8f, 1.8f), new Vector3(5f, 3.6f, 0.3f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.8f, 0.9f, 0.95f), 0.95f), new Vector3(-0.8f, 1.5f, 1.64f), new Vector3(2.6f, 1.8f, 0.02f), default, false);
            for (int s = 0; s < 3; s++) for (int b = 0; b < 8; b++) P(tr, PrimitiveType.Cube, Paint(Banner[(b + s * 2) % Banner.Length] * 1.2f, 0.4f), new Vector3(-1.9f + b * 0.3f, 0.9f + s * 0.5f, 1.55f), new Vector3(0.22f, 0.3f, 0.03f), default, false);
            P(tr, PrimitiveType.Cube, Wood, new Vector3(1.4f, 1.1f, 1.62f), new Vector3(1f, 2.2f, 0.05f));      // the door
            var bagC = new[] { new Color(0.75f, 0.15f, 0.15f), new Color(0.15f, 0.35f, 0.8f), new Color(0.5f, 0.3f, 0.15f), new Color(0.2f, 0.6f, 0.3f) };
            for (int b = 0; b < 4; b++) P(tr, PrimitiveType.Cube, Paint(bagC[b], 0.4f), new Vector3(2.35f, 0.7f + b * 0.55f, 1.4f), new Vector3(0.35f, 0.42f, 0.14f), default, false);
            P(tr, PrimitiveType.Cube, Paint(new Color(1.1f, 1.08f, 1f), 0.4f), new Vector3(0, 3.2f, 1.6f), new Vector3(3f, 0.45f, 0.06f), default, false);      // the sign
            var mum = Person(tr, "Idle_Talking_Loop", new Vector3(-0.6f, 0.05f, 0.4f), 0f);
            for (int k = 0; k < 2; k++) Person(tr, k == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(0.2f + k * 0.7f, 0.05f, 0.5f - k * 0.4f), k == 0 ? -40f : 20f, true);
            var shop = Person(tr, "Idle_Talking_Loop", new Vector3(1.4f, 0.05f, 1.1f), 180f); if (shop != null) Dress(shop, Cloth(new Color(0.35f, 0.4f, 0.55f)), false);
            v.look = L(v, new Vector3(0, 1.2f, 0.8f)); v.view = 8f;
        }

        void MustBoiling()
        {
            var v = PlaceRetry("F4 boiling the must for moustalevria", 2, 6, () => (D >= 240 && D <= 275 && Day) || TestAll, 6f, 90f, 4f, 4f, 2f); if (v == null) return;
            Paved(v, 4f); FaceFront(v); var tr = v.go.transform;
            // a big copper cauldron of grape must over a wood fire in the yard, women taking turns with the long paddle,
            // trays of the set sweet cooling on a table, baskets of grapes, children waiting for the first spoonful
            P(tr, PrimitiveType.Cylinder, Stone, new Vector3(0, 0.3f, 1f), new Vector3(1.6f, 0.3f, 1.6f));
            Fire(tr, new Vector3(0, 0.45f, 1f), 0.9f);
            P(tr, PrimitiveType.Cylinder, Copper, new Vector3(0, 0.95f, 1f), new Vector3(1.3f, 0.4f, 1.3f));
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.35f, 0.08f, 0.12f), 0.85f), new Vector3(0, 1.34f, 1f), new Vector3(1.15f, 0.02f, 1.15f), default, false);
            Smoke(tr, new Vector3(0, 1.5f, 1f), 3f, 0.9f, new Color(0.95f, 0.95f, 0.95f, 0.35f), 4f, 0.6f);      // steam
            var stirrer = Person(tr, "Idle_Loop", new Vector3(0.9f, 0.05f, 1f), 270f, false);
            Transform paddle = null;
            if (stirrer != null) { Dress(stirrer, Cloth(new Color(0.15f, 0.15f, 0.17f)), true); var pg = new GameObject("Paddle").transform; pg.SetParent(tr, false); pg.localPosition = new Vector3(0.45f, 1.5f, 1f); P(pg, PrimitiveType.Cylinder, Wood, new Vector3(0, 0, 0), new Vector3(0.04f, 0.7f, 0.04f), new Vector3(0, 0, 35f), false); paddle = pg; }
            P(tr, PrimitiveType.Cube, Wood, new Vector3(-2f, 0.75f, 0.3f), new Vector3(1.6f, 0.08f, 0.9f));
            foreach (float x in new[] { -2.7f, -1.3f }) foreach (float z in new[] { -0.05f, 0.65f }) P(tr, PrimitiveType.Cube, Wood, new Vector3(x, 0.37f, z), new Vector3(0.07f, 0.74f, 0.07f), default, false);
            for (int d = 0; d < 4; d++) P(tr, PrimitiveType.Cylinder, Paint(new Color(0.45f, 0.12f, 0.15f), 0.6f), new Vector3(-2.5f + (d % 2) * 0.8f, 0.82f, 0.1f + (d / 2) * 0.45f), new Vector3(0.35f, 0.03f, 0.35f), default, false);
            var grape = Paint(new Color(0.3f, 0.12f, 0.3f), 0.6f);
            for (int b = 0; b < 2; b++) { P(tr, PrimitiveType.Cylinder, Straw, new Vector3(1.8f + b * 0.8f, 0.25f, -0.2f), new Vector3(0.6f, 0.25f, 0.6f)); P(tr, PrimitiveType.Sphere, grape, new Vector3(1.8f + b * 0.8f, 0.52f, -0.2f), new Vector3(0.5f, 0.2f, 0.5f), default, false); }
            Person(tr, "Idle_Talking_Loop", new Vector3(-2f, 0.05f, -0.5f), 0f);
            for (int c = 0; c < 2; c++) Person(tr, "Idle_Loop", new Vector3(-0.6f + c * 0.7f, 0.05f, -0.4f), 20f - c * 30f, true);
            float t = 0f; v.tick = dt => { t += dt; if (paddle != null) paddle.localRotation = Quaternion.Euler(0, t * 60f, 0); };
            v.look = L(v, new Vector3(-0.6f, 1f, 0.6f)); v.view = 9f;
        }

        // ------------------------------------------------------------ work on the roads and the railway

        void RoadMenders()
        {
            var v = V("F5 road menders and the steam roller", 4, 6, () => (Day && Dry && Wd < 6) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(417); ClearPath(path);
            // along a stretch of street: men sitting on heaps of stone breaking it small with hammers, others spreading it,
            // and from the age of industry a steam roller going slowly up and down over it, smoke from its chimney
            var stones = Paint(new Color(0.62f, 0.6f, 0.56f), 0.2f);
            int mid = path.Count / 2; var a = path[Mathf.Max(0, mid - 1)]; var b = path[Mathf.Min(path.Count - 1, mid + 1)];
            var along = (b - a); along.y = 0f; if (along.sqrMagnitude < 0.01f) along = Vector3.forward; along.Normalize();
            var side = Vector3.Cross(Vector3.up, along);
            var tr = v.go.transform; tr.position = path[mid]; tr.rotation = Quaternion.LookRotation(along);
            P(tr, PrimitiveType.Cube, stones, new Vector3(0, 0.03f, 0), new Vector3(3.6f, 0.08f, 16f), default, false);      // the fresh stone
            Transform hammerArm = null;
            for (int h = 0; h < 3; h++)
            {
                var heap = P(tr, PrimitiveType.Sphere, stones, new Vector3(Lane + 1.2f, 0.1f, -5f + h * 5f), new Vector3(1.4f, 0.55f, 1.2f));
                var m = Person(tr, "Crouch_Idle_Loop", new Vector3(Lane + 0.3f, 0.02f, -5f + h * 5f), 90f);
                if (m != null && h == 1) { var hg = new GameObject("Hammer").transform; hg.SetParent(m.transform, false); hg.localPosition = new Vector3(0.3f, 0.6f, 0.4f); P(hg, PrimitiveType.Cylinder, Wood, new Vector3(0, 0.15f, 0), new Vector3(0.03f, 0.18f, 0.03f), default, false); P(hg, PrimitiveType.Cube, Metal(new Color(0.3f, 0.3f, 0.3f)), new Vector3(0, 0.34f, 0), new Vector3(0.14f, 0.07f, 0.07f), default, false); hammerArm = hg; }
            }
            for (int s = 0; s < 2; s++) Person(tr, "Idle_Loop", new Vector3(-0.8f + s * 1.5f, 0.02f, 3f + s * 2f), 180f * s);
            Transform roller = null;
            if (era >= 5)
            {
                roller = new GameObject("Steam roller").transform; roller.SetParent(tr, false);
                var green = Metal(new Color(0.15f, 0.35f, 0.2f)); var black = Paint(new Color(0.1f, 0.1f, 0.1f), 0.5f);
                P(roller, PrimitiveType.Cylinder, black, new Vector3(0, 0.7f, 1.6f), new Vector3(1.4f, 0.8f, 1.4f), new Vector3(0, 0, 90f));      // the front roll
                P(roller, PrimitiveType.Cylinder, green, new Vector3(0, 1.3f, 0), new Vector3(0.9f, 1.2f, 0.9f), new Vector3(90f, 0, 0));       // the boiler
                foreach (float x in new[] { -0.8f, 0.8f }) P(roller, PrimitiveType.Cylinder, black, new Vector3(x, 0.8f, -1.3f), new Vector3(1.6f, 0.2f, 1.6f), new Vector3(0, 0, 90f));
                P(roller, PrimitiveType.Cylinder, black, new Vector3(0, 2.4f, 1f), new Vector3(0.25f, 0.6f, 0.25f));
                P(roller, PrimitiveType.Cube, green, new Vector3(0, 2.3f, -1.5f), new Vector3(1.6f, 0.08f, 1.2f));
                Smoke(roller, new Vector3(0, 3f, 1f), 4f, 0.8f, new Color(0.35f, 0.35f, 0.35f, 0.6f), 5f, 0.9f);
                Person(roller, "Idle_Loop", new Vector3(0, 0.55f, -1.5f), 0f);
            }
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                if (roller != null) roller.localPosition = new Vector3(0, 0, Mathf.PingPong(t * 0.6f, 10f) - 5f);
                if (hammerArm != null) hammerArm.localRotation = Quaternion.Euler(Mathf.Abs(Mathf.Sin(t * 3.2f)) * 80f - 20f, 0, 0);
            };
            v.look = tr.position + Vector3.up * 1.2f; v.view = 14f; v.camDir = -along;
        }

        void LevelCrossing()
        {
            var v = PlaceRetry("F6 the level crossing", 5, 10, () => (H > 6f && H < 22f) || TestAll, 20f, 160f, 10f, 10f, 2f); if (v == null) return;
            Paved(v, 10f); FaceFront(v); var tr = v.go.transform;
            // a short stretch of line across a lane: sleepers and rails, the keeper's hut, the barriers (white with red bands)
            // coming down, a train running across, and a cart or a car waiting on the lane
            var sleeper = Wood; var rail = Metal(new Color(0.45f, 0.45f, 0.48f));
            for (int s = 0; s < 26; s++) P(tr, PrimitiveType.Cube, sleeper, new Vector3(-13f + s, 0.06f, 2f), new Vector3(0.25f, 0.1f, 2.4f), default, false);
            foreach (float z in new[] { 1.3f, 2.7f }) P(tr, PrimitiveType.Cube, rail, new Vector3(0, 0.16f, z), new Vector3(26f, 0.1f, 0.08f), default, false);
            P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.82f, 0.76f), 0.2f), new Vector3(0, 0.04f, 0f), new Vector3(3.6f, 0.06f, 12f), default, false);      // the lane across
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(3.6f, 1.2f, -1.4f), new Vector3(1.8f, 2.4f, 1.8f));      // the keeper's hut
            P(tr, PrimitiveType.Cube, Roof, new Vector3(3.6f, 2.5f, -1.4f), new Vector3(2.2f, 0.2f, 2.2f));
            var keeper = Person(tr, "Idle_Loop", new Vector3(2.6f, 0.05f, -1f), 270f); if (keeper != null) Dress(keeper, Cloth(new Color(0.18f, 0.2f, 0.3f)), false);
            var arms = new List<Transform>();
            var bar = Paint(new Color(1.15f, 1.15f, 1.1f), 0.4f); var red = Paint(new Color(0.85f, 0.12f, 0.1f), 0.4f);
            foreach (float z in new[] { -0.2f, 4.2f })
            {
                float sx = z < 1f ? 2.2f : -2.2f;
                P(tr, PrimitiveType.Cube, bar, new Vector3(sx, 0.55f, z), new Vector3(0.25f, 1.1f, 0.25f));
                var arm = new GameObject("Barrier").transform; arm.SetParent(tr, false); arm.localPosition = new Vector3(sx, 1f, z);
                for (int k = 0; k < 4; k++) P(arm, PrimitiveType.Cube, k % 2 == 0 ? bar : red, new Vector3(-Mathf.Sign(sx) * (0.5f + k), 0, 0), new Vector3(1f, 0.1f, 0.1f), default, false);
                arms.Add(arm);
            }
            // the waiting cart (horse) or car
            if (era <= 6) Horse(tr, new Vector3(0, 0.05f, -4.5f), 0f, 417, "Idle");
            else { var car = new GameObject("Car").transform; car.SetParent(tr, false); car.localPosition = new Vector3(0.6f, 0.05f, -5f); P(car, PrimitiveType.Cube, Paint(Banner[tribe.id % Banner.Length] * 1.1f, 0.7f), new Vector3(0, 0.7f, 0), new Vector3(1.8f, 0.9f, 4.2f)); P(car, PrimitiveType.Cube, Paint(new Color(0.15f, 0.18f, 0.22f), 0.9f), new Vector3(0, 1.35f, -0.2f), new Vector3(1.6f, 0.6f, 2.2f)); }
            Person(tr, "Idle_Loop", new Vector3(-1.2f, 0.05f, -3.5f), 0f, true);
            // the train: an engine (black steam to the age of engines, red diesel after) and three carriages
            var train = new GameObject("Train").transform; train.SetParent(tr, false);
            var eng = era <= 6 ? Paint(new Color(0.08f, 0.08f, 0.08f), 0.5f) : Metal(new Color(0.75f, 0.15f, 0.1f));
            P(train, PrimitiveType.Cube, eng, new Vector3(0, 1.6f, 2f), new Vector3(8f, 2.4f, 2.6f));
            if (era <= 6) { P(train, PrimitiveType.Cylinder, eng, new Vector3(3f, 3.2f, 2f), new Vector3(0.5f, 0.6f, 0.5f)); Smoke(train, new Vector3(3f, 3.9f, 2f), 6f, 1.2f, new Color(0.4f, 0.4f, 0.4f, 0.6f), 4f, 1.2f); }
            var car0 = Paint(era <= 6 ? new Color(0.2f, 0.35f, 0.25f) : new Color(0.75f, 0.78f, 0.82f), 0.5f);
            for (int c = 0; c < 3; c++)
            {
                P(train, PrimitiveType.Cube, car0, new Vector3(-9f - c * 9f, 1.7f, 2f), new Vector3(8.4f, 2.6f, 2.6f));
                for (int w = 0; w < 5; w++) P(train, PrimitiveType.Cube, GlowMat(new Color(0.9f, 0.8f, 0.55f), 0.5f), new Vector3(-12f - c * 9f + w * 1.5f, 2.2f, 0.69f), new Vector3(0.9f, 0.6f, 0.02f), default, false);
            }
            float t = 0f;
            v.tick = dt =>
            {
                t += dt; float u = Mathf.Repeat(t / 30f, 1f);
                float down = Mathf.Clamp01(u / 0.08f) * Mathf.Clamp01((0.75f - u) / 0.08f);      // barriers down while the train goes by
                foreach (var a in arms) a.localRotation = Quaternion.Euler(0, 0, (a.localPosition.x > 0 ? 1f : -1f) * Mathf.Lerp(80f, 0f, down));
                float run = Mathf.Clamp01((u - 0.12f) / 0.55f);
                train.localPosition = new Vector3(Mathf.Lerp(60f, -70f, run), 0, 0);
                train.gameObject.SetActive(u > 0.1f && u < 0.7f);
            };
            v.look = L(v, new Vector3(0, 1.5f, 1f)); v.view = 18f;
        }

        void SignalBox()
        {
            var v = PlaceRetry("F7 the signalman in his box", 5, 8, () => true, 20f, 160f, 6f, 6f, 2f); if (v == null) return;
            Paved(v, 6f); FaceFront(v); var tr = v.go.transform;
            // the signal box: brick below, a glazed room above with the row of tall levers; the signalman pulling one, the
            // semaphore arm on its post by the line dropping to "clear" and rising again
            P(tr, PrimitiveType.Cube, Brick, new Vector3(0, 1.5f, 1.5f), new Vector3(4f, 3f, 3f));
            P(tr, PrimitiveType.Cube, Wood, new Vector3(0, 3.05f, 1.5f), new Vector3(4.2f, 0.1f, 3.2f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.75f, 0.88f, 0.95f), 0.95f), new Vector3(0, 4.1f, 0.05f), new Vector3(4f, 1.6f, 0.04f), default, false);      // the front windows
            foreach (float x in new[] { -2f, 2f }) P(tr, PrimitiveType.Cube, Wood, new Vector3(x, 4.1f, 1.5f), new Vector3(0.12f, 2f, 3f));
            P(tr, PrimitiveType.Cube, Wood, new Vector3(0, 4.1f, 3f), new Vector3(4f, 2f, 0.12f));
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 5.25f, 1.5f), new Vector3(4.6f, 0.3f, 3.6f));
            var lever = new List<Transform>();
            Color[] lc = { new Color(0.85f, 0.15f, 0.1f), new Color(0.85f, 0.15f, 0.1f), new Color(0.15f, 0.2f, 0.15f), new Color(1.1f, 1.05f, 0.3f), new Color(0.2f, 0.3f, 0.7f), new Color(0.85f, 0.15f, 0.1f) };
            for (int l = 0; l < 6; l++) { var lg = new GameObject("Lever").transform; lg.SetParent(tr, false); lg.localPosition = new Vector3(-1.3f + l * 0.5f, 3.15f, 1.6f); P(lg, PrimitiveType.Cube, Paint(lc[l], 0.5f), new Vector3(0, 0.55f, 0), new Vector3(0.07f, 1.1f, 0.07f), default, false); lever.Add(lg); }
            var sig = Person(tr, "Idle_Loop", new Vector3(0.4f, 3.12f, 2.2f), 180f); if (sig != null) Dress(sig, Cloth(new Color(0.18f, 0.2f, 0.3f)), false);
            // the line and the signal post
            foreach (float z in new[] { -2.2f, -3.4f }) P(tr, PrimitiveType.Cube, Metal(new Color(0.45f, 0.45f, 0.48f)), new Vector3(0, 0.12f, z), new Vector3(18f, 0.1f, 0.08f), default, false);
            for (int s = 0; s < 18; s++) P(tr, PrimitiveType.Cube, Wood, new Vector3(-9f + s, 0.05f, -2.8f), new Vector3(0.25f, 0.08f, 2f), default, false);
            P(tr, PrimitiveType.Cylinder, Paint(new Color(1.1f, 1.1f, 1.05f), 0.4f), new Vector3(5f, 3f, -1.2f), new Vector3(0.18f, 3f, 0.18f));
            var arm = new GameObject("Semaphore").transform; arm.SetParent(tr, false); arm.localPosition = new Vector3(5f, 5.4f, -1.35f);
            P(arm, PrimitiveType.Cube, Paint(new Color(0.85f, 0.12f, 0.1f), 0.4f), new Vector3(-0.7f, 0, 0), new Vector3(1.4f, 0.25f, 0.05f), default, false);
            P(arm, PrimitiveType.Cube, Paint(new Color(1.15f, 1.15f, 1.1f), 0.4f), new Vector3(-1.1f, 0, -0.01f), new Vector3(0.15f, 0.26f, 0.05f), default, false);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt; float u = Mathf.Repeat(t / 16f, 1f);
                float pull = Mathf.Clamp01(u / 0.1f) * Mathf.Clamp01((0.7f - u) / 0.1f);
                if (lever.Count > 2) lever[2].localRotation = Quaternion.Euler(0, 0, -30f * pull);
                arm.localRotation = Quaternion.Euler(0, 0, 40f * pull);      // the arm drops to clear
            };
            v.look = L(v, new Vector3(1f, 3f, 0f)); v.view = 14f;
        }

        void TramDepot()
        {
            var v = PlaceRetry("F8 the tram depot", 5, 8, () => true, 20f, 160f, 10f, 10f, 2f); if (v == null) return;
            Paved(v, 10f); FaceFront(v); var tr = v.go.transform;
            // a long brick shed open at the front with three bays, trams (cream and green, or red) standing in them on
            // their rails, a fitter crouching under one with a lamp, another on a ladder at the pole, the overhead wires
            P(tr, PrimitiveType.Cube, Concrete, new Vector3(0, 0.03f, 2f), new Vector3(15f, 0.06f, 12f), default, false);
            P(tr, PrimitiveType.Cube, Brick, new Vector3(0, 3f, 8f), new Vector3(15f, 6f, 0.4f));
            foreach (float x in new[] { -7.4f, -2.5f, 2.5f, 7.4f }) P(tr, PrimitiveType.Cube, Brick, new Vector3(x, 3f, 4f), new Vector3(0.6f, 6f, 8f));
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 6.2f, 4f), new Vector3(15.6f, 0.4f, 8.6f));
            var body = Paint(era <= 6 ? new Color(0.2f, 0.45f, 0.3f) : new Color(0.75f, 0.15f, 0.12f), 0.6f); var cream = Paint(new Color(1.1f, 1.05f, 0.85f), 0.5f);
            for (int b = 0; b < 3; b++)
            {
                float x = -5f + b * 5f;
                foreach (float r in new[] { -0.7f, 0.7f }) P(tr, PrimitiveType.Cube, Metal(new Color(0.45f, 0.45f, 0.48f)), new Vector3(x + r, 0.08f, 2f), new Vector3(0.08f, 0.06f, 12f), default, false);
                P(tr, PrimitiveType.Cylinder, Metal(new Color(0.2f, 0.2f, 0.2f)), new Vector3(x, 5.2f, 2f), new Vector3(0.03f, 6f, 0.03f), new Vector3(90f, 0, 0), false);      // the wire
                if (b == 1) continue;      // the middle bay is empty: the tram is out
                var tram = new GameObject("Tram").transform; tram.SetParent(tr, false); tram.localPosition = new Vector3(x, 0, b == 0 ? 3f : 1.5f);
                P(tram, PrimitiveType.Cube, body, new Vector3(0, 1.1f, 0), new Vector3(2.3f, 1.2f, 9f));
                P(tram, PrimitiveType.Cube, cream, new Vector3(0, 2.3f, 0), new Vector3(2.3f, 1.2f, 9f));
                for (int w = 0; w < 6; w++) foreach (float s in new[] { -1.16f, 1.16f }) P(tram, PrimitiveType.Cube, Paint(new Color(0.15f, 0.18f, 0.22f), 0.9f), new Vector3(s, 2.35f, -3.5f + w * 1.4f), new Vector3(0.02f, 0.8f, 1f), default, false);
                P(tram, PrimitiveType.Cube, Roof, new Vector3(0, 3f, 0), new Vector3(2.4f, 0.2f, 9.2f));
                P(tram, PrimitiveType.Cylinder, Metal(new Color(0.2f, 0.2f, 0.2f)), new Vector3(0, 4.1f, -1f), new Vector3(0.04f, 1.2f, 0.04f), new Vector3(-30f, 0, 0), false);      // the pole up to the wire
            }
            Person(tr, "Crouch_Idle_Loop", new Vector3(-3.4f, 0.05f, 0.5f), 90f);
            P(tr, PrimitiveType.Sphere, GlowMat(new Color(1f, 0.85f, 0.5f), 1.2f), new Vector3(-3.6f, 0.4f, 0.9f), new Vector3(0.12f, 0.12f, 0.12f), default, false);
            for (int k = 0; k < 2; k++) P(tr, PrimitiveType.Cube, Wood, new Vector3(5.9f + k * 0.5f, 1.6f, -0.2f), new Vector3(0.06f, 3.2f, 0.06f), new Vector3(-12f, 0, 0), false);      // a ladder
            for (int k = 0; k < 7; k++) P(tr, PrimitiveType.Cube, Wood, new Vector3(6.15f, 0.3f + k * 0.42f, -0.2f + k * 0.09f), new Vector3(0.5f, 0.04f, 0.05f), default, false);
            var climber = Person(tr, "Idle_Loop", new Vector3(6.15f, 1.6f, -0.55f), 0f);
            if (climber != null) Dress(climber, Cloth(new Color(0.2f, 0.3f, 0.5f)), false);
            Person(tr, "Idle_Talking_Loop", new Vector3(0, 0.05f, -1f), 30f);
            Person(tr, "Idle_Talking_Loop", new Vector3(0.9f, 0.05f, -0.5f), 230f);
            v.look = L(v, new Vector3(0, 2f, 2f)); v.view = 20f;
        }

        void Asphalt()
        {
            var v = V("F9 laying the asphalt", 6, 10, () => (Day && Dry && Wd < 6) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(529); ClearPath(path);
            int mid = path.Count / 2; var a = path[Mathf.Max(0, mid - 1)]; var b = path[Mathf.Min(path.Count - 1, mid + 1)];
            var along = (b - a); along.y = 0f; if (along.sqrMagnitude < 0.01f) along = Vector3.forward; along.Normalize();
            var tr = v.go.transform; tr.position = path[mid] + Vector3.up * 0.02f; tr.rotation = Quaternion.LookRotation(along);
            // half the road fresh and black, steaming; the tar boiler smoking, men raking the hot mix in orange vests, a
            // roller going over it, cones along the edge
            var tar = Paint(new Color(0.06f, 0.06f, 0.065f), 0.35f);
            P(tr, PrimitiveType.Cube, tar, new Vector3(-1.2f, 0.03f, 0), new Vector3(3f, 0.06f, 18f), default, false);
            Smoke(tr, new Vector3(-1.2f, 0.2f, -2f), 3f, 2.5f, new Color(0.85f, 0.85f, 0.85f, 0.25f), 3f, 0.3f);      // steam off the hot tar
            var boiler = Metal(new Color(0.15f, 0.15f, 0.15f));
            P(tr, PrimitiveType.Cylinder, boiler, new Vector3(Lane + 1.3f, 0.9f, 6f), new Vector3(1.2f, 0.9f, 1.2f), new Vector3(0, 0, 90f));
            Smoke(tr, new Vector3(Lane + 1.3f, 1.9f, 6.3f), 5f, 1f, new Color(0.25f, 0.25f, 0.25f, 0.6f), 5f, 1f);
            var vest = Cloth(new Color(1.2f, 0.5f, 0.1f));
            var rakers = new List<Transform>();
            for (int w = 0; w < 3; w++)
            {
                var m = Person(tr, "Idle_Loop", new Vector3(-1.5f + w * 0.8f, 0.05f, -3f + w * 2.5f), 180f);
                if (m == null) continue; Dress(m, vest, false);
                var rk = new GameObject("Rake").transform; rk.SetParent(m.transform, false); rk.localPosition = new Vector3(0.25f, 0.9f, 0.5f);
                P(rk, PrimitiveType.Cylinder, Wood, Vector3.zero, new Vector3(0.03f, 0.8f, 0.03f), new Vector3(55f, 0, 0), false);
                P(rk, PrimitiveType.Cube, Metal(new Color(0.4f, 0.4f, 0.4f)), new Vector3(0, -0.45f, 0.65f), new Vector3(0.5f, 0.05f, 0.08f), default, false);
                rakers.Add(rk);
            }
            var roller = new GameObject("Roller").transform; roller.SetParent(tr, false);
            var yellow = Metal(new Color(1.15f, 0.8f, 0.1f));
            P(roller, PrimitiveType.Cylinder, Metal(new Color(0.5f, 0.5f, 0.52f)), new Vector3(0, 0.6f, 1.3f), new Vector3(1.2f, 0.9f, 1.2f), new Vector3(0, 0, 90f));
            P(roller, PrimitiveType.Cylinder, Metal(new Color(0.5f, 0.5f, 0.52f)), new Vector3(0, 0.6f, -1.3f), new Vector3(1.2f, 0.9f, 1.2f), new Vector3(0, 0, 90f));
            P(roller, PrimitiveType.Cube, yellow, new Vector3(0, 1.3f, 0), new Vector3(1.7f, 0.8f, 2.2f));
            P(roller, PrimitiveType.Cube, Paint(new Color(0.15f, 0.18f, 0.22f), 0.9f), new Vector3(0, 2.1f, -0.2f), new Vector3(1.2f, 0.9f, 1f));
            var cone = Paint(new Color(1.2f, 0.4f, 0.1f), 0.4f);
            for (int c = 0; c < 6; c++) P(tr, PrimitiveType.Cylinder, cone, new Vector3(0.4f, 0.3f, -7.5f + c * 3f), new Vector3(0.28f, 0.3f, 0.28f), default, false);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                roller.localPosition = new Vector3(-1.2f, 0, Mathf.PingPong(t * 0.9f, 12f) - 6f);
                for (int i = 0; i < rakers.Count; i++) rakers[i].localPosition = new Vector3(0.25f, 0.9f, 0.5f + Mathf.Sin(t * 1.8f + i) * 0.25f);
            };
            v.look = tr.position + Vector3.up * 1.2f; v.view = 14f; v.camDir = -along;
        }

        // ------------------------------------------------------------ elections

        void Posters()
        {
            var v = PlaceRetry("F10 election posters going up", 4, 10, () => (ElectionSeason && Day) || TestAll, 4f, 60f, 4f, 4f, 2f); if (v == null) return;
            Paved(v, 4f); FaceFront(v); var tr = v.go.transform;
            // a long wall papered with two parties' posters in their colours, some torn and pasted over; a man on a ladder
            // with the paste bucket and brush putting up another, passers-by stopping to read; a loudspeaker van from the
            // age of engines
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.6f, 1.6f), new Vector3(8f, 3.2f, 0.3f));
            Color pa = Banner[tribe.id % Banner.Length] * 1.1f, pb = Banner[(tribe.id + 2) % Banner.Length] * 1.1f;
            var rr = new System.Random(tribe.id * 7 + 26);
            for (int p = 0; p < 14; p++)
            {
                bool first = p % 2 == 0; float x = -3.5f + (p % 7) * 1.1f, y = 1.1f + (p / 7) * 1.1f;
                P(tr, PrimitiveType.Cube, Paint(first ? pa : pb, 0.3f), new Vector3(x, y, 1.44f), new Vector3(0.8f, 1f, 0.01f), new Vector3(0, 0, (float)(rr.NextDouble() - 0.5) * 6f), false);
                P(tr, PrimitiveType.Cube, Paint(new Color(1.1f, 1.08f, 1f), 0.3f), new Vector3(x, y + 0.2f, 1.43f), new Vector3(0.45f, 0.45f, 0.01f), default, false);      // the candidate's face, pale
                P(tr, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.1f), 0.3f), new Vector3(x, y - 0.32f, 1.43f), new Vector3(0.6f, 0.12f, 0.01f), default, false);      // the slogan
                if (rr.NextDouble() < 0.3) P(tr, PrimitiveType.Cube, Whitewash, new Vector3(x + 0.2f, y - 0.25f, 1.425f), new Vector3(0.35f, 0.4f, 0.01f), new Vector3(0, 0, 25f), false);      // torn
            }
            for (int k = 0; k < 2; k++) P(tr, PrimitiveType.Cube, Wood, new Vector3(2.4f + k * 0.5f, 1.4f, 0.9f), new Vector3(0.06f, 2.8f, 0.06f), new Vector3(-12f, 0, 0), false);
            var paster = Person(tr, "Idle_Loop", new Vector3(2.65f, 1.2f, 0.55f), 0f);
            Transform brush = null;
            if (paster != null) { var bg = new GameObject("Brush").transform; bg.SetParent(paster.transform, false); bg.localPosition = new Vector3(0.3f, 1.6f, 0.35f); P(bg, PrimitiveType.Cylinder, Wood, Vector3.zero, new Vector3(0.03f, 0.35f, 0.03f), default, false); P(bg, PrimitiveType.Cube, Straw, new Vector3(0, 0.38f, 0), new Vector3(0.25f, 0.08f, 0.06f), default, false); brush = bg; }
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.6f, 0.6f, 0.62f)), new Vector3(3.3f, 0.2f, 0.6f), new Vector3(0.35f, 0.2f, 0.35f));      // paste bucket
            for (int r = 0; r < 3; r++) Person(tr, r == 1 ? "Idle_Talking_Loop" : "Idle_FoldArms_Loop", new Vector3(-2f + r * 1.1f, 0.05f, -0.2f - (r % 2) * 0.4f), 0f);
            if (era >= 6)
            {
                var van = new GameObject("Van").transform; van.SetParent(tr, false); van.localPosition = new Vector3(-2f, 0.05f, -4f); van.localRotation = Quaternion.Euler(0, 90f, 0);
                P(van, PrimitiveType.Cube, Paint(pa, 0.6f), new Vector3(0, 1.2f, 0), new Vector3(2f, 2f, 4.6f));
                P(van, PrimitiveType.Cylinder, Metal(new Color(0.8f, 0.8f, 0.82f)), new Vector3(0, 2.6f, 1f), new Vector3(0.5f, 0.4f, 0.5f), new Vector3(-70f, 0, 0), false);      // the loudspeaker horn
            }
            float t = 0f; v.tick = dt => { t += dt; if (brush != null) brush.localPosition = new Vector3(0.3f + Mathf.Sin(t * 2.2f) * 0.25f, 1.6f + Mathf.Sin(t * 1.1f) * 0.15f, 0.35f); };
            v.look = L(v, new Vector3(0, 1.4f, 0.8f)); v.view = 11f;
        }

        void Rally()
        {
            var v = PlaceRetry("F11 the rally under the balcony", 5, 10, () => (ElectionSeason && (Dusk || (H > 18f && H < 22f))) || TestAll, 10f, 120f, 9f, 9f, 2f); if (v == null) return;
            Paved(v, 9f); FaceFront(v); var tr = v.go.transform;
            // a big house front with a balcony hung with the party's colours, the candidate speaking with an arm out, a
            // microphone from the age of engines, floodlights after dark; the square below packed with a crowd waving
            // flags and cheering
            Color pa = Banner[tribe.id % Banner.Length] * 1.1f;
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, 4f, 5f), new Vector3(10f, 8f, 1f));
            P(tr, PrimitiveType.Cube, Stone, new Vector3(0, 3.6f, 4f), new Vector3(4f, 0.25f, 1.6f));      // the balcony
            P(tr, PrimitiveType.Cube, Metal(new Color(0.2f, 0.2f, 0.2f)), new Vector3(0, 4.2f, 3.25f), new Vector3(4f, 0.9f, 0.05f), default, false);
            P(tr, PrimitiveType.Cube, Cloth(pa), new Vector3(0, 3.1f, 3.2f), new Vector3(3.6f, 1f, 0.03f), default, false);      // bunting under it
            for (int w = 0; w < 4; w++) P(tr, PrimitiveType.Cube, GlowMat(new Color(0.9f, 0.75f, 0.5f), 0.6f), new Vector3(-3.6f + w * 2.4f, w == 1 || w == 2 ? 6.4f : 4.6f, 4.48f), new Vector3(1f, 1.5f, 0.02f), default, false);
            var speaker = Person(tr, "Idle_Talking_Loop", new Vector3(0, 3.75f, 3.9f), 180f);
            if (speaker != null) { Dress(speaker, Cloth(new Color(0.12f, 0.12f, 0.15f)), false); speaker.AddComponent<Cheering>().speech = true; Feel(speaker, 0.6f, 0, 0, 0.2f); }
            if (era >= 6) P(tr, PrimitiveType.Cylinder, Metal(new Color(0.2f, 0.2f, 0.2f)), new Vector3(0, 4.6f, 3.4f), new Vector3(0.03f, 0.3f, 0.03f), default, false);
            Person(tr, "Idle_Loop", new Vector3(-1.2f, 3.75f, 4.1f), 180f); Person(tr, "Idle_Loop", new Vector3(1.2f, 3.75f, 4.1f), 180f);
            var rr = new System.Random(tribe.id * 5 + 11);
            for (int c = 0; c < 26; c++)
            {
                float x = -5f + (c % 9) * 1.25f + (float)(rr.NextDouble() - 0.5) * 0.5f, z = 1.5f - (c / 9) * 1.3f + (float)(rr.NextDouble() - 0.5) * 0.4f;
                var p = Person(tr, "Idle_Loop", new Vector3(x, 0.05f, z), 0f + (float)(rr.NextDouble() - 0.5) * 30f, c % 7 == 3);
                if (p == null) continue;
                var ch = p.AddComponent<Cheering>(); ch.seed = c * 13;
                if (c % 4 == 0) { var fl = new GameObject("Flag").transform; fl.SetParent(p.transform, false); fl.localPosition = new Vector3(0.3f, 1.2f, 0.2f); P(fl, PrimitiveType.Cylinder, Wood, new Vector3(0, 0.5f, 0), new Vector3(0.02f, 0.5f, 0.02f), default, false); P(fl, PrimitiveType.Cube, Cloth(pa), new Vector3(0.22f, 0.85f, 0), new Vector3(0.45f, 0.3f, 0.01f), default, false); }
            }
            if (era >= 6) foreach (float x in new[] { -6f, 6f }) { P(tr, PrimitiveType.Cylinder, Metal(new Color(0.3f, 0.3f, 0.3f)), new Vector3(x, 2.5f, 2f), new Vector3(0.1f, 2.5f, 0.1f)); P(tr, PrimitiveType.Sphere, GlowMat(new Color(1f, 0.95f, 0.85f), 2f), new Vector3(x, 5.1f, 2f), new Vector3(0.5f, 0.35f, 0.5f), default, false); }
            v.look = L(v, new Vector3(0, 2.2f, 1.5f)); v.view = 16f;
        }

        void VoteQueue()
        {
            var v = PlaceRetry("F12 the queue to vote at the school", 5, 10, () => (VotingDay && H > 7f && H < 19f) || TestAll, 6f, 90f, 7f, 7f, 2f); if (v == null) return;
            Paved(v, 7f); FaceFront(v); var tr = v.go.transform;
            // the schoolroom cut open as the polling station: a flag at the door, the officials at their table with the
            // register, the booth with its curtain, the wooden ballot box; a queue out of the door, a grandmother on her
            // grandson's arm
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.05f, 2f), new Vector3(7f, 0.1f, 5f));
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.7f, 4.4f), new Vector3(7f, 3.4f, 0.2f));
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(-3.5f, 1.7f, 2f), new Vector3(0.2f, 3.4f, 5f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.15f, 0.25f, 0.18f), 0.4f), new Vector3(0, 2f, 4.28f), new Vector3(3f, 1.2f, 0.04f), default, false);      // the blackboard
            P(tr, PrimitiveType.Cube, Wood, new Vector3(-1f, 0.75f, 2.6f), new Vector3(2.4f, 0.08f, 0.8f));
            foreach (float x in new[] { -2.1f, 0.1f }) P(tr, PrimitiveType.Cube, Wood, new Vector3(x, 0.37f, 2.6f), new Vector3(0.07f, 0.74f, 0.7f), default, false);
            P(tr, PrimitiveType.Cube, Paint(new Color(1.1f, 1.08f, 1f), 0.3f), new Vector3(-1.3f, 0.8f, 2.6f), new Vector3(0.6f, 0.02f, 0.4f), default, false);      // the register
            for (int o = 0; o < 2; o++) Person(tr, "Sitting_Talking_Loop", new Vector3(-1.8f + o * 1.1f, 0.1f, 3.3f), 180f);
            P(tr, PrimitiveType.Cube, Wood, new Vector3(0.9f, 0.55f, 2.3f), new Vector3(0.6f, 0.5f, 0.5f));      // the ballot box
            P(tr, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.1f), 0.3f), new Vector3(0.9f, 0.81f, 2.3f), new Vector3(0.3f, 0.02f, 0.04f), default, false);
            // the booth: three sides and a curtain
            var booth = Cloth(new Color(0.5f, 0.55f, 0.65f));
            P(tr, PrimitiveType.Cube, booth, new Vector3(2.6f, 1.1f, 3.6f), new Vector3(1.2f, 2.2f, 0.05f)); P(tr, PrimitiveType.Cube, booth, new Vector3(2f, 1.1f, 3f), new Vector3(0.05f, 2.2f, 1.2f)); P(tr, PrimitiveType.Cube, booth, new Vector3(3.2f, 1.1f, 3f), new Vector3(0.05f, 2.2f, 1.2f));
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.6f, 0.15f, 0.15f)), new Vector3(2.6f, 1.2f, 2.42f), new Vector3(1.2f, 2f, 0.03f), default, false);
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-3.3f, 2.5f, 0f), new Vector3(0.04f, 1f, 0.04f), new Vector3(0, 0, -30f), false);
            P(tr, PrimitiveType.Cube, Cloth(Banner[1]), new Vector3(-2.7f, 3.15f, 0f), new Vector3(0.9f, 0.55f, 0.02f), new Vector3(0, 0, -30f), false);      // the flag at the door
            var voter = Person(tr, "Walk_Loop", new Vector3(0.9f, 0.1f, 1.7f), 0f);
            for (int q = 0; q < 7; q++) Person(tr, q % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(0.2f - q * 0.15f, 0.05f, 0.9f - q * 0.75f), 0f, q == 5);
            float t = 0f; v.tick = dt => { t += dt; if (voter != null) { float u = Mathf.Repeat(t / 9f, 1f); voter.transform.localPosition = new Vector3(Mathf.Lerp(0.9f, 2.6f, Mathf.Clamp01(u * 2f)), 0.1f, Mathf.Lerp(1.7f, 2f, Mathf.Clamp01(u * 2f))); voter.transform.localRotation = Quaternion.Euler(0, 80f, 0); } };
            v.look = L(v, new Vector3(0, 1.2f, 1.6f)); v.view = 11f;
        }

        void TheCount()
        {
            var v = PlaceRetry("F13 the count by lamplight", 5, 10, () => (VotingDay && D >= 300 && (H > 19f || H < 2f)) || TestAll, 6f, 90f, 7f, 7f, 2f); if (v == null) return;
            Paved(v, 7f); FaceFront(v); var tr = v.go.transform;
            // the count: the box emptied on a long table under hanging lamps, officials calling each paper, a tally board
            // chalked in two columns; outside the winners' people cheering with flags, the losers' people glum, arms folded
            Color pa = Banner[tribe.id % Banner.Length] * 1.1f, pb = Banner[(tribe.id + 2) % Banner.Length] * 1.1f;
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.05f, 2.5f), new Vector3(7f, 0.1f, 4f));
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.7f, 4.4f), new Vector3(7f, 3.4f, 0.2f));
            P(tr, PrimitiveType.Cube, Wood, new Vector3(0, 0.75f, 2.8f), new Vector3(4f, 0.08f, 0.9f));
            foreach (float x in new[] { -1.9f, 1.9f }) P(tr, PrimitiveType.Cube, Wood, new Vector3(x, 0.37f, 2.8f), new Vector3(0.07f, 0.74f, 0.8f), default, false);
            var paper = Paint(new Color(1.1f, 1.08f, 1f), 0.3f);
            for (int p = 0; p < 24; p++) P(tr, PrimitiveType.Cube, paper, new Vector3(-1.6f + (p % 8) * 0.4f, 0.8f + (p / 8) * 0.01f, 2.5f + (p % 3) * 0.2f), new Vector3(0.2f, 0.005f, 0.12f), new Vector3(0, p * 37f, 0), false);
            for (int o = 0; o < 3; o++) Person(tr, o == 1 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", new Vector3(-1.2f + o * 1.2f, 0.1f, 3.5f), 180f);
            P(tr, PrimitiveType.Cube, Paint(new Color(0.15f, 0.25f, 0.18f), 0.4f), new Vector3(0, 2.1f, 4.28f), new Vector3(3f, 1.4f, 0.04f), default, false);      // the tally board
            var chalk = Paint(new Color(1.1f, 1.1f, 1.05f), 0.3f);
            for (int m = 0; m < 14; m++) P(tr, PrimitiveType.Cube, chalk, new Vector3(-1.2f + (m % 7) * 0.12f, 1.7f + (m / 7) * 0.35f, 4.25f), new Vector3(0.02f, 0.25f, 0.01f), default, false);
            for (int m = 0; m < 9; m++) P(tr, PrimitiveType.Cube, chalk, new Vector3(0.4f + (m % 7) * 0.12f, 1.7f + (m / 7) * 0.35f, 4.25f), new Vector3(0.02f, 0.25f, 0.01f), default, false);
            for (int l = 0; l < 3; l++) P(tr, PrimitiveType.Sphere, GlowMat(new Color(1f, 0.82f, 0.5f), 1.8f), new Vector3(-1.5f + l * 1.5f, 2.8f, 2.8f), new Vector3(0.25f, 0.25f, 0.25f), default, false);
            // outside: the two sides
            for (int c = 0; c < 8; c++)
            {
                var p = Person(tr, "Idle_Loop", new Vector3(-3.2f + (c % 4) * 0.8f, 0.05f, 0.2f - (c / 4) * 0.8f), 20f, c == 6);
                if (p == null) continue; p.AddComponent<Cheering>().seed = c * 7; Feel(p, 1f, 0, 0, 0);
                if (c % 3 == 0) { var fl = new GameObject("Flag").transform; fl.SetParent(p.transform, false); fl.localPosition = new Vector3(0.3f, 1.2f, 0.2f); P(fl, PrimitiveType.Cylinder, Wood, new Vector3(0, 0.5f, 0), new Vector3(0.02f, 0.5f, 0.02f), default, false); P(fl, PrimitiveType.Cube, Cloth(pa), new Vector3(0.22f, 0.85f, 0), new Vector3(0.45f, 0.3f, 0.01f), default, false); }
            }
            for (int c = 0; c < 5; c++)
            {
                var p = Person(tr, c % 2 == 0 ? "Idle_FoldArms_Loop" : "Idle_Loop", new Vector3(1.4f + (c % 3) * 0.8f, 0.05f, 0f - (c / 3) * 0.9f), -30f);
                if (p == null) continue; Feel(p, 0, 0.6f, 0, 0.5f);
                if (c == 1) P(p.transform, PrimitiveType.Cube, Cloth(pb), new Vector3(0, 1.35f, 0.15f), new Vector3(0.5f, 0.12f, 0.02f), default, false);      // a rosette of the losing side
            }
            v.look = L(v, new Vector3(0, 1.3f, 1.4f)); v.view = 11f;
        }
    }

    /// <summary>Round twenty-six: both arms up and pumping (a crowd cheering), or one arm out and sweeping (a speech).</summary>
    public class Cheering : MonoBehaviour
    {
        public int seed; public bool speech;
        Transform upL, upR, lowL, lowR; bool found;
        static Transform Find(Transform t, string n) { if (t.name == n) return t; for (int i = 0; i < t.childCount; i++) { var r = Find(t.GetChild(i), n); if (r != null) return r; } return null; }
        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null) return;
            if ((cam.transform.position - transform.position).sqrMagnitude > 60f * 60f) return;
            if (!found) { found = true; upL = Find(transform, "upperarm_l"); upR = Find(transform, "upperarm_r"); lowL = Find(transform, "lowerarm_l"); lowR = Find(transform, "lowerarm_r"); }
            float t = Time.unscaledTime + (seed & 255) * 0.21f;
            var fwd = transform.forward; var right = transform.right;
            if (speech)
            {
                float on = 0.6f + 0.4f * Mathf.Sin(t * 0.8f);
                if (upR != null) upR.rotation = Quaternion.AngleAxis(-70f * on, right) * Quaternion.AngleAxis(25f * Mathf.Sin(t * 0.6f), Vector3.up) * upR.rotation;
                if (lowR != null) lowR.rotation = Quaternion.AngleAxis(-15f * on, right) * lowR.rotation;
                return;
            }
            // bursts of cheering: arms go up over the head and pump
            float burst = Mathf.Clamp01(Mathf.Sin(t * 0.35f) * 2f + 0.4f);
            float pump = 0.75f + 0.25f * Mathf.Sin(t * 5f);
            if (upL != null) upL.rotation = Quaternion.AngleAxis(-150f * burst * pump, fwd) * upL.rotation;
            if (upR != null) upR.rotation = Quaternion.AngleAxis(150f * burst * pump, fwd) * upR.rotation;
            if (lowL != null) lowL.rotation = Quaternion.AngleAxis(-25f * burst, fwd) * lowL.rotation;
            if (lowR != null) lowR.rotation = Quaternion.AngleAxis(25f * burst, fwd) * lowR.rotation;
        }
    }
}
