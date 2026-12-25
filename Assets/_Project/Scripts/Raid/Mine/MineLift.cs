using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The lift of the call-in exit: while somebody signals the bell rings and the cage comes up, when he leaves it sinks
    // again. Only a picture without colliders: the exit alone decides, and the player stays where he stands.
    public sealed class MineLift
    {
        public const string Model = "Mine_Lift", Cage = "Anim_Cage";
        const float Deep = 5.5f, BellEvery = 1.6f, Size = 2.6f;
        // it is there a little before the time is up
        const float ThereAt = 0.88f;

        readonly ExtractionZone exit;
        readonly Transform cage;
        readonly Vector3 top;
        float u, nextBell;

        public float Up => u;

        public MineLift(Transform parent, ExtractionZone exit)
        {
            this.exit = exit;
            // the cage of the model in the scene, when it has one that moves
            var found = new List<Transform>();
            ForestModels.InScene(Model, MinePlan.Lift, 4f, found);
            foreach (Transform t in found)
                if (cage == null)
                    cage = HazardParts.Find(t, Cage);
            if (cage == null)
            {
                HazardParts.Box(parent, "Lift Shaft", MinePlan.Lift + Vector3.up * 0.02f, new Vector3(Size + 0.3f, 0.04f, Size + 0.3f), Color.black);
                cage = Build(parent);
            }
            top = cage.position;
            cage.gameObject.SetActive(false);
        }

        static Transform Build(Transform parent)
        {
            Transform made = QuarryModels.Empty("Lift Cage", parent, MinePlan.Lift);
            const float Half = Size * 0.5f;
            HazardParts.Box(made, "Floor", Vector3.up * 0.1f, new Vector3(Size, 0.14f, Size), MineModels.Iron);
            HazardParts.Box(made, "Roof", Vector3.up * 2.7f, new Vector3(Size, 0.12f, Size), MineModels.Rust);
            HazardParts.Box(made, "Back", new Vector3(0f, 1.1f, Half), new Vector3(Size, 0.12f, 0.08f), MineModels.Brass);
            HazardParts.Box(made, "Lamp", Vector3.up * 2.5f, new Vector3(0.3f, 0.3f, 0.3f), MineModels.Lamp, true);
            for (int i = 0; i < 4; i++)
                HazardParts.Box(made, "Post", new Vector3(i % 2 == 0 ? -Half : Half, 1.4f, i < 2 ? -Half : Half), new Vector3(0.12f, 2.6f, 0.12f), MineModels.Iron);
            return made;
        }

        // How far the cage is up when the hold is this far, 0 to 1.
        public static float Height(float u) => Mathf.SmoothStep(0f, 1f, u);

        public void Tick(float dt)
        {
            if (exit == null || cage == null)
                return;
            // in the storm the exit is silent, the cage comes all the same
            bool called = exit.IsSignalling || exit.PlayerInside && exit.IsOpen;
            if (exit.IsSignalling && u < 1f && Time.time >= nextBell)
            {
                nextBell = Time.time + BellEvery;
                Audio.Sfx.Play(MineSounds.LiftBell, MinePlan.Lift);
            }
            float before = u;
            u = Mathf.MoveTowards(u, called ? 1f : 0f, dt / Mathf.Max(1f, exit.HoldSeconds * ThereAt));
            if (u == before)
                return;
            if (before <= 0f)
                Audio.Sfx.Play(MineSounds.LiftRun, MinePlan.Lift);
            else if (u >= 1f)
                Audio.Sfx.Play(MineSounds.LiftDock, MinePlan.Lift);
            if (cage.gameObject.activeSelf != u > 0f)
                cage.gameObject.SetActive(u > 0f);
            cage.position = top + Vector3.down * (Deep * (1f - Height(u)));
        }
    }
}
