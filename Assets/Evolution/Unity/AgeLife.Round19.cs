using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round nineteen in the towns: the lives of its people in the streets (the wedding party on the church steps,
    /// the wedding car with tin cans, a new baby brought home, the funeral going by); market day, the traders of another
    /// town at the trade fair, the livestock auction, the stock exchange floor; the school day (children walking to
    /// school, the yard at break, the classroom by age, sports day).</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round19Builders()
        {
            yield return WeddingSteps; yield return WeddingCar; yield return NewBabyHome; yield return FuneralGoingBy;
            yield return MarketDay; yield return FairTraders; yield return LivestockAuction; yield return StockExchange;
            yield return WalkToSchool; yield return SchoolYard; yield return Classroom; yield return SportsDay;
        }

        static readonly Color Black = new Color(0.07f, 0.07f, 0.08f);

        /// <summary>Dresses a person in a long skirt or a coat of one colour (a bride's white, mourners' black).</summary>
        static void Dress(GameObject p, Material m, bool skirt)
        {
            if (p == null) return;
            if (skirt) P(p.transform, PrimitiveType.Cylinder, m, new Vector3(0, 0.5f, 0), new Vector3(0.62f, 0.5f, 0.62f), default, false);
            P(p.transform, PrimitiveType.Cylinder, m, new Vector3(0, 1.15f, 0), new Vector3(0.44f, 0.3f, 0.36f), default, false);
        }

        // ------------------------------------------------------------ the lives of the town

        void WeddingSteps()
        {
            var v = PlaceGood("M1 the wedding party on the church steps", 4, 10, () => (sim.InWedding(tribe) || Wd == 5 && H > 12f && H < 15f && Dry) || Simulation.TestShow19 || TestAll, 8f, 80f, 9f, 9f); if (v == null) return;
            Paved(v, 9f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, 4f, 3.4f), new Vector3(9f, 8f, 1f));      // the church front
            P(tr, PrimitiveType.Cube, Wood, new Vector3(0, 1.6f, 2.88f), new Vector3(1.8f, 3.2f, 0.06f), default, false);      // its door
            P(tr, PrimitiveType.Cylinder, PaleStone, new Vector3(0, 3.2f, 2.9f), new Vector3(1.8f, 0.03f, 1.8f), new Vector3(90f, 0, 0), false);      // the arch over it
            for (int s = 0; s < 3; s++) P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, 0.12f + s * 0.24f, 2.4f - s * 0.5f - 0.5f + 1f), new Vector3(7f - s * 0.8f, 0.24f, 0.5f), default, false);      // steps
            var white = Cloth(new Color(1.1f, 1.1f, 1.08f));
            var bride = Person(tr, "Idle_Talking_Loop", new Vector3(-0.4f, 0.72f, 2.2f), 180f); Dress(bride, white, true);
            if (bride != null) P(bride.transform, PrimitiveType.Sphere, Cloth(Banner[2 % Banner.Length]), new Vector3(0.15f, 1.05f, 0.28f), Vector3.one * 0.18f, default, false);      // the bouquet
            var groom = Person(tr, "Idle_Loop", new Vector3(0.4f, 0.72f, 2.2f), 180f); Dress(groom, Paint(Black, 0.5f), false);
            // rice thrown, and the guests either side
            var rice = new List<Transform>();
            for (int r = 0; r < 30; r++) rice.Add(P(tr, PrimitiveType.Cube, white, new Vector3((r % 6 - 2.5f) * 0.35f, 2.5f, 1.2f + (r / 6) * 0.25f), Vector3.one * 0.05f, default, false).transform);
            for (int i = 0; i < 14; i++)
            {
                bool left = i % 2 == 0; float row = i / 2;
                var g = Person(tr, i % 4 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3((left ? -1 : 1) * (1.6f + (row % 2) * 0.7f), 0, 1.2f - row * 0.6f), left ? 110f : 250f, i % 7 == 3);
                if (g != null && i % 3 == 0) P(g.transform, PrimitiveType.Cylinder, Cloth(Banner[i % Banner.Length]), new Vector3(0, 1.82f, 0), new Vector3(0.36f, 0.03f, 0.36f), default, false);      // hats
            }
            if (era >= 5) { P(tr, PrimitiveType.Cube, Paint(Black, 0.6f), new Vector3(0, 1.4f, -3.2f), new Vector3(0.4f, 0.3f, 0.35f)); for (int l = 0; l < 3; l++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(Mathf.Cos(l * 2.1f) * 0.3f, 0.65f, -3.2f + Mathf.Sin(l * 2.1f) * 0.3f), new Vector3(0.03f, 0.65f, 0.03f), default, false); Person(tr, "Idle_Loop", new Vector3(0, 0, -3.8f), 0f); }      // the photographer and his tripod
            float t = 0f;
            v.tick = dt => { t += dt; for (int r = 0; r < rice.Count; r++) { float y = 3f - Mathf.Repeat(t * 1.2f + r * 0.29f, 2.4f); var q = rice[r]; q.localPosition = new Vector3(q.localPosition.x, 0.72f + y, q.localPosition.z); } };
            v.look = L(v, new Vector3(0, 1.6f, 1.6f)); v.view = 10f;
        }

        void WeddingCar()
        {
            var v = V("M2 the wedding car with tin cans", 6, 10, () => (sim.InWedding(tribe) || Wd == 5 && H > 15f && H < 17f) || Simulation.TestShow19 || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(167); ClearPath(path);
            var car = new GameObject("Wedding car"); car.transform.SetParent(v.go.transform, false); var ct = car.transform;
            var body = Paint(era >= 8 ? new Color(1.05f, 1.05f, 1.05f) : new Color(0.08f, 0.08f, 0.1f), 0.9f);
            P(ct, PrimitiveType.Cube, body, new Vector3(0, 0.75f, 0), new Vector3(1.8f, 0.7f, 4.4f));
            P(ct, PrimitiveType.Cube, body, new Vector3(0, 1.35f, -0.3f), new Vector3(1.6f, 0.55f, 2f));
            P(ct, PrimitiveType.Cube, Paint(new Color(0.3f, 0.4f, 0.5f), 0.95f), new Vector3(0, 1.38f, -0.3f), new Vector3(1.62f, 0.4f, 1.8f), default, false);      // windows
            for (int w = 0; w < 4; w++) P(ct, PrimitiveType.Cylinder, Paint(Black, 0.2f), new Vector3(w % 2 == 0 ? -0.9f : 0.9f, 0.35f, w < 2 ? -1.4f : 1.4f), new Vector3(0.65f, 0.1f, 0.65f), new Vector3(0, 0, 90f), false);
            var ribbon = Cloth(new Color(1.1f, 1.1f, 1.08f));
            P(ct, PrimitiveType.Cube, ribbon, new Vector3(-0.35f, 1.12f, 1.4f), new Vector3(0.08f, 0.02f, 1.6f), default, false); P(ct, PrimitiveType.Cube, ribbon, new Vector3(0.35f, 1.12f, 1.4f), new Vector3(0.08f, 0.02f, 1.6f), default, false);      // ribbons on the bonnet
            P(ct, PrimitiveType.Cube, ribbon, new Vector3(0, 1.0f, -2.22f), new Vector3(1.1f, 0.3f, 0.02f), default, false);      // the "just married" board
            var cans = new List<Transform>();
            for (int c = 0; c < 5; c++)
            {
                P(ct, PrimitiveType.Cylinder, Metal(new Color(0.6f, 0.6f, 0.62f)), new Vector3(-0.6f + c * 0.3f, 0.5f, -2.25f - 0.6f), new Vector3(0.01f, 0.3f, 0.01f), new Vector3(90f, 0, 0), false);      // the strings
                cans.Add(P(ct, PrimitiveType.Cylinder, Metal(new Color(0.85f, 0.85f, 0.88f)), new Vector3(-0.6f + c * 0.3f, 0.1f, -3.3f - (c % 2) * 0.4f), new Vector3(0.12f, 0.09f, 0.12f), new Vector3(90f, 0, 0), false).transform);
            }
            Person(ct, "Sitting_Idle_Loop", new Vector3(-0.4f, 0.55f, 0.6f), 0f);      // the driver
            var b = Person(ct, "Sitting_Idle_Loop", new Vector3(-0.4f, 0.55f, -0.8f), 0f); Dress(b, ribbon, false);
            Person(ct, "Sitting_Idle_Loop", new Vector3(0.4f, 0.55f, -0.8f), 0f);
            Walk(car, path, 3.5f, Lane, 0.4f);
            for (int i = 0; i < 8; i++) Person(v.go.transform, i % 2 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", path[Mathf.Min(path.Count - 1, 2 + i)] - v.go.transform.position + new Vector3(Lane + 3f, 0, 0), 270f, i == 5);
            float t = 0f;
            v.tick = dt => { t += dt; for (int c = 0; c < cans.Count; c++) cans[c].localPosition = new Vector3(cans[c].localPosition.x, 0.1f + Mathf.Abs(Mathf.Sin(t * 11f + c * 1.7f)) * 0.12f, cans[c].localPosition.z); };
            LookAtWalker(v, car, 1.4f); v.view = 16f;
        }

        void NewBabyHome()
        {
            var v = PlaceGood("M3 a new baby brought home", 4, 10, () => sim.NewBaby(tribe) || TestAll, 4f, 50f, 6f, 6f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, era <= 5 ? Brick : Whitewash, new Vector3(0, 2.5f, 2.6f), new Vector3(6f, 5f, 0.4f));      // the house front
            P(tr, PrimitiveType.Cube, Paint(Banner[(tribe.id + 1) % Banner.Length], 0.6f), new Vector3(0, 1.1f, 2.38f), new Vector3(1f, 2.2f, 0.06f), default, false);      // the door
            bool boy = (tribe.babyName ?? "a").Length % 2 == 0;
            var bow = Cloth(boy ? new Color(0.45f, 0.65f, 1.05f) : new Color(1.05f, 0.6f, 0.75f));
            P(tr, PrimitiveType.Cube, bow, new Vector3(0, 2.0f, 2.32f), new Vector3(0.5f, 0.35f, 0.04f), default, false);      // a ribbon on the door
            for (int b = 0; b < 3; b++) P(tr, PrimitiveType.Sphere, bow, new Vector3(-0.9f + b * 0.15f, 2.3f + b * 0.2f, 2.3f), Vector3.one * 0.3f, default, false);      // balloons
            // the pram
            var pram = new GameObject("Pram").transform; pram.SetParent(tr, false); pram.localPosition = new Vector3(0.3f, 0, 0.2f);
            P(pram, PrimitiveType.Cube, Paint(era <= 5 ? new Color(0.15f, 0.15f, 0.2f) : bow.color, 0.7f), new Vector3(0, 0.75f, 0), new Vector3(0.55f, 0.35f, 0.9f));
            P(pram, PrimitiveType.Sphere, Paint(era <= 5 ? new Color(0.15f, 0.15f, 0.2f) : bow.color, 0.7f), new Vector3(0, 0.95f, -0.3f), new Vector3(0.55f, 0.45f, 0.45f));      // the hood
            P(pram, PrimitiveType.Sphere, Cloth(new Color(1.05f, 1.05f, 1.02f)), new Vector3(0, 0.95f, 0.1f), new Vector3(0.35f, 0.15f, 0.5f), default, false);      // the blanket
            for (int w = 0; w < 4; w++) P(pram, PrimitiveType.Cylinder, Paint(Black, 0.3f), new Vector3(w % 2 == 0 ? -0.3f : 0.3f, 0.2f, w < 2 ? -0.3f : 0.3f), new Vector3(0.4f, 0.02f, 0.4f), new Vector3(0, 0, 90f), false);
            Person(tr, "Push_Loop", new Vector3(0.3f, 0, -0.75f), 0f);      // the mother pushing it
            Person(tr, "Idle_Talking_Loop", new Vector3(1.2f, 0, -0.5f), -20f);      // the father
            for (int i = 0; i < 6; i++) Person(tr, i % 2 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-2.2f + (i % 3) * 0.6f, 0, 0.6f - (i / 3) * 1.3f), 70f + i * 10f, i == 4);      // neighbours come to look
            v.look = L(v, new Vector3(0, 1f, 0.3f)); v.view = 8f;
        }

        void FuneralGoingBy()
        {
            var v = V("M4 the funeral going by", 4, 10, () => sim.Funeral(tribe) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(168); ClearPath(path);
            var hearse = new GameObject("Hearse"); hearse.transform.SetParent(v.go.transform, false); var ht = hearse.transform;
            var black = Paint(Black, 0.8f);
            if (era <= 5)
            {
                P(ht, PrimitiveType.Cube, black, new Vector3(0, 1.4f, 0), new Vector3(1.4f, 1.4f, 2.8f));      // the carriage with glass sides
                P(ht, PrimitiveType.Cube, Paint(new Color(0.25f, 0.28f, 0.3f), 0.98f), new Vector3(0, 1.45f, 0), new Vector3(1.42f, 1f, 2.4f), default, false);
                for (int w = 0; w < 4; w++) P(ht, PrimitiveType.Cylinder, black, new Vector3(w % 2 == 0 ? -0.75f : 0.75f, 0.5f, w < 2 ? -1f : 1f), new Vector3(1f, 0.04f, 1f), new Vector3(0, 0, 90f), false);
                for (int h = 0; h < 2; h++) Horse(ht, new Vector3(h == 0 ? -0.4f : 0.4f, 0, 2.8f), 0f, 400 + h, "Walk");
                for (int p = 0; p < 4; p++) P(ht, PrimitiveType.Sphere, Cloth(Black), new Vector3(p % 2 == 0 ? -0.6f : 0.6f, 2.3f, p < 2 ? -1.2f : 1.2f), new Vector3(0.2f, 0.4f, 0.2f), default, false);      // black plumes
            }
            else
            {
                P(ht, PrimitiveType.Cube, black, new Vector3(0, 0.8f, 0), new Vector3(1.9f, 0.9f, 5.4f));
                P(ht, PrimitiveType.Cube, Paint(new Color(0.25f, 0.28f, 0.3f), 0.98f), new Vector3(0, 1.5f, -0.6f), new Vector3(1.7f, 0.7f, 3.4f));
                for (int w = 0; w < 4; w++) P(ht, PrimitiveType.Cylinder, black, new Vector3(w % 2 == 0 ? -0.95f : 0.95f, 0.38f, w < 2 ? -1.8f : 1.8f), new Vector3(0.7f, 0.1f, 0.7f), new Vector3(0, 0, 90f), false);
            }
            P(ht, PrimitiveType.Cube, Wood, new Vector3(0, 1.2f, -0.2f), new Vector3(0.6f, 0.4f, 2f), default, false);      // the coffin
            for (int f = 0; f < 3; f++) P(ht, PrimitiveType.Sphere, Cloth(f == 1 ? new Color(1.05f, 1.05f, 1f) : new Color(0.9f, 0.2f, 0.25f)), new Vector3(-0.15f + f * 0.15f, 1.45f, -0.2f + f * 0.4f), Vector3.one * 0.2f, default, false);      // flowers on it
            Walk(hearse, path, 0.8f, Lane, 0.2f);
            var priest = Walker(v, "Walk_Formal_Loop", path, 0.8f, 0.212f); Dress(priest, Cloth(Black), true);
            for (int i = 0; i < 12; i++) { var m = Walker(v, "Walk_Formal_Loop", path, 0.8f, 0.192f - (i / 3) * 0.004f, i == 7); Dress(m, Cloth(Black), i % 2 == 0); }      // mourners in black, slowly
            for (int i = 0; i < 6; i++) Person(v.go.transform, "Idle_Loop", path[Mathf.Min(path.Count - 1, path.Count / 5 + i)] - v.go.transform.position + new Vector3(Lane + 3f, 0, 0), 270f);      // people stopping on the pavement, hats off
            LookAtWalker(v, hearse, 1.6f); v.view = 17f;
        }

        // ------------------------------------------------------------ markets and trade

        void MarketDay()
        {
            var v = PlaceGood("M5 market day in the square", 3, 10, () => sim.MarketDay(tribe) || TestAll, 4f, 50f, 9f, 9f); if (v == null) return;
            Paved(v, 10f); FaceFront(v); var tr = v.go.transform;
            Color[] fruit = { new Color(0.9f, 0.15f, 0.1f), new Color(1f, 0.6f, 0.1f), new Color(0.4f, 0.75f, 0.2f), new Color(0.95f, 0.85f, 0.2f), new Color(0.45f, 0.15f, 0.4f) };
            for (int s = 0; s < 6; s++)
            {
                var c = new Vector3(-6f + (s % 3) * 6f, 0, s < 3 ? 2.5f : -2.5f); float yaw = s < 3 ? 180f : 0f; float side = s < 3 ? 1f : -1f;
                P(tr, PrimitiveType.Cube, Planks, c + new Vector3(0, 0.8f, 0), new Vector3(3f, 0.08f, 1.2f));      // the trestle
                for (int l = 0; l < 4; l++) P(tr, PrimitiveType.Cylinder, Wood, c + new Vector3(l % 2 == 0 ? -1.4f : 1.4f, 1.2f, (l < 2 ? -0.6f : 0.6f) + side * 0.2f), new Vector3(0.06f, 1.2f, 0.06f), default, false);
                var aw = Cloth(Banner[(s + 1) % Banner.Length]);
                P(tr, PrimitiveType.Cube, aw, c + new Vector3(0, 2.45f, side * 0.2f), new Vector3(3.2f, 0.05f, 1.8f), new Vector3(side * 10f, 0, 0));      // the striped awning
                for (int k = 0; k < 4; k++)
                {
                    var crate = c + new Vector3(-1.1f + k * 0.73f, 0.95f, 0);
                    P(tr, PrimitiveType.Cube, Wood, crate, new Vector3(0.6f, 0.2f, 0.8f), default, false);
                    for (int f = 0; f < 4; f++) P(tr, PrimitiveType.Sphere, Paint(fruit[(s + k) % fruit.Length], 0.6f), crate + new Vector3((f % 2 - 0.5f) * 0.25f, 0.14f, (f / 2 - 0.5f) * 0.35f), Vector3.one * 0.18f, default, false);
                }
                Person(tr, s % 2 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", c + new Vector3(0, 0, side * 1.1f), yaw);      // the seller behind it
            }
            for (int i = 0; i < 12; i++)
            {
                var b = Person(tr, i % 3 == 0 ? "Walk_Loop" : i % 3 == 1 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-7f + (i % 6) * 2.6f, 0, (i < 6 ? 0.9f : -0.9f)), i < 6 ? 0f : 180f, i % 5 == 2);
                if (b != null && i % 2 == 0) P(b.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.3f, 0.85f, 0.05f), new Vector3(0.35f, 0.15f, 0.25f), default, false);      // a basket
            }
            v.look = L(v, new Vector3(0, 1f, 0)); v.view = 13f;
        }

        void FairTraders()
        {
            var v = PlaceGood("M6 traders from another town at the fair", 4, 10, () => sim.TradeFair(tribe) || TestAll, 20f, 120f, 12f, 11f, 3f); if (v == null) return;
            Paved(v, 12f); FaceFront(v); var tr = v.go.transform;
            var guestColour = Banner[(tribe.id + 3) % Banner.Length];
            // their wagons (or lorries) drawn up behind, each with a canvas in their own colour
            for (int w = 0; w < 3; w++)
            {
                var c = new Vector3(-6f + w * 6f, 0, 4.5f);
                if (era <= 5)
                {
                    P(tr, PrimitiveType.Cube, Planks, c + new Vector3(0, 0.9f, 0), new Vector3(1.8f, 0.5f, 3.4f));
                    P(tr, PrimitiveType.Cylinder, Cloth(guestColour), c + new Vector3(0, 1.4f, 0), new Vector3(1.9f, 1.6f, 1.6f), new Vector3(90f, 0, 0));      // the canvas hoop
                    for (int k = 0; k < 4; k++) P(tr, PrimitiveType.Cylinder, Wood, c + new Vector3(k % 2 == 0 ? -1f : 1f, 0.55f, k < 2 ? -1.2f : 1.2f), new Vector3(1.1f, 0.05f, 1.1f), new Vector3(0, 0, 90f), false);
                    Horse(tr, c + new Vector3(0, 0, 3.2f), 0f, 420 + w, "Idle");
                }
                else
                {
                    P(tr, PrimitiveType.Cube, Paint(guestColour, 0.6f), c + new Vector3(0, 1.6f, -0.6f), new Vector3(2.3f, 2.4f, 4.4f));      // the box of the lorry
                    P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.86f, 0.88f), 0.6f), c + new Vector3(0, 1.3f, 2.3f), new Vector3(2.2f, 1.8f, 1.5f));
                    for (int k = 0; k < 4; k++) P(tr, PrimitiveType.Cylinder, Paint(Black, 0.2f), c + new Vector3(k % 2 == 0 ? -1.1f : 1.1f, 0.45f, k < 2 ? -2f : 1.8f), new Vector3(0.9f, 0.15f, 0.9f), new Vector3(0, 0, 90f), false);
                }
            }
            // a flag pole with both towns' flags, their stalls in front
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.8f, 0.8f, 0.82f)), new Vector3(0, 3.5f, 1.5f), new Vector3(0.1f, 3.5f, 0.1f), default, false);
            P(tr, PrimitiveType.Cube, Cloth(Banner[tribe.id % Banner.Length]), new Vector3(0.6f, 6.4f, 1.5f), new Vector3(1.1f, 0.7f, 0.02f), default, false);
            P(tr, PrimitiveType.Cube, Cloth(guestColour), new Vector3(0.6f, 5.5f, 1.5f), new Vector3(1.1f, 0.7f, 0.02f), default, false);
            for (int s = 0; s < 4; s++)
            {
                var c = new Vector3(-6.6f + s * 4.4f, 0, 1.2f);
                P(tr, PrimitiveType.Cube, Cloth(new Color(0.95f, 0.92f, 0.85f)), c + new Vector3(0, 0.85f, 0), new Vector3(2.8f, 0.1f, 1f));
                for (int g = 0; g < 5; g++) P(tr, s % 2 == 0 ? PrimitiveType.Cube : PrimitiveType.Cylinder, Paint(Banner[(s + g) % Banner.Length], 0.5f), c + new Vector3(-1.1f + g * 0.55f, 1.05f, 0), new Vector3(0.35f, 0.3f, 0.35f), default, false);      // cloth, pots, tools
                P(tr, PrimitiveType.Cube, Cloth(guestColour), c + new Vector3(0, 2.4f, 0.2f), new Vector3(3f, 0.05f, 1.6f));
                for (int l = 0; l < 2; l++) P(tr, PrimitiveType.Cylinder, Wood, c + new Vector3(l == 0 ? -1.4f : 1.4f, 1.2f, 0.7f), new Vector3(0.06f, 1.2f, 0.06f), default, false);
                Person(tr, "Idle_Talking_Loop", c + new Vector3(0, 0, 0.9f), 180f);
            }
            for (int i = 0; i < 14; i++) Person(tr, i % 3 == 0 ? "Walk_Loop" : "Idle_Loop", new Vector3(-7f + (i % 7) * 2.2f, 0, -0.4f - (i / 7) * 1.3f), (i % 2 == 0 ? 0f : 160f) + i * 7f, i % 6 == 4);
            v.look = L(v, new Vector3(0, 1.6f, 1.5f)); v.view = 16f;
        }

        void LivestockAuction()
        {
            var v = PlaceGood("M7 the livestock auction", 4, 6, () => sim.AuctionDay(tribe) || TestAll, 30f, 160f, 10f, 9f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            // the ring: a rail fence round a sawdust floor
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.75f, 0.62f, 0.42f), 0.1f), new Vector3(0, 0.02f, 0.5f), new Vector3(8f, 0.02f, 8f), default, false);
            for (int k = 0; k < 20; k++) { float a = k * Mathf.PI * 2f / 20f; var q = new Vector3(Mathf.Cos(a) * 4f, 0, 0.5f + Mathf.Sin(a) * 4f); P(tr, PrimitiveType.Cylinder, Wood, q + Vector3.up * 0.6f, new Vector3(0.1f, 0.6f, 0.1f), default, false); P(tr, PrimitiveType.Cube, Wood, q + Vector3.up * 1f, new Vector3(0.08f, 0.08f, 1.3f), new Vector3(0, -a * Mathf.Rad2Deg, 0), false); }
            for (int c = 0; c < 3; c++) Beast(tr, "cow", new Vector3(-1.5f + c * 1.6f, 0, 0.5f + (c % 2) * 1.2f), c * 70f + 20f, 1f, null, c == 1 ? "Walk" : "Idle");
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.5f, 5.3f), new Vector3(1.4f, 1f, 1f));      // the auctioneer's box
            var auc = Person(tr, "Idle_Talking_Loop", new Vector3(0, 1f, 5.3f), 180f);
            if (auc != null) P(auc.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.3f, 1.3f, 0.2f), new Vector3(0.06f, 0.15f, 0.06f), new Vector3(0, 0, 90f), false);      // the gavel
            for (int i = 0; i < 16; i++) { float a = Mathf.PI * (1.15f + (i % 8) * 0.1f); float r = 4.8f + (i / 8) * 1f; var f = Person(tr, i % 4 == 0 ? "Idle_Talking_Loop" : i % 4 == 1 ? "Idle_FoldArms_Loop" : "Idle_Loop", new Vector3(Mathf.Cos(a) * r, 0, 0.5f + Mathf.Sin(a) * r), 90f - a * Mathf.Rad2Deg); if (f != null && i % 2 == 0) P(f.transform, PrimitiveType.Cylinder, Cloth(new Color(0.35f, 0.25f, 0.18f)), new Vector3(0, 1.82f, 0), new Vector3(0.38f, 0.04f, 0.38f), default, false); }      // farmers in caps round the rail
            v.look = L(v, new Vector3(0, 0.9f, 0.5f)); v.view = 13f;
        }

        void StockExchange()
        {
            var v = PlaceGood("M8 the stock exchange floor", 6, 10, () => sim.ExchangeOpen(tribe) || TestAll, 10f, 100f, 11f, 10f, 3f); if (v == null || !Footprint(v, 9f, 7f)) return;
            Paved(v, 11f); FaceFront(v); var tr = v.go.transform;
            // the hall, cut open at the front: columns, the big board of prices
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, 4f, 5f), new Vector3(16f, 8f, 0.5f));
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, PaleStone, new Vector3(s == 0 ? -8f : 8f, 4f, 1f), new Vector3(0.5f, 8f, 8f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.5f, 0.38f, 0.25f), 0.5f), new Vector3(0, 0.02f, 1f), new Vector3(16f, 0.04f, 8f), default, false);
            P(tr, PrimitiveType.Cube, Paint(Black, 0.4f), new Vector3(0, 4.6f, 4.7f), new Vector3(12f, 3f, 0.1f), default, false);      // the board
            var cells = new List<Renderer>();
            for (int r = 0; r < 5; r++) for (int c = 0; c < 8; c++) cells.Add(P(tr, PrimitiveType.Cube, GlowMat(new Color(0.3f, 1f, 0.4f), 2f), new Vector3(-5.2f + c * 1.5f, 3.5f + r * 0.5f, 4.63f), new Vector3(1.1f, 0.3f, 0.02f), default, false).GetComponent<Renderer>());
            var up = GlowMat(new Color(0.3f, 1f, 0.4f), 2f); var down = GlowMat(new Color(1f, 0.25f, 0.2f), 2f);
            for (int p = 0; p < 4; p++) P(tr, PrimitiveType.Cylinder, PaleStone, new Vector3(-6f + p * 4f, 4f, -2.6f), new Vector3(0.7f, 4f, 0.7f));
            // the trading posts and the crowd of dark suits round them, all shouting
            for (int post = 0; post < 2; post++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(post == 0 ? -3f : 3f, 0.6f, 1.2f), new Vector3(2.2f, 0.6f, 2.2f));
            var suit = Paint(new Color(0.12f, 0.13f, 0.18f), 0.4f);
            for (int i = 0; i < 18; i++) { float a = i * 0.7f; var c = new Vector3(i % 2 == 0 ? -3f : 3f, 0, 1.2f); var q = Person(tr, i % 3 == 2 ? "Idle_Loop" : "Idle_Talking_Loop", c + new Vector3(Mathf.Cos(a) * 1.8f, 0, Mathf.Sin(a) * 1.8f), 270f - a * Mathf.Rad2Deg); Dress(q, suit, false); if (q != null && i % 3 == 0) P(q.transform, PrimitiveType.Cube, Cloth(new Color(1.05f, 1.05f, 1f)), new Vector3(0.25f, 1.9f, 0.15f), new Vector3(0.15f, 0.2f, 0.01f), default, false); }      // slips of paper held up
            float t = 0f, next = 0f; var rand = new System.Random(tribe.id);
            v.tick = dt => { t += dt; if (t < next) return; next = t + 0.6f; for (int k = 0; k < 4; k++) cells[rand.Next(cells.Count)].sharedMaterial = rand.Next(2) == 0 ? up : down; };
            v.look = L(v, new Vector3(0, 2.6f, 2f)); v.view = 16f;
        }

        // ------------------------------------------------------------ the school day

        void WalkToSchool()
        {
            var v = V("M9 children walking to school", 4, 10, () => sim.SchoolRun(tribe) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(169); ClearPath(path);
            GameObject first = null;
            for (int i = 0; i < 12; i++)
            {
                var k = Walker(v, i % 5 == 4 ? "Jog_Fwd_Loop" : "Walk_Loop", path, 1.1f, 0.6f - (i / 2) * 0.006f - (i % 2) * 0.002f, i % 6 != 5);
                if (k == null) continue; if (first == null) first = k;
                P(k.transform, PrimitiveType.Cube, Paint(era <= 5 ? new Color(0.4f, 0.25f, 0.15f) : Banner[i % Banner.Length], 0.4f), new Vector3(0, 0.75f, -0.15f), new Vector3(0.3f, 0.35f, 0.14f), default, false);      // satchels on their backs
            }
            if (era >= 6)
            {
                // the lollipop lady at the crossing, sign up
                var lady = Person(v.go.transform, "Idle_Loop", path[Mathf.Min(path.Count - 1, 4)] - v.go.transform.position + new Vector3(Lane + 1.5f, 0, 0), 270f);
                if (lady != null) { P(lady.transform, PrimitiveType.Cylinder, Paint(new Color(1.1f, 1.05f, 0.95f), 0.3f), new Vector3(0, 1.1f, 0), new Vector3(0.5f, 0.45f, 0.4f), default, false); P(lady.transform, PrimitiveType.Cylinder, Paint(new Color(0.95f, 0.95f, 0.95f), 0.4f), new Vector3(0.3f, 1.6f, 0.15f), new Vector3(0.04f, 0.6f, 0.04f), default, false); P(lady.transform, PrimitiveType.Cylinder, Paint(new Color(1.1f, 0.9f, 0.1f), 0.4f), new Vector3(0.3f, 2.3f, 0.15f), new Vector3(0.6f, 0.02f, 0.6f), new Vector3(90f, 0, 0), false); }
                for (int s = 0; s < 6; s++) { var a = path[Mathf.Min(path.Count - 1, 4)] - v.go.transform.position; P(v.go.transform, PrimitiveType.Cube, Paint(new Color(1.1f, 1.1f, 1.1f), 0.3f), a + new Vector3(-Lane - 1f + s * (Lane * 2f + 2f) / 5f, 0.03f, 0), new Vector3(0.5f, 0.02f, 2.5f), default, false); }      // the zebra crossing
            }
            for (int p = 0; p < 3; p++) Walker(v, "Walk_Loop", path, 1.1f, 0.596f - p * 0.012f);      // a parent or two
            if (first != null) LookAtWalker(v, first, 1f); v.view = 13f;
        }

        void SchoolYard()
        {
            var v = PlaceGood("M10 the school yard at break", 4, 10, () => sim.BreakTime(tribe) || TestAll, 8f, 80f, 9f, 9f); if (v == null) return;
            Paved(v, 10f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Paint(new Color(0.42f, 0.42f, 0.44f), 0.2f), new Vector3(0, 0.01f, 0.5f), new Vector3(16f, 0.02f, 11f), default, false);      // the yard
            P(tr, PrimitiveType.Cube, era <= 5 ? Brick : Whitewash, new Vector3(0, 3f, 6.2f), new Vector3(16f, 6f, 0.4f));      // the school behind it
            for (int w = 0; w < 6; w++) P(tr, PrimitiveType.Cube, Paint(new Color(0.3f, 0.4f, 0.5f), 0.95f), new Vector3(-6.2f + w * 2.5f, 3.6f, 5.98f), new Vector3(1.2f, 1.6f, 0.04f), default, false);
            for (int f = 0; f < 16; f++) P(tr, PrimitiveType.Cylinder, Metal(new Color(0.3f, 0.35f, 0.3f)), new Vector3(-8f + f * (16f / 15f), 0.7f, -5f), new Vector3(0.05f, 0.7f, 0.05f), default, false);      // railings at the front
            P(tr, PrimitiveType.Cube, Paint(new Color(1.1f, 1.1f, 1.1f), 0.3f), new Vector3(-4f, 0.03f, 0), new Vector3(0.1f, 0.01f, 3.5f), default, false);      // hopscotch, chalked
            for (int h = 0; h < 6; h++) P(tr, PrimitiveType.Cube, Paint(new Color(1.1f, 1.1f, 1.1f), 0.3f), new Vector3(-4f, 0.03f, -1.6f + h * 0.6f), new Vector3(0.6f, 0.01f, 0.05f), default, false);
            // two girls turning a rope, one skipping in the middle
            Person(tr, "Idle_Loop", new Vector3(1f, 0, 1.5f), 90f, true); Person(tr, "Idle_Loop", new Vector3(4f, 0, 1.5f), 270f, true);
            var jumper = Person(tr, "Idle_Loop", new Vector3(2.5f, 0, 1.5f), 180f, true);
            var rope = new GameObject("Rope").transform; rope.SetParent(tr, false); rope.localPosition = new Vector3(2.5f, 0.85f, 1.5f);
            P(rope, PrimitiveType.Cylinder, Cloth(new Color(0.9f, 0.3f, 0.3f)), new Vector3(0, -0.55f, 0), new Vector3(0.03f, 1.4f, 0.03f), new Vector3(0, 0, 90f), false);
            // a ball game, children chasing round
            var ball = P(tr, PrimitiveType.Sphere, Paint(new Color(1f, 0.2f, 0.15f), 0.6f), new Vector3(-1f, 0.15f, -2f), Vector3.one * 0.22f).transform;
            var runners = new List<GameObject>();
            for (int i = 0; i < 8; i++) runners.Add(Person(tr, "Jog_Fwd_Loop", new Vector3(-1f, 0, -2f), 0f, true));
            for (int i = 0; i < 5; i++) Person(tr, i % 2 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(5.5f + (i % 2) * 0.7f, 0, -2f + i * 0.6f), 240f, true);
            var teacher = Person(tr, "Idle_Loop", new Vector3(-6.5f, 0, 4.5f), 150f);
            if (teacher != null) P(teacher.transform, PrimitiveType.Cylinder, Metal(new Color(1.1f, 0.85f, 0.4f)), new Vector3(0.3f, 1.05f, 0.15f), new Vector3(0.12f, 0.1f, 0.12f), default, false);      // her handbell
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                rope.localRotation = Quaternion.Euler(t * 360f, 0, 0);
                if (jumper != null) jumper.transform.localPosition = new Vector3(2.5f, Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 2f)) * 0.25f, 1.5f);
                for (int i = 0; i < runners.Count; i++)
                {
                    if (runners[i] == null) continue;
                    float a = t * 0.9f + i * 0.785f, r = 2.2f + (i % 3) * 0.5f;
                    var c = new Vector3(-1f, 0, -2f);
                    runners[i].transform.localPosition = c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                    runners[i].transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
                }
                ball.localPosition = new Vector3(-1f + Mathf.Cos(t * 1.3f) * 1.5f, 0.15f + Mathf.Abs(Mathf.Sin(t * 4f)) * 0.6f, -2f + Mathf.Sin(t * 1.7f) * 1.2f);
            };
            v.look = L(v, new Vector3(0, 1f, 0)); v.view = 13f;
        }

        void Classroom()
        {
            var v = PlaceGood("M11 a lesson in the classroom", 4, 10, () => sim.InClass(tribe) || TestAll, 10f, 90f, 7f, 7f); if (v == null || !Footprint(v, 5f, 4.5f)) return;
            Paved(v, 7f); FaceFront(v); var tr = v.go.transform;
            // a room cut open at the front: back wall with the board, side walls, floor
            var wall = era <= 5 ? Paint(new Color(0.75f, 0.7f, 0.58f), 0.2f) : Paint(new Color(0.85f, 0.88f, 0.86f), 0.2f);
            P(tr, PrimitiveType.Cube, wall, new Vector3(0, 1.6f, 3.6f), new Vector3(9f, 3.2f, 0.25f));
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, wall, new Vector3(s == 0 ? -4.5f : 4.5f, 1.6f, 0.6f), new Vector3(0.25f, 3.2f, 6f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.02f, 0.6f), new Vector3(9f, 0.04f, 6f), default, false);
            if (era >= 8) P(tr, PrimitiveType.Cube, GlowMat(new Color(0.55f, 0.75f, 1f), 1.4f), new Vector3(0, 1.8f, 3.45f), new Vector3(3.6f, 1.6f, 0.04f), default, false);      // the screen
            else P(tr, PrimitiveType.Cube, Paint(era <= 5 ? new Color(0.08f, 0.1f, 0.09f) : new Color(0.12f, 0.25f, 0.16f), 0.2f), new Vector3(0, 1.8f, 3.45f), new Vector3(3.6f, 1.4f, 0.04f), default, false);      // the blackboard
            if (era < 8) for (int l = 0; l < 3; l++) P(tr, PrimitiveType.Cube, Paint(new Color(1.05f, 1.05f, 1.05f), 0.2f), new Vector3(-1.2f + l * 0.4f, 2.1f - l * 0.25f, 3.42f), new Vector3(1.2f - l * 0.3f, 0.04f, 0.01f), default, false);      // chalk
            for (int m = 0; m < 2; m++) P(tr, PrimitiveType.Cube, Cloth(Banner[(m + 2) % Banner.Length]), new Vector3(m == 0 ? -3f : 3f, 2.2f, 3.45f), new Vector3(1.2f, 0.9f, 0.02f), default, false);      // a map, a poster
            Person(tr, "Idle_Talking_Loop", new Vector3(1.6f, 0, 2.8f), 200f);      // the teacher
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                {
                    var d = new Vector3(-2.4f + c * 1.6f, 0, 1.6f - r * 1.3f);
                    P(tr, PrimitiveType.Cube, Wood, d + new Vector3(0, 0.62f, 0.3f), new Vector3(1f, 0.05f, 0.5f));
                    for (int l = 0; l < 2; l++) P(tr, PrimitiveType.Cube, Wood, d + new Vector3(l == 0 ? -0.45f : 0.45f, 0.31f, 0.3f), new Vector3(0.05f, 0.62f, 0.45f), default, false);
                    if (era >= 8) P(tr, PrimitiveType.Cube, GlowMat(new Color(0.6f, 0.8f, 1f), 1.2f), d + new Vector3(0, 0.75f, 0.35f), new Vector3(0.4f, 0.25f, 0.02f), new Vector3(-20f, 0, 0), false);      // tablets
                    else P(tr, PrimitiveType.Cube, Paint(era <= 4 ? new Color(0.2f, 0.22f, 0.24f) : new Color(1.05f, 1.05f, 1f), 0.3f), d + new Vector3(0, 0.66f, 0.3f), new Vector3(0.4f, 0.01f, 0.3f), default, false);      // slates, or exercise books
                    Person(tr, (r + c) % 5 == 2 ? "Idle_Talking_Loop" : "Sitting_Idle_Loop", d + new Vector3(0, 0.02f, -0.2f), 0f, true);
                }
            v.look = L(v, new Vector3(0, 1.2f, 1.4f)); v.view = 9f;
        }

        void SportsDay()
        {
            var v = PlaceGood("M12 sports day", 5, 10, () => sim.SportsDay(tribe) || (TestAll && Day), 20f, 140f, 12f, 11f, 2.5f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var chalk = Paint(new Color(1.1f, 1.1f, 1.1f), 0.3f);
            for (int l = 0; l < 6; l++) P(tr, PrimitiveType.Cube, chalk, new Vector3(-3f + l * 1.2f, 0.03f, 0), new Vector3(0.06f, 0.01f, 16f), default, false);      // lanes
            P(tr, PrimitiveType.Cube, chalk, new Vector3(-0f, 0.03f, 8f), new Vector3(6.1f, 0.01f, 0.08f), default, false);
            for (int p = 0; p < 2; p++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(p == 0 ? -3.3f : 3.3f, 0.6f, 6.5f), new Vector3(0.06f, 0.6f, 0.06f), default, false);
            P(tr, PrimitiveType.Cube, Cloth(new Color(1.1f, 1.1f, 1.05f)), new Vector3(0, 1.1f, 6.5f), new Vector3(6.6f, 0.04f, 0.01f), default, false);      // the finishing tape
            // five children in a sack race, hopping down the lanes
            var racers = new List<GameObject>();
            for (int i = 0; i < 5; i++)
            {
                var k = Person(tr, "Idle_Loop", new Vector3(-2.4f + i * 1.2f, 0, -6f), 0f, true);
                if (k != null) P(k.transform, PrimitiveType.Cylinder, Cloth(new Color(0.75f, 0.62f, 0.4f)), new Vector3(0, 0.35f, 0), new Vector3(0.42f, 0.35f, 0.42f), default, false);      // the sack
                racers.Add(k);
            }
            // parents cheering along both sides, a teacher with the whistle at the end
            for (int i = 0; i < 16; i++) { bool left = i % 2 == 0; Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(left ? -4.6f : 4.6f, 0, -6f + (i / 2) * 1.7f), left ? 90f : 270f, i % 4 == 1); }
            Person(tr, "Idle_FoldArms_Loop", new Vector3(3.8f, 0, 7.4f), 220f);
            P(tr, PrimitiveType.Cube, Cloth(Banner[tribe.id % Banner.Length]), new Vector3(0, 2.2f, 8.4f), new Vector3(4f, 0.6f, 0.03f), default, false);      // the banner over the finish
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                for (int i = 0; i < racers.Count; i++)
                {
                    if (racers[i] == null) continue;
                    float speed = 0.9f + ((i * 37) % 5) * 0.08f, z = -6f + Mathf.Repeat(t * speed, 13f);
                    float hop = Mathf.Abs(Mathf.Sin(t * 6f + i)) * 0.3f;
                    racers[i].transform.localPosition = new Vector3(-2.4f + i * 1.2f, hop, z);
                }
            };
            v.look = L(v, new Vector3(0, 0.8f, 0)); v.view = 14f;
        }
    }
}
