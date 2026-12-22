using Dustline.Combat;
using UnityEngine;

namespace Dustline.Raid
{
    // A blasting box with its plunger, one per charge and in sight of it. Whoever stands at it for 1.5 s fires that charge
    // early, with a short warning. Dead as soon as the charge counts or is gone.
    public sealed class BlastBox : MonoBehaviour
    {
        public const float HoldSeconds = 1.5f, HoldRadius = 1.5f;
        const float PlungerWay = 0.3f;

        string site;
        HoldSpot spot;
        Transform plunger;
        Vector3 plungerRest;
        Renderer[] ready = new Renderer[0];
        bool used;

        public string Site => site;

        public static BlastBox Create(Transform parent, QuarryLayout.BlastBoxSpot data)
        {
            Transform root = QuarryModels.Empty("Blast Box " + data.Site, parent, data.Position, data.Yaw);
            var made = root.gameObject.AddComponent<BlastBox>();
            made.Build(data);
            return made;
        }

        void Build(QuarryLayout.BlastBoxSpot data)
        {
            site = data.Site;
            Transform model = QuarryModels.Make(QuarryContent.BlastBox, transform, data.Position, data.Yaw);
            if (model != null)
            {
                plunger = HazardParts.Find(model, "Anim_Plunger");
                Transform lamp = HazardParts.Find(model, "Light_Ready");
                if (lamp != null)
                    ready = lamp.GetComponentsInChildren<Renderer>(true);
            }
            else
            {
                HazardParts.Box(transform, "Box", new Vector3(0f, 0.35f, 0f), new Vector3(0.7f, 0.7f, 0.6f), HazardParts.Red);
                plunger = HazardParts.Box(transform, "Plunger", new Vector3(0f, 0.95f, 0f), new Vector3(0.5f, 0.07f, 0.07f), HazardParts.Dark).transform;
                ready = new Renderer[] { HazardParts.Box(transform, "Ready", new Vector3(0.22f, 0.74f, 0f), Vector3.one * 0.1f, QuarryModels.Amber, true) };
            }
            if (plunger != null)
                plungerRest = plunger.localPosition;
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * 0.55f;
            box.size = new Vector3(0.8f, 1.1f, 0.8f);
            QuarryModels.Block(transform, Vector3.up * 0.55f, new Vector3(0.8f, 1.1f, 0.8f));
            spot = new HoldSpot(transform, data.Position, HoldRadius, HoldSeconds, "FIRES THE " + QuarryBlasts.NameOf(site).Replace("THE ", ""));
        }

        public void Tick(float dt, Health player, QuarryBlasts blasts)
        {
            bool live = blasts.IsBuried(site);
            if (spot.Tick(dt, player, live) && blasts.Trigger(site, BlastClock.BoxSeconds))
            {
                used = true;
                Audio.Sfx.Play(QuarrySounds.Plunger, transform.position);
            }
            foreach (Renderer lamp in ready)
                if (lamp != null && lamp.enabled != live)
                    lamp.enabled = live;
            if (plunger != null)
                plunger.localPosition = plungerRest + Vector3.down * (PlungerWay * (used ? 1f : spot.Progress));
        }
    }
}
