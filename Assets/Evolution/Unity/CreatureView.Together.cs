using System.Collections.Generic;
using UnityEngine;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>People and animals together: children feeding the tame goats (the goat turns to the outstretched hand),
    /// and people looking up at a skein of geese going over, the small ones pointing.</summary>
    public partial class CreatureView
    {
        public static int FeedersNow, Watchers, Pointers;
        readonly List<(Vector3 pos, int animal)> feeders = new List<(Vector3, int)>();
        readonly List<(Vector3 pos, int animal)> feedersNext = new List<(Vector3, int)>();

        static bool FeedingReason(Person p) => p.action != null && p.action.reason != null && p.action.reason.StartsWith("Here, little");

        /// <summary>A child holding out food to the nearest tame grazer: turned to it, right arm out to its muzzle.</summary>
        void FeedAnimal(Person p, Body b)
        {
            if (!p.alive || p.AgeYears >= 13f || !FeedingReason(p)) return;
            Vector3 me = b.rig.root.transform.position;
            Animal best = null; float bd = 4f * 4f; Vector3 bpos = default;
            foreach (var kv in beasts)
            {
                var an = world.animals.Find(x => x.id == kv.Key);
                if (an == null || !an.alive || an.ownerTribe != p.tribe || an.species == Species.Dog) continue;
                var ap = kv.Value.rig.root.transform.position;
                float d = (ap - me).sqrMagnitude;
                if (d < bd) { bd = d; best = an; bpos = ap; }
            }
            if (best == null) return;
            Vector3 to = bpos - me; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) b.rig.facing = Quaternion.Slerp(b.rig.facing, Quaternion.LookRotation(to), Mathf.Clamp01(Time.deltaTime * 4f));
            feedersNext.Add((me, best.id));
            FeedersNow++;
            if (b.upperArmR == null || b.lowerArmR == null || b.handR == null) return;
            var bst = beasts[best.id];
            // the hand held out flat at the height of the animal's mouth, a little in front of the child
            float mouthH = bst.rig.scale / Mathf.Max(0.001f, bst.baseScale) * (best.species == Species.Goat ? 0.55f : 0.9f);
            Vector3 hand = me + to.normalized * Mathf.Min(0.42f * b.rig.scale + 0.1f, to.magnitude * 0.6f);
            hand.y = Mathf.Min(me.y + mouthH, me.y + 1.1f * b.rig.scale);
            TwoBoneIK(b.upperArmR, b.lowerArmR, b.handR, hand, b.rig.facing * Vector3.right + Vector3.down, 0.95f);
            b.hasLook = true; b.lookAt = bpos + Vector3.up * mouthH;
        }

        /// <summary>A tame animal with a child feeding it turns to the child and puts its head down to the hand.</summary>
        bool FedBy(Animal a, Vector3 pos, out Vector3 child)
        {
            child = default;
            foreach (var f in feeders) if (f.animal == a.id && (f.pos - pos).sqrMagnitude < 4f * 4f) { child = f.pos; return true; }
            return false;
        }

        void SwapFeeders()
        {
            feeders.Clear(); feeders.AddRange(feedersNext); feedersNext.Clear();
        }

        public static int Teaching;
        static bool CopyingReason(Person p) => p.action != null && p.action.reason != null && p.action.reason.StartsWith("Like ");

        /// <summary>Learning by watching: a child copying a grown-up at work keeps its eyes on the grown-up's hands; the
        /// grown-up looks round at the child every few seconds, as if to say "like this", and goes back to the work.</summary>
        void TeachLook(Person p, Body b, float t)
        {
            if (p == null || !p.alive || b.head == null || b.hasLook) return;
            if (p.AgeYears < 12f && CopyingReason(p) && p.action.other != null && p.action.other.alive && bodies.TryGetValue(p.action.other.id, out var mb))
            {
                Vector3 hands = mb.handR != null ? mb.handR.position : mb.rig.root.transform.position + Vector3.up * 0.6f;
                if ((hands - b.head.position).sqrMagnitude < 6f * 6f) { b.hasLook = true; b.lookAt = hands; }
                return;
            }
            if (!p.IsAdult || CraftOf(p) == CraftKind.None) return;
            if (((t * 0.14f + p.id * 0.31f) % 1f) > 0.35f) return;
            Vector3 me = b.rig.root.transform.position;
            foreach (var kv in bodies)
            {
                var c = sim.Get(kv.Key);
                if (c == null || !c.alive || c.AgeYears >= 12f || !CopyingReason(c) || c.action.other != p || kv.Value.head == null) continue;
                if ((kv.Value.rig.root.transform.position - me).sqrMagnitude > 4f * 4f) continue;
                b.hasLook = true; b.lookAt = kv.Value.head.position;
                Teaching++;
                return;
            }
        }

        /// <summary>Geese going over: anyone standing about outdoors looks up at them; small children point.</summary>
        void WatchBirds(Person p, Body b, float t)
        {
            if (!Birds.SkeinVisible || b.hasLook || p == null || !p.alive || p.AgeYears < 2.5f || b.head == null || sim.IsAsleep(p)) return;
            var k = p.action != null ? p.action.kind : ActionKind.Idle;
            if (k != ActionKind.Idle && k != ActionKind.Wander && k != ActionKind.Socialize && k != ActionKind.WarmUp) return;
            Vector3 hp = b.head.position, to = Birds.SkeinNow - hp;
            float flat = new Vector2(to.x, to.z).magnitude;
            if (flat > 350f || to.y < 10f) return;
            // each person notices in their own moment, and looks for a while
            if (((t * 0.07f + p.id * 0.37f) % 1f) > 0.75f) return;
            b.hasLook = true; b.lookAt = Birds.SkeinNow;
            Watchers++;
            // the head tips right back: the look code halves the vertical, so tilt the neck up as well
            if (b.neck != null)
            {
                float up = Mathf.Clamp(Mathf.Atan2(to.y, flat) * Mathf.Rad2Deg, 0f, 55f) * 0.6f;
                b.neck.rotation = Quaternion.AngleAxis(-up, b.rig.facing * Vector3.right) * b.neck.rotation;
            }
            // small ones point at them with the right arm
            if (p.AgeYears < 10f && p.id % 2 == 0 && b.upperArmR != null && b.lowerArmR != null && b.handR != null && b.babyMode == 0 && !b.carried)
            {
                Vector3 shoulder = b.upperArmR.position;
                Vector3 aim = shoulder + to.normalized * 0.7f * b.rig.scale;
                TwoBoneIK(b.upperArmR, b.lowerArmR, b.handR, aim, b.rig.facing * Vector3.right + Vector3.down, 0.9f);
                Pointers++;
            }
        }
    }
}
