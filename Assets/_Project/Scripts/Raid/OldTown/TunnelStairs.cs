using Dustline.CameraRig;
using Dustline.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Dustline.Raid
{
    // The steps between the town and the tunnel: walk into them, it gets dark for a moment, and one stands at the other end.
    // One of these per direction. Nobody follows: there is no way on the NavMesh, and no shot and no noise gets across.
    public sealed class TunnelStairs : OldTownWay
    {
        // from the point in front of it to the first step, and the size of the whole stair
        const float ToSteps = 1f, Width = 5f, Deep = 6f;
        // the steps down in the tunnel end at the wall
        const float DeepBelow = 3f;
        const int Steps = 7;

        readonly TunnelFade fade;
        // the way back, shut until he has let go of the stick
        TunnelStairs back;

        TunnelStairs(Vector3 from, Vector3 to, Vector3 into, TunnelFade fade) : base(from, from + into, Width * 0.5f - 0.4f, 0.05f)
        {
            Other = to;
            this.fade = fade;
        }

        public Vector3 Other { get; }

        // Both ends of a stair. Below, the steps lead up in the same direction as they lead down in the town.
        public static void Create(Transform parent, OldTownPlan.TunnelStair stair, TunnelFade fade, out TunnelStairs down, out TunnelStairs up)
        {
            float yaw = OldTownLayout.StairYaw(stair.Id);
            Vector3 into = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            down = new TunnelStairs(stair.Town, stair.Below, into, fade);
            up = new TunnelStairs(stair.Below, stair.Town, into, fade);
            down.back = up;
            up.back = down;
            Entrance(parent, stair, into, yaw);
            StepsUp(parent, stair, into, yaw);
        }

        static void Entrance(Transform parent, OldTownPlan.TunnelStair stair, Vector3 into, float yaw)
        {
            Vector3 middle = stair.Town + into * (ToSteps + Deep * 0.5f);
            Transform model = OldTownModels.Make(OldTownContent.StationStair, parent, middle, yaw);
            if (model == null)
            {
                model = QuarryModels.Empty(OldTownContent.StationStair, parent, middle, yaw);
                HazardParts.Box(model, "Dark", new Vector3(0f, 0.02f, 0f), new Vector3(Width - 0.6f, 0.03f, Deep - 0.3f), HazardParts.Dark);
                foreach (float x in new[] { -1f, 1f })
                    HazardParts.Box(model, "Wall", new Vector3(x * (Width * 0.5f - 0.15f), 0.5f, 0f), new Vector3(0.3f, 1f, Deep), OldTownPathParts.Cobble);
                HazardParts.Box(model, "Wall", new Vector3(0f, 0.5f, Deep * 0.5f - 0.15f), new Vector3(Width, 1f, 0.3f), OldTownPathParts.Cobble);
                foreach (float x in new[] { -1f, 1f })
                    HazardParts.Box(model, "Post", new Vector3(x * (Width * 0.5f - 0.15f), 1.5f, -Deep * 0.5f + 0.15f), new Vector3(0.14f, 3f, 0.14f), HazardParts.Dark);
                HazardParts.Box(model, "Sign", new Vector3(0f, 2.8f, -Deep * 0.5f + 0.15f), new Vector3(Width, 0.5f, 0.12f), new Color(0.16f, 0.36f, 0.3f));
                DepotParts.Text(model, "Name", stair.Town + into * (ToSteps + 0.05f) + Vector3.up * 2.8f, DepotParts.Facing, 0.3f, OldTownPathParts.Cream).text = stair.Name.ToUpperInvariant();
            }
            // nobody walks into the hole, neither here nor on the NavMesh; one shoots over it
            OldTownPathParts.Rail(parent, "Stair Block", middle + Vector3.up * 0.6f, new Vector3(Width, 1.2f, Deep), yaw, true);
        }

        static void StepsUp(Transform parent, OldTownPlan.TunnelStair stair, Vector3 into, float yaw)
        {
            Transform root = QuarryModels.Empty("Steps to " + stair.Name, parent, stair.Below + into * ToSteps, yaw);
            float deep = DeepBelow / Steps;
            for (int i = 0; i < Steps; i++)
            {
                float height = 0.3f * (i + 1);
                HazardParts.Box(root, "Step", new Vector3(0f, height * 0.5f, deep * (i + 0.5f)), new Vector3(Width - 1f, height, deep), i % 2 == 0 ? OldTownPathParts.Cobble : OldTownPathParts.Cobble * 0.85f);
            }
            Vector3 name = stair.Below + into * (ToSteps + DeepBelow - 0.2f) + Vector3.up * 2.9f;
            DepotParts.Text(root, "Name", name, DepotParts.Facing, 0.34f, OldTownPathParts.TunnelGreen).text = stair.Name.ToUpperInvariant();
            OldTownPathParts.Rail(parent, "Steps Block", stair.Below + into * (ToSteps + DeepBelow * 0.5f) + Vector3.up * 0.6f, new Vector3(Width - 1f, 1.2f, DeepBelow), yaw, true);
        }

        public override OldTownTravel Begin(Vector3 feet, Health player)
        {
            // the way out is always free, also when the ground is not found: there is nothing there but the platform
            Vector3 to = OldTownPathParts.Landing(0f, Other + OldTownPathsMath.Way(From, To), Other, out Vector3 found) ? found : Other;
            back.Shut();
            return new Walk(this, feet, to);
        }

        sealed class Walk : OldTownTravel
        {
            readonly TunnelStairs owner;
            readonly Vector3 from, to;
            float time;

            public Walk(TunnelStairs owner, Vector3 from, Vector3 to)
            {
                this.owner = owner;
                this.from = from;
                this.to = to;
                Feet = from;
            }

            public override void Begun(Health player)
            {
                owner.fade.Darken();
                OldTownPathSounds.Play(OldTownPathSounds.Stair, from);
            }

            public override bool Advance(float dt)
            {
                time += dt;
                // until it is quite dark
                if (time < TunnelFade.Seconds || !owner.fade.Dark && time < TunnelFade.Seconds * 2f)
                    return true;
                Feet = to;
                Follow(to - from);
                return false;
            }

            // The camera makes the same leap, or it would fly over half the world.
            static void Follow(Vector3 by)
            {
                IsometricFollowCamera view = IsometricFollowCamera.Current;
                if (view != null)
                    view.transform.position += by;
            }

            public override void Over() => owner.fade.Lighten();

            // he stays on the steps, and the picture comes back
            public override OldTownTravel Fallen() => new OldTownFall(Feet);
        }
    }

    // A black picture over everything but the controls, for the way through a stair.
    public sealed class TunnelFade : MonoBehaviour
    {
        public const float Seconds = 0.35f;

        Canvas canvas;
        Image image;
        float alpha, target;

        public bool Dark => alpha >= 1f;

        public static TunnelFade Create(Transform parent)
        {
            var go = new GameObject("Tunnel Fade");
            go.transform.SetParent(parent, false);
            return go.AddComponent<TunnelFade>();
        }

        void Awake()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // under the HUD (UI Toolkit panels start at 0)
            canvas.sortingOrder = -10;
            image = new GameObject("Black").AddComponent<Image>();
            image.transform.SetParent(transform, false);
            image.raycastTarget = false;
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            canvas.enabled = false;
        }

        public void Darken() => target = 1f;

        public void Lighten() => target = 0f;

        void Update()
        {
            if (alpha == target)
                return;
            alpha = Mathf.MoveTowards(alpha, target, Time.deltaTime / Seconds);
            image.color = new Color(0f, 0f, 0f, alpha);
            canvas.enabled = alpha > 0f;
        }
    }
}
