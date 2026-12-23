using Dustline.Combat;
using UnityEngine;

namespace Dustline.Raid
{
    // From the roof onto an awning and from there to the street, soft and only downwards.
    public sealed class AwningDrop : OldTownWay
    {
        const float PoleAside = 2.06f, PoleOut = 1.1f;

        // hangs at the height of the ground: squeezed along y it gives way
        readonly Transform cloth;
        readonly Vector3 clothScale;

        public AwningDrop(Transform parent, RoofThings things, Vector3 from, Vector3 to) : base(from, to, RoofJump.GapHalf, 0.18f)
        {
            Vector3 way = OldTownPathsMath.Way(from, to);
            float yaw = OldTownPathParts.YawOf(way);
            RoofJump.Mark(parent, things, from, way);
            OldTownPathParts.Rail(parent, "Awning Edge", from + way * (OldTownPathsMath.ToEdge - 0.1f) + Vector3.up * 0.45f, new Vector3(2.4f, 0.9f, 0.12f), yaw);

            // the wall is at its back, its front (-z) looks to the street
            Vector3 middle = from + way * (OldTownPathsMath.ToEdge + OldTownPathsMath.ClothOut);
            middle.y = to.y;
            Transform model = OldTownModels.Make(OldTownContent.Awning, parent, middle, yaw + 180f);
            cloth = model != null ? HazardParts.Find(model, "Anim_Cloth") : null;
            if (model == null)
            {
                cloth = QuarryModels.Empty("Anim_Cloth", parent, middle, yaw);
                for (int i = 0; i < 5; i++)
                {
                    Transform strip = HazardParts.Box(cloth, "Strip", new Vector3(-1.6f + i * 0.8f, OldTownPathsMath.AwningHeight - 0.05f, 0f), new Vector3(0.8f, 0.08f, 2.7f), i % 2 == 0 ? OldTownPathParts.Brick : OldTownPathParts.Cream).transform;
                    strip.localRotation = Quaternion.Euler(16f, 0f, 0f);
                }
                foreach (float x in new[] { -1f, 1f })
                    HazardParts.Box(cloth, "Pole", new Vector3(x * PoleAside, 1.2f, PoleOut), new Vector3(0.09f, 2.4f, 0.09f), HazardParts.Dark);
            }
            var right = new Vector3(way.z, 0f, -way.x);
            foreach (float x in new[] { -1f, 1f })
                OldTownPathParts.Rail(parent, "Awning Pole", middle + right * (x * PoleAside) + way * PoleOut + Vector3.up * 1.2f, new Vector3(0.4f, 2.4f, 0.4f), yaw, true);
            if (cloth != null)
                clothScale = cloth.localScale;
        }

        public override OldTownTravel Begin(Vector3 feet, Health player)
        {
            float aside = OldTownPathsMath.Aside(feet, From, OldTownPathsMath.Way(From, To));
            return OldTownPathParts.Landing(aside, From, To, out Vector3 at) ? new Bounce(this, feet, at, aside) : null;
        }

        void Sag(float depth)
        {
            if (cloth != null)
                cloth.localScale = new Vector3(clothScale.x, clothScale.y * (1f - 0.2f * depth), clothScale.z);
        }

        sealed class Bounce : OldTownTravel
        {
            readonly AwningDrop owner;
            readonly Vector3 from, cloth, to;
            float time;
            bool bounced;

            public Bounce(AwningDrop owner, Vector3 from, Vector3 to, float aside)
            {
                this.owner = owner;
                this.from = from;
                this.to = to;
                Vector3 way = OldTownPathsMath.Way(owner.From, owner.To);
                cloth = OldTownPathsMath.AwningOf(owner.From, owner.To) + new Vector3(way.z, 0f, -way.x) * aside;
                Feet = from;
            }

            public override void Begun(Health player) => OldTownPathSounds.Play(OldTownPathSounds.Leap, from, 0.8f);

            public override bool Advance(float dt)
            {
                time += dt;
                float u = Mathf.Clamp01(time / OldTownPathsMath.DropSeconds);
                Feet = OldTownPathsMath.Drop(from, cloth, to, u);
                owner.Sag(OldTownPathsMath.Sag(u));
                if (!bounced && u >= OldTownPathsMath.BounceAt)
                {
                    bounced = true;
                    OldTownPathSounds.Play(OldTownPathSounds.Cloth, Feet);
                }
                if (u < 1f)
                    return true;
                OldTownPathSounds.Play(OldTownPathSounds.Land, to);
                return false;
            }

            public override void Over() => owner.Sag(0f);
        }
    }
}
