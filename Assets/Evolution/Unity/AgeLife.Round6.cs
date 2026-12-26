using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round six in the towns: money changers and banks, scribes teaching, sculptors and painters at work,
    /// the open-air theatre and the library, booksellers and music halls, schoolchildren, rich villas and poor shacks,
    /// a gallery, and the mapmaker drawing what the explorers brought back.</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round6Builders()
        {
            yield return MoneyChanger; yield return ScribeLessons; yield return Sculptor; yield return Theatre; yield return LibraryHall;
            yield return Mapmaker; yield return Painter; yield return Bookseller; yield return MusicHall; yield return BankQueue;
            yield return Villa; yield return Shacks; yield return SchoolLine; yield return Hopscotch; yield return Gallery;
        }

        static Material Gold => StructureVisuals.Mat("rusty_metal_02", 0.5f, new Color(1.25f, 0.95f, 0.4f), 0.75f, "Building", 0.95f);
        static Material Pale => StructureVisuals.Mat("stacked_stone_wall", 1.6f, new Color(1.45f, 1.4f, 1.32f), 0.08f, "Building", 0.9f);
        static Material Parchment => StructureVisuals.Mat("clay_plaster", 1f, new Color(0.95f, 0.88f, 0.7f), 0.05f);

        // ------------------------------------------------------------ bronze and iron

        void MoneyChanger()
        {
            var v = Place("R1 money changer", 2, 4, () => Day && tribe.coins, 6f, 24f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.4f, 0), new Vector3(1.6f, 0.08f, 0.8f));      // the table
            for (int i = 0; i < 4; i++) P(tr, PrimitiveType.Cube, Wood, new Vector3(i % 2 == 0 ? -0.7f : 0.7f, 0.2f, i < 2 ? -0.32f : 0.32f), new Vector3(0.06f, 0.4f, 0.06f));
            // the scales: a post, a beam and two pans
            P(tr, PrimitiveType.Cylinder, Gold, new Vector3(0.35f, 0.62f, 0), new Vector3(0.025f, 0.2f, 0.025f));
            var beam = P(tr, PrimitiveType.Cube, Gold, new Vector3(0.35f, 0.82f, 0), new Vector3(0.5f, 0.015f, 0.015f)).transform;
            var panL = P(tr, PrimitiveType.Cylinder, Gold, new Vector3(0.12f, 0.6f, 0), new Vector3(0.14f, 0.01f, 0.14f)).transform;
            var panR = P(tr, PrimitiveType.Cylinder, Gold, new Vector3(0.58f, 0.6f, 0), new Vector3(0.14f, 0.01f, 0.14f)).transform;
            // little stacks of coins
            for (int s = 0; s < 6; s++) for (int k = 0; k < 3 + s % 3; k++) P(tr, PrimitiveType.Cylinder, Gold, new Vector3(-0.6f + s * 0.11f, 0.45f + k * 0.012f, -0.15f + (s % 2) * 0.2f), new Vector3(0.05f, 0.006f, 0.05f), default, false);
            Person(tr, "Sitting_Talking_Loop", new Vector3(0, 0, -0.7f), 0f);
            Person(tr, "Idle_Talking_Loop", new Vector3(0.2f, 0, 0.85f), 180f);
            Person(tr, "Idle_Loop", new Vector3(-0.6f, 0, 1.5f), 170f);
            float t = 0f;
            v.tick = dt => { t += dt; float a = Mathf.Sin(t * 0.9f) * 0.05f; beam.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg); panL.localPosition = new Vector3(0.12f, 0.6f - a * 0.23f, 0); panR.localPosition = new Vector3(0.58f, 0.6f + a * 0.23f, 0); };
            v.look = v.at + Vector3.up * 0.8f; v.view = 5f;
        }

        void ScribeLessons()
        {
            var v = Place("R2 scribe teaching", 2, 4, () => Has(Idea.Writing) && Wd < 5 && H > 7.5f && H < 11.5f, 6f, 26f); if (v == null) return;
            var tr = v.go.transform;
            // an awning on four posts over the teacher
            for (int i = 0; i < 4; i++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(i % 2 == 0 ? -2f : 2f, 1.1f, i < 2 ? -1.6f : 1.6f), new Vector3(0.08f, 1.1f, 0.08f));
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.82f, 0.74f, 0.58f)), new Vector3(0, 2.25f, 0), new Vector3(4.4f, 0.04f, 3.6f));
            Person(tr, "Sitting_Talking_Loop", new Vector3(0, 0, -1.2f), 0f);
            P(tr, PrimitiveType.Cube, Clay, new Vector3(0.35f, 0.45f, -0.95f), new Vector3(0.3f, 0.03f, 0.22f), new Vector3(-30f, 0, 0));      // the teacher's tablet
            for (int i = 0; i < 6; i++)
            {
                var at = new Vector3(-1.5f + (i % 3) * 1.5f, 0, 0.3f + (i / 3) * 1.1f);
                Person(tr, "Sitting_Idle_Loop", at, 180f, true);
                P(tr, PrimitiveType.Cube, Has(Idea.Paper) ? Parchment : Clay, at + new Vector3(0.05f, 0.32f, -0.35f), new Vector3(0.22f, 0.02f, 0.16f), default, false);
            }
            v.look = v.at + Vector3.up * 0.8f; v.view = 7f;
        }

        void Sculptor()
        {
            var v = Place("R3 sculptor at work", 2, 4, () => Day && Has(Idea.Masonry), 8f, 30f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 0.35f, 0), new Vector3(0.9f, 0.7f, 0.9f));      // the block it stands on
            P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 1.05f, 0), new Vector3(0.62f, 0.7f, 0.5f));      // still rough below
            P(tr, PrimitiveType.Sphere, Pale, new Vector3(0, 1.62f, 0), new Vector3(0.48f, 0.55f, 0.42f));      // the shoulders coming out
            P(tr, PrimitiveType.Sphere, Pale, new Vector3(0, 2.0f, 0.02f), new Vector3(0.24f, 0.3f, 0.26f));      // a head
            for (int i = 0; i < 18; i++) P(tr, PrimitiveType.Cube, Pale, new Vector3(Mathf.Sin(i * 2.3f) * 1.1f, 0.03f, Mathf.Cos(i * 1.7f) * 1.1f), Vector3.one * (0.04f + (i % 4) * 0.025f), new Vector3(i * 31f, i * 47f, 0), false);
            Person(tr, "TreeChopping_Loop", new Vector3(0, 0, -1.0f), 0f);
            Person(tr, "Idle_FoldArms_Loop", new Vector3(1.6f, 0, -0.6f), -60f);
            v.look = v.at + Vector3.up * 1.2f; v.view = 6f;
        }

        void Theatre()
        {
            var v = Place("R4 open-air theatre", 3, 4, () => tribe.plays > 0 && sim.PlayTonight(tribe), 30f, 120f, 9f); if (v == null) return;
            var tr = v.go.transform;
            // the round floor and the seats rising in a half ring behind it
            P(tr, PrimitiveType.Cylinder, Pale, new Vector3(0, 0.05f, 0), new Vector3(6f, 0.05f, 6f));
            P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 1.2f, -4.6f), new Vector3(7f, 2.4f, 0.6f));      // the stage wall
            for (int c = 0; c < 2; c++) P(tr, PrimitiveType.Cylinder, Pale, new Vector3(c == 0 ? -2.4f : 2.4f, 1.6f, -4.1f), new Vector3(0.35f, 1.6f, 0.35f));
            int rows = 6;
            for (int row = 0; row < rows; row++)
            {
                float r = 4.5f + row * 0.9f, y = 0.25f + row * 0.45f;
                for (int k = 0; k <= 12; k++)
                {
                    float a = (k / 12f - 0.5f) * Mathf.PI * 1.15f;
                    P(tr, PrimitiveType.Cube, Pale, new Vector3(Mathf.Sin(a) * r, y * 0.5f, Mathf.Cos(a) * r), new Vector3(1.5f, y, 0.9f), new Vector3(0, a * Mathf.Rad2Deg, 0));
                }
            }
            // the audience on the steps, and three actors in white masks
            for (int i = 0; i < 26; i++)
            {
                int row = i % rows; float a = ((i * 7) % 13 / 12f - 0.5f) * Mathf.PI * 1.1f, r = 4.5f + row * 0.9f;
                var at = new Vector3(Mathf.Sin(a) * r, 0.45f + row * 0.45f - 0.45f, Mathf.Cos(a) * r);
                Person(tr, i % 5 == 0 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", at, a * Mathf.Rad2Deg + 180f);
            }
            var mask = Paint(new Color(0.95f, 0.93f, 0.88f), 0.3f);
            var actors = new List<Transform>();
            for (int i = 0; i < 3; i++)
            {
                var a = Person(tr, i == 1 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-1.5f + i * 1.5f, 0.1f, -1.5f), 0f);
                if (a == null) continue;
                var m = P(a.transform, PrimitiveType.Sphere, mask, new Vector3(0, 1.62f, 0.1f), new Vector3(0.2f, 0.25f, 0.06f), default, false);
                actors.Add(a.transform);
            }
            if (world.IsDark || TestAll) { Fire(tr, new Vector3(-3.5f, 0.1f, -3.2f), 0.7f); Fire(tr, new Vector3(3.5f, 0.1f, -3.2f), 0.7f); }
            float t = 0f;
            v.tick = dt => { t += dt; for (int i = 0; i < actors.Count; i++) if (actors[i] != null) actors[i].localPosition = new Vector3(-1.5f + i * 1.5f + Mathf.Sin(t * 0.4f + i * 2f) * 0.8f, 0.1f, -1.5f + Mathf.Cos(t * 0.3f + i) * 0.5f); };
            v.look = v.at + new Vector3(0, 1.2f, -1.5f); v.view = 13f;
        }

        void LibraryHall()
        {
            var v = Place("R5 library", 3, 5, () => tribe.library && Day, 10f, 40f, 6f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 0.25f, 0), new Vector3(9f, 0.5f, 6f));      // the floor up three steps
            P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 2.6f, -2.7f), new Vector3(9f, 4.2f, 0.4f));      // back wall
            P(tr, PrimitiveType.Cube, Pale, new Vector3(-4.3f, 2.6f, 0), new Vector3(0.4f, 4.2f, 6f)); P(tr, PrimitiveType.Cube, Pale, new Vector3(4.3f, 2.6f, 0), new Vector3(0.4f, 4.2f, 6f));
            P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 4.9f, 0), new Vector3(9.6f, 0.5f, 6.6f));      // the roof slab
            for (int c = 0; c < 5; c++) P(tr, PrimitiveType.Cylinder, Pale, new Vector3(-3.6f + c * 1.8f, 2.6f, 2.7f), new Vector3(0.45f, 2.1f, 0.45f));
            // shelves of scrolls (or books) along the back wall, seen through the columns
            var wood = Planks; bool books = Has(Idea.Paper);
            for (int sh = 0; sh < 4; sh++)
            {
                P(tr, PrimitiveType.Cube, wood, new Vector3(0, 0.9f + sh * 0.75f, -2.25f), new Vector3(7.6f, 0.05f, 0.5f));
                for (int k = 0; k < 26; k++)
                {
                    var c = new Color(0.9f - (k % 3) * 0.1f, books ? 0.3f + (k % 5) * 0.1f : 0.82f, books ? 0.2f + (k % 4) * 0.08f : 0.62f);
                    if (books) P(tr, PrimitiveType.Cube, Cloth(c), new Vector3(-3.6f + k * 0.28f, 1.07f + sh * 0.75f, -2.25f), new Vector3(0.07f, 0.3f, 0.32f), default, false);
                    else P(tr, PrimitiveType.Cylinder, Parchment, new Vector3(-3.6f + k * 0.28f, 1.01f + sh * 0.75f, -2.25f), new Vector3(0.11f, 0.18f, 0.11f), new Vector3(90f, 0, 0), false);
                }
            }
            P(tr, PrimitiveType.Cube, wood, new Vector3(0, 1.1f, 0), new Vector3(3f, 0.06f, 1f));
            Person(tr, "Sitting_Idle_Loop", new Vector3(-0.8f, 0.5f, -0.8f), 0f);
            Person(tr, "Sitting_Idle_Loop", new Vector3(0.8f, 0.5f, 0.8f), 180f);
            Person(tr, "Idle_Loop", new Vector3(2.4f, 0.5f, -1.5f), 180f);
            v.look = v.at + Vector3.up * 2f; v.view = 12f;
        }

        void Mapmaker()
        {
            var v = Place("R15 mapmaker", 3, 5, () => Day && Has(Idea.Mapmaking), 6f, 26f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.8f, 0), new Vector3(1.8f, 0.06f, 1.2f));
            for (int i = 0; i < 4; i++) P(tr, PrimitiveType.Cube, Wood, new Vector3(i % 2 == 0 ? -0.8f : 0.8f, 0.4f, i < 2 ? -0.5f : 0.5f), new Vector3(0.07f, 0.8f, 0.07f));
            // the map: the island drawn on a hide (parchment later) with its coast and rivers
            var map = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    var q = new Vec2((x + 0.5f) / 64f * World.Size, (y + 0.5f) / 64f * World.Size);
                    bool known = sim.Seen(q);
                    bool land = !world.IsWaterAt(q) && world.HeightAt(q) > World.SeaLevel;
                    Color c = new Color(0.92f, 0.84f, 0.64f);
                    if (known && land) c = world.BiomeAt(q) == Biome.Forest ? new Color(0.62f, 0.66f, 0.42f) : new Color(0.82f, 0.72f, 0.5f);
                    else if (known) c = new Color(0.58f, 0.68f, 0.7f);
                    map.SetPixel(x, y, c);
                }
            map.Apply();
            var mm = new Material(Shader.Find("Standard")) { mainTexture = map }; mm.SetFloat("_Glossiness", 0.05f);
            P(tr, PrimitiveType.Cube, mm, new Vector3(0, 0.84f, 0), new Vector3(1.4f, 0.005f, 1f), default, false);
            Person(tr, "Fixing_Kneeling", new Vector3(0, 0, -0.95f), 0f);
            Person(tr, "Idle_Talking_Loop", new Vector3(1.2f, 0, 0.6f), -120f);
            v.look = v.at + Vector3.up * 0.9f; v.view = 4.5f;
        }

        // ------------------------------------------------------------ mills, print and steam

        void Painter()
        {
            var v = Place("R6 painter at the easel", 4, 7, () => Day && Dry, 30f, 110f); if (v == null) return;
            var tr = v.go.transform;
            // an easel of three legs, a canvas with the view on it, a stool and a box of paints
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-0.3f, 0.8f, 0.1f), new Vector3(0.03f, 0.85f, 0.03f), new Vector3(-8f, 0, 10f));
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0.3f, 0.8f, 0.1f), new Vector3(0.03f, 0.85f, 0.03f), new Vector3(-8f, 0, -10f));
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0, 0.8f, 0.45f), new Vector3(0.03f, 0.85f, 0.03f), new Vector3(20f, 0, 0));
            var canvas = new Texture2D(32, 24, TextureFormat.RGBA32, false);
            for (int y = 0; y < 24; y++) for (int x = 0; x < 32; x++)
                canvas.SetPixel(x, y, y > 14 ? Color.Lerp(new Color(0.55f, 0.7f, 0.9f), new Color(0.9f, 0.85f, 0.75f), (y - 14) / 10f) : y > 10 - Mathf.Sin(x * 0.3f) * 3f ? new Color(0.35f, 0.5f, 0.3f) : new Color(0.55f, 0.62f, 0.32f));
            canvas.Apply();
            var cm = new Material(Shader.Find("Standard")) { mainTexture = canvas }; cm.SetFloat("_Glossiness", 0.2f);
            P(tr, PrimitiveType.Cube, cm, new Vector3(0, 1.2f, 0.12f), new Vector3(0.8f, 0.6f, 0.02f), new Vector3(-10f, 180f, 0), false);
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0.6f, 0.2f, -0.5f), new Vector3(0.4f, 0.12f, 0.25f));
            Person(tr, "Idle_Loop", new Vector3(0, 0, -0.75f), 0f);
            v.look = v.at + new Vector3(0, 1.2f, 0); v.view = 4f;
        }

        void Bookseller()
        {
            var v = Place("R7 bookseller's stall", 4, 6, () => Day && Has(Idea.Printing), 6f, 30f, 5f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.8f, 0), new Vector3(2.4f, 0.06f, 0.9f));
            for (int i = 0; i < 4; i++) P(tr, PrimitiveType.Cube, Wood, new Vector3(i % 2 == 0 ? -1.1f : 1.1f, 0.4f, i < 2 ? -0.4f : 0.4f), new Vector3(0.07f, 0.8f, 0.07f));
            for (int i = 0; i < 4; i++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(i % 2 == 0 ? -1.2f : 1.2f, 1.2f, i < 2 ? -0.5f : 0.5f), new Vector3(0.05f, 1.2f, 0.05f));
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.3f, 0.45f, 0.35f)), new Vector3(0, 2.4f, 0), new Vector3(2.7f, 0.04f, 1.3f), new Vector3(8f, 0, 0));
            for (int k = 0; k < 22; k++)
            {
                var c = new Color(0.5f + (k % 4) * 0.12f, 0.2f + (k % 3) * 0.12f, 0.15f + (k % 5) * 0.06f);
                P(tr, PrimitiveType.Cube, Cloth(c), new Vector3(-1f + (k % 11) * 0.19f, 0.86f + (k / 11) * 0.05f, -0.2f + (k / 11) * 0.35f), new Vector3(0.16f, 0.04f + (k % 3) * 0.015f, 0.22f), new Vector3(0, (k * 13) % 20 - 10, 0), false);
            }
            Person(tr, "Idle_Talking_Loop", new Vector3(0, 0, -0.9f), 0f);
            Person(tr, "Idle_Loop", new Vector3(-0.5f, 0, 0.9f), 180f);
            Person(tr, "Idle_Headlow", new Vector3(0.7f, 0, 0.85f), 190f);
            v.look = v.at + Vector3.up * 1.1f; v.view = 5f;
        }

        void MusicHall()
        {
            var v = Place("R8 music hall", 5, 6, () => H > 18f || H < 0.5f, 4f, 20f, 5f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Paint(new Color(0.55f, 0.18f, 0.16f), 0.2f), new Vector3(0, 4f, -3f), new Vector3(12f, 8f, 6f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.9f, 0.85f, 0.72f), 0.3f), new Vector3(0, 8.4f, -0.2f), new Vector3(12.4f, 0.8f, 0.6f));      // the cornice
            P(tr, PrimitiveType.Cube, Glow(new Color(1f, 0.85f, 0.55f) * 0.8f), new Vector3(0, 1.4f, 0.02f), new Vector3(3f, 2.6f, 0.05f), default, false);      // the open doors, lit
            P(tr, PrimitiveType.Cube, Glow(new Color(1f, 0.9f, 0.7f) * 1.0f), new Vector3(0, 5.2f, 0.05f), new Vector3(7f, 1.1f, 0.06f), default, false);      // the name in lights
            for (int i = 0; i < 3; i++) P(tr, PrimitiveType.Cube, Cloth(new Color(0.95f, 0.88f, 0.6f)), new Vector3(-4.2f + i * 0.9f + (i > 1 ? 6.6f : 0f), 1.8f, 0.03f), new Vector3(0.7f, 1f, 0.02f), default, false);      // playbills
            for (int s = -1; s <= 1; s += 2)
            {
                P(tr, PrimitiveType.Cylinder, Metal(new Color(0.2f, 0.22f, 0.2f)), new Vector3(s * 3.2f, 1.6f, 1.2f), new Vector3(0.07f, 1.6f, 0.07f));
                P(tr, PrimitiveType.Sphere, Glow(new Color(1f, 0.85f, 0.55f) * 1.1f), new Vector3(s * 3.2f, 3.3f, 1.2f), Vector3.one * 0.3f, default, false);      // gas lamps
                Lamp(tr, new Vector3(s * 3.2f, 3.3f, 1.4f), new Color(1f, 0.82f, 0.55f), 8f, 0.9f);
            }
            for (int i = 0; i < 9; i++) Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-3f + (i % 5) * 1.4f, 0, 1.6f + (i / 5) * 1.1f), 180f + (i - 4) * 12f);
            v.look = v.at + Vector3.up * 3f; v.view = 14f;
        }

        void BankQueue()
        {
            var v = Place("R9 queue at the bank", 5, 8, () => Day && tribe.coins && tribe.price > 1.6f, 4f, 20f, 5f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 4f, -3.2f), new Vector3(10f, 8f, 6f));
            P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 0.3f, 0.3f), new Vector3(8f, 0.6f, 1.6f));      // the steps
            for (int c = 0; c < 4; c++) P(tr, PrimitiveType.Cylinder, Pale, new Vector3(-3f + c * 2f, 3.6f, 0.6f), new Vector3(0.6f, 3f, 0.6f));
            P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 7f, 0.6f), new Vector3(8.4f, 0.8f, 1.4f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.18f, 0.12f, 0.08f), 0.4f), new Vector3(0, 1.8f, -0.18f), new Vector3(1.8f, 2.6f, 0.05f));      // the shut doors
            // a long queue down the steps and along the street
            for (int i = 0; i < 16; i++) Person(tr, i % 4 == 0 ? "Idle_FoldArms_Loop" : i % 5 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-0.6f + Mathf.Sin(i * 0.5f) * 0.3f, 0, 1.6f + i * 0.75f), 180f);
            v.look = v.at + new Vector3(0, 2f, 4f); v.view = 13f;
        }

        void Villa()
        {
            var v = Place("R10 villa and garden", 4, 7, null, 40f, 140f, 10f); if (v == null) return;
            var tr = v.go.transform;
            var plaster = Paint(new Color(0.95f, 0.9f, 0.8f), 0.15f);
            P(tr, PrimitiveType.Cube, plaster, new Vector3(0, 3.2f, -4f), new Vector3(12f, 6.4f, 7f));
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("clay_plaster", 1.4f, new Color(0.62f, 0.3f, 0.2f), 0.1f), new Vector3(0, 7f, -4f), new Vector3(12.6f, 1.2f, 7.6f));
            for (int w = 0; w < 5; w++) for (int f = 0; f < 2; f++) P(tr, PrimitiveType.Cube, Paint(new Color(0.15f, 0.18f, 0.22f), 0.8f), new Vector3(-4.4f + w * 2.2f, 1.8f + f * 2.6f, -0.48f), new Vector3(0.9f, 1.5f, 0.05f), default, false);
            // the garden: a hedge round it, a path to the door, a fountain, a gardener
            var hedge = StructureVisuals.Mat("clay_plaster", 1f, new Color(0.42f, 0.66f, 0.3f), 0.05f, "Building", 0.6f);
            P(tr, PrimitiveType.Cube, hedge, new Vector3(-7f, 0.6f, 4f), new Vector3(0.8f, 1.2f, 16f)); P(tr, PrimitiveType.Cube, hedge, new Vector3(7f, 0.6f, 4f), new Vector3(0.8f, 1.2f, 16f));
            P(tr, PrimitiveType.Cube, hedge, new Vector3(-4.6f, 0.6f, 12f), new Vector3(5f, 1.2f, 0.8f)); P(tr, PrimitiveType.Cube, hedge, new Vector3(4.6f, 0.6f, 12f), new Vector3(5f, 1.2f, 0.8f));
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("dirt", 1f, new Color(0.9f, 0.85f, 0.75f), 0.05f, "Ground"), new Vector3(0, 0.02f, 5.5f), new Vector3(1.6f, 0.04f, 12f));
            P(tr, PrimitiveType.Cylinder, Pale, new Vector3(0, 0.3f, 6f), new Vector3(2.4f, 0.3f, 2.4f));
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.3f, 0.45f, 0.55f), 0.9f), new Vector3(0, 0.58f, 6f), new Vector3(2.1f, 0.02f, 2.1f), default, false);
            for (int k = 0; k < 8; k++) P(tr, PrimitiveType.Sphere, StructureVisuals.Mat("clay_plaster", 1f, k % 2 == 0 ? new Color(0.85f, 0.25f, 0.3f) : new Color(0.9f, 0.8f, 0.3f), 0.05f), new Vector3(k < 4 ? -3f : 3f, 0.25f, 3f + (k % 4) * 2f), new Vector3(1.1f, 0.5f, 1.1f));
            Person(tr, "Farm_Watering", new Vector3(-3f, 0, 1.8f), 30f);
            Person(tr, "Walk_Formal_Loop", new Vector3(1.2f, 0, 8f), 0f);
            v.look = v.at + new Vector3(0, 2f, 3f); v.view = 20f;
        }

        void Shacks()
        {
            var v = Place("R11 shacks at the edge of town", 5, 6, null, 20f, 90f, 7f); if (v == null) return;
            var tr = v.go.transform;
            var tin = Metal(new Color(0.55f, 0.5f, 0.45f)); var boards = StructureVisuals.Mat("rough_wood", 0.8f, new Color(0.5f, 0.42f, 0.34f));
            for (int i = 0; i < 6; i++)
            {
                var at = new Vector3((i % 3) * 4.2f - 4.2f, 0, (i / 3) * 4.8f - 2.4f);
                float yaw = (i * 37) % 20 - 10;
                var h = new GameObject("Shack"); h.transform.SetParent(tr, false); h.transform.localPosition = at; h.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                P(h.transform, PrimitiveType.Cube, boards, new Vector3(0, 1.1f, 0), new Vector3(3f, 2.2f, 2.6f));
                P(h.transform, PrimitiveType.Cube, tin, new Vector3(0, 2.3f, 0.1f), new Vector3(3.4f, 0.05f, 3.1f), new Vector3(8f, 0, 0));
                P(h.transform, PrimitiveType.Cube, Paint(new Color(0.08f, 0.07f, 0.06f), 0.1f), new Vector3(0.6f, 0.9f, 1.31f), new Vector3(0.8f, 1.7f, 0.02f), default, false);
                if (i % 2 == 0) P(h.transform, PrimitiveType.Cylinder, tin, new Vector3(-1f, 2.8f, -0.5f), new Vector3(0.15f, 0.6f, 0.15f));      // a stovepipe
            }
            Smoke(tr, new Vector3(-5.2f, 3.4f, -2.9f), 2f, 0.8f, new Color(0.4f, 0.38f, 0.36f, 0.5f));
            // washing on a line, children playing in the mud, a mother at a tub
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.8f, 0.78f, 0.7f)), new Vector3(0, 1.6f, 0.4f), new Vector3(6f, 0.01f, 0.01f), default, false);
            for (int k = 0; k < 6; k++) P(tr, PrimitiveType.Cube, Cloth(new Color(0.6f + (k % 3) * 0.12f, 0.55f, 0.5f + (k % 2) * 0.2f)), new Vector3(-2.5f + k * 1f, 1.3f, 0.4f), new Vector3(0.6f, 0.6f, 0.02f), default, false);
            Person(tr, "Farm_Harvest", new Vector3(2.5f, 0, 1.4f), 200f);
            Person(tr, "Jog_Fwd_Loop", new Vector3(-1.5f, 0, 1.8f), 90f, true);
            Person(tr, "Crouch_Idle_Loop", new Vector3(-0.5f, 0, 2.2f), 270f, true);
            v.look = v.at + new Vector3(0, 1.5f, 1f); v.view = 14f;
        }

        void SchoolLine()
        {
            var v = V("R12 schoolchildren in a line", 5, 8, () => Wd < 5 && (H > 7.8f && H < 8.6f || H > 15f && H < 15.8f), G(centre), 400f); if (v == null) return;
            var path = Street(5);
            var teacher = Person(v.go.transform, "Walk_Loop", Vector3.zero, 0f);
            if (teacher != null) { teacher.transform.SetParent(v.go.transform, true); Walk(teacher, path, 1.0f, Lane, 0.1f); }
            for (int i = 0; i < 12; i++)
            {
                var c = Person(v.go.transform, "Walk_Loop", Vector3.zero, 0f, true);
                if (c == null) break;
                c.transform.SetParent(v.go.transform, true);
                Walk(c, path, 1.0f, Lane + (i % 2) * 0.6f, 0.1f - (i / 2 + 1) * 0.006f);
            }
            v.look = path.Count > 0 ? path[path.Count / 2] + Vector3.up * 1f : v.at; v.view = 10f;
        }

        void Hopscotch()
        {
            var v = Place("R13 hopscotch and skipping", 5, 8, () => Day && Dry && !Winter, 4f, 24f); if (v == null) return;
            var tr = v.go.transform;
            var chalk = Paint(new Color(0.95f, 0.95f, 0.92f), 0.1f);
            for (int k = 0; k < 8; k++)
            {
                float z = k * 0.5f; float x = k % 3 == 1 ? 0f : k % 3 == 0 ? -0.25f : 0.25f;
                foreach (var (dx, dz, sx, sz) in new[] { (0f, -0.22f, 0.45f, 0.02f), (0f, 0.22f, 0.45f, 0.02f), (-0.22f, 0f, 0.02f, 0.45f), (0.22f, 0f, 0.02f, 0.45f) })
                    P(tr, PrimitiveType.Cube, chalk, new Vector3(x + dx, 0.01f, z + dz), new Vector3(sx, 0.005f, sz), default, false);
            }
            var hopper = Person(tr, "Jump_toIdle", new Vector3(0, 0, 0), 0f, true);
            Person(tr, "Idle_Loop", new Vector3(0.8f, 0, -0.6f), -30f, true);
            // skipping: two children turning a rope, one jumping
            var rope = P(tr, PrimitiveType.Cylinder, Cloth(new Color(0.85f, 0.2f, 0.2f)), new Vector3(3.5f, 0.9f, 1.5f), new Vector3(0.015f, 1.3f, 0.015f), new Vector3(0, 0, 90f), false).transform;
            Person(tr, "Idle_Loop", new Vector3(2.2f, 0, 1.5f), 90f, true); Person(tr, "Idle_Loop", new Vector3(4.8f, 0, 1.5f), -90f, true);
            var jumper = Person(tr, "Jump_toIdle", new Vector3(3.5f, 0, 1.5f), 0f, true);
            float t = 0f; var cvv = cv;
            v.tick = dt =>
            {
                t += dt;
                float a = t * 5f;
                rope.localPosition = new Vector3(3.5f, 0.9f + Mathf.Cos(a) * 0.8f, 1.5f + Mathf.Sin(a) * 0.5f);
                if (jumper != null) jumper.transform.localPosition = new Vector3(3.5f, Mathf.Max(0f, Mathf.Sin(a + 1.4f)) * 0.35f, 1.5f);
                if (hopper != null) { float hz = (t * 0.9f) % 4f; hopper.transform.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(hz * Mathf.PI * 2f)) * 0.25f, hz); }
            };
            v.look = v.at + new Vector3(1.5f, 0.8f, 1f); v.view = 6f;
        }

        // ------------------------------------------------------------ the modern age

        void Gallery()
        {
            var v = Place("R14 queue at the gallery", 7, 9, () => Day, 4f, 20f, 6f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Paint(new Color(0.92f, 0.92f, 0.9f), 0.3f), new Vector3(0, 5f, -4f), new Vector3(16f, 10f, 8f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.15f, 0.2f, 0.25f), 0.9f), new Vector3(0, 2.2f, -0.05f), new Vector3(8f, 4f, 0.1f), default, false);      // the glass front
            // banners for the show
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.85f, 0.2f, 0.25f)), new Vector3(-5.5f, 6f, 0.05f), new Vector3(1.6f, 6f, 0.05f), default, false);
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.2f, 0.4f, 0.8f)), new Vector3(5.5f, 6f, 0.05f), new Vector3(1.6f, 6f, 0.05f), default, false);
            for (int i = 0; i < 14; i++) Person(tr, i % 4 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(2f + (i % 2) * 0.6f, 0, 1.2f + i * 0.7f), 180f);
            v.look = v.at + new Vector3(0, 3f, 3f); v.view = 16f;
        }
    }
}
