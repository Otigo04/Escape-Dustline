using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.AI;
using WarnMark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The mail run: a fast train that does not stop and throws out five bags beside the main track. Rings on the ground
    // show where they will land. Two of the bags are worth more than the others.
    public sealed class MailDrop
    {
        public const int Bags = 5;
        const float FallSeconds = 0.6f;
        const float FromTrack = -4.2f;
        static readonly Color Ring = new Color(1f, 0.86f, 0.5f);

        readonly Vector3[] spots = new Vector3[Bags];
        readonly WarnMark[] marks = new WarnMark[Bags];
        readonly Transform[] bags = new Transform[Bags];
        // below 0: still on the train, 1: on the ground
        readonly float[] fall = new float[Bags];
        bool done = true;

        public bool Done => done;
        public Vector3 Middle => spots[Bags / 2];

        // Picks the places: spread over the whole track, on ground one can walk on.
        public void Plan(System.Random random)
        {
            done = false;
            for (int i = 0; i < Bags; i++)
            {
                float x = -52f + i * 26f + (float)(random.NextDouble() - 0.5) * 12f;
                var at = new Vector3(x, 0f, DepotPlan.MainZ + FromTrack);
                spots[i] = NavMesh.SamplePosition(at, out NavMeshHit hit, 1.6f, NavMesh.AllAreas) && hit.position.y < 0.5f && hit.position.z < DepotPlan.MainZ - 2.6f ? hit.position : at;
                marks[i] ??= WarnMark.Disc(Ring);
                bags[i] = null;
                fall[i] = -1f;
            }
        }

        // warned: 0..1 through the announcement. mailX: where the mail coach is, dir: which way it goes.
        public void Tick(float dt, float warned, float mailX, float dir, EventLoot loot, DepotStock stock)
        {
            if (done)
                return;
            bool open = false;
            for (int i = 0; i < Bags; i++)
            {
                if (fall[i] >= 1f)
                    continue;
                open = true;
                if (fall[i] < 0f)
                {
                    marks[i].ShowDisc(spots[i], 1f, warned);
                    if ((mailX - spots[i].x) * dir < 0f)
                        continue;
                    fall[i] = 0f;
                    bags[i] = Bag(i, loot, stock);
                    Audio.Sfx.Play("crate_drop", spots[i], 0.8f, 1.3f);
                }
                fall[i] = Mathf.Min(1f, fall[i] + dt / FallSeconds);
                if (bags[i] != null)
                {
                    var from = new Vector3(spots[i].x, 2.4f, DepotPlan.MainZ - 1.6f);
                    Vector3 p = Vector3.Lerp(from, spots[i], fall[i]);
                    p.y += 1.2f * 4f * fall[i] * (1f - fall[i]);
                    bags[i].position = p;
                }
                if (fall[i] < 1f)
                    continue;
                marks[i].Hide();
                CombatFx.Sparkle(spots[i]);
            }
            done = !open;
        }

        // A crate of the map that looks like a mail bag.
        static Transform Bag(int i, EventLoot loot, DepotStock stock)
        {
            LootContainer made = loot.Make(EventLoot.Crate, new Vector3(0f, 2.4f, DepotPlan.MainZ), Quaternion.Euler(0f, 40f + i * 67f, 0f), null);
            if (made == null)
                return null;
            made.name = "Mail Bag";
            if (i % 3 != 1)
                made.SetBonus(null, 0, 0);
            GameObject model = stock.Prefab(DepotContent.MailBag);
            if (model == null)
                return made.transform;
            foreach (Renderer r in made.GetComponentsInChildren<Renderer>(true))
                r.enabled = false;
            Transform look = Object.Instantiate(model, made.transform).transform;
            look.localPosition = Vector3.zero;
            foreach (Collider c in look.GetComponentsInChildren<Collider>(true))
                c.enabled = false;
            foreach (Renderer r in look.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = !DepotParts.Is(r.transform, "COL_");
                r.renderingLayerMask |= NightFill.FillLayer;
            }
            return made.transform;
        }

        public void Destroy()
        {
            foreach (WarnMark mark in marks)
                mark?.Destroy();
        }
    }
}
