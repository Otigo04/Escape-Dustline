using Dustline.Combat;
using Dustline.Fx;
using Dustline.Player;
using UnityEngine;

namespace Dustline.Raid
{
    // A searchlight on the wall or on The Eye: its beam wanders over the ground (BeamSweep) as a cone of light and a bright
    // ring one can see over the poppies. It can be shot out for the rest of the raid. BorderPaths asks whether it has the
    // player and fills the bar.
    public sealed class Searchlight : MonoBehaviour, IBorderTarget
    {
        const float LampHealth = 45f, LampRadius = 0.34f, GlassBefore = 0.36f;
        const int Around = 28;
        // the ring stands up from the ground, higher than the poppies
        const float RimHeight = 0.95f, SpotLift = 0.07f, EdgeWidth = 0.22f;
        // the parapet, or the roof of the tower, right at the lamp does not count as cover
        const float OwnWall = 3f, OwnTower = 9f;
        const float ShowWithin = 75f;

        BeamSweep sweep;
        Transform head;
        Quaternion headRest;
        Renderer[] lamp = new Renderer[0];
        MeshRenderer cone, spot, edge, rim;
        Mesh coneMesh, rimMesh, spotMesh, edgeMesh;
        readonly Vector3[] coneRing = new Vector3[Around * 2], rimRing = new Vector3[Around * 2], spotRing = new Vector3[Around * 2], edgeRing = new Vector3[Around * 2];
        Vector3 source;
        Vector2 at;
        float time, ownCover;
        bool dead, lit = true, red, onTower;

        public bool CanBeShot => !dead;
        public bool OnGround => false;
        public Vector3 Aim => source;
        public Transform Root => transform;
        // the middle of its light on the ground
        public Vector3 Spot => new Vector3(at.x, 0f, at.y);
        public bool Shines => !dead && lit;

        public static Searchlight Create(Transform parent, CheckpointPlan.Searchlight data, RoofThings things)
        {
            Vector3 post = PostOf(data, out bool tower);
            Transform root = QuarryModels.Empty("Searchlight " + data.Id, parent, post + Vector3.down * 2f);
            var made = root.gameObject.AddComponent<Searchlight>();
            made.Build(data, post, tower, things);
            return made;
        }

        // Two lamps share the middle of The Eye: each stands at the edge of its roof, on the side of its path.
        static Vector3 PostOf(CheckpointPlan.Searchlight data, out bool tower)
        {
            Vector3 eye = CheckpointPlan.Eye, from = data.Post - eye;
            from.y = 0f;
            tower = from.magnitude < CheckpointPlan.EyeRadius;
            if (!tower)
                return data.Post;
            Vector2 sum = Vector2.zero;
            foreach (Vector2 p in data.Path)
                sum += p;
            sum /= data.Path.Length;
            Vector3 way = new Vector3(sum.x - eye.x, 0f, sum.y - eye.z).normalized;
            return new Vector3(eye.x, data.Post.y, eye.z) + way * (CheckpointPlan.EyeRadius - 1.4f);
        }

        void Build(CheckpointPlan.Searchlight data, Vector3 post, bool tower, RoofThings things)
        {
            source = post;
            onTower = tower;
            ownCover = tower ? OwnTower : OwnWall;
            sweep = new BeamSweep(data.Path);
            // not all of them at the same end
            time = Mathf.Repeat(post.x * 1.7f + post.z * 0.9f, sweep.Period);

            var visual = QuarryModels.Empty("Visual", transform, transform.position);
            Transform model = CheckpointModels.Make(CheckpointContent.Searchlight, visual, transform.position, 0f);
            if (model != null)
            {
                head = HazardParts.Find(model, "Anim_Head");
                Transform glass = HazardParts.Find(model, "Light_Lamp");
                if (glass != null)
                    lamp = glass.GetComponentsInChildren<Renderer>(true);
            }
            else
            {
                HazardParts.Box(visual, "Post", new Vector3(0f, 0.8f, 0f), new Vector3(0.35f, 1.6f, 0.35f), CheckpointModels.Steel);
                head = QuarryModels.Empty("Anim_Head", visual, post);
                HazardParts.Box(head, "Drum", Vector3.zero, new Vector3(1f, 1f, 0.8f), CheckpointModels.Petrol);
                lamp = new Renderer[] { HazardParts.Box(head, "Light_Lamp", new Vector3(0f, 0f, 0.42f), new Vector3(0.8f, 0.8f, 0.06f), BorderLight.Beam, true) };
            }
            if (head != null)
            {
                headRest = head.rotation;
                source = head.position;
            }
            things.Add(visual);

            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.2f, 0f);
            box.size = new Vector3(1.3f, 2.4f, 1.3f);
            var prop = gameObject.AddComponent<Destructible>();
            prop.Configure(DestructibleKind.Wood, LampHealth, visual, new Color(0.75f, 0.85f, 0.9f), 0.75f);
            prop.Broken += OnBroken;

            coneMesh = BorderLight.Tube("Searchlight Cone", Around, 1f, 0.12f);
            cone = BorderLight.Shape("Cone", transform, coneMesh, null);
            rimMesh = BorderLight.Tube("Searchlight Rim", Around, 1f, 0f);
            rim = BorderLight.Shape("Rim", transform, rimMesh, null);
            spotMesh = BorderLight.Tube("Searchlight Spot", Around, 1f, 1f);
            spot = BorderLight.Shape("Spot", transform, spotMesh, null);
            edgeMesh = BorderLight.Tube("Searchlight Edge", Around, 1f, 1f);
            edge = BorderLight.Shape("Edge", transform, edgeMesh, null);
            // these lie in the world
            foreach (MeshRenderer part in new[] { cone, rim, spot, edge })
                part.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            red = true;
            Tint(false);
        }

        void Tint(bool alarm)
        {
            if (red == alarm)
                return;
            red = alarm;
            Color c = alarm ? BorderLight.Caught : BorderLight.Beam;
            cone.sharedMaterial = BorderLight.Glow(new Color(c.r, c.g, c.b, 0.16f));
            rim.sharedMaterial = BorderLight.Glow(new Color(c.r, c.g, c.b, 0.55f));
            spot.sharedMaterial = BorderLight.Glow(new Color(c.r, c.g, c.b, 0.26f));
            edge.sharedMaterial = BorderLight.Glow(new Color(c.r, c.g, c.b, 0.85f));
        }

        // on: the power is there. True while the player stands in its light.
        public bool Tick(float dt, Health player, bool on, bool alarm)
        {
            if (dead)
                return false;
            if (lit != on)
            {
                lit = on;
                QuarryModels.Switch(lamp, on);
            }
            if (on)
                time += dt;
            at = sweep.At(time);
            Vector3 body = player.transform.position;
            float x = body.x - at.x, z = body.z - at.y;
            bool shown = on && x * x + z * z < ShowWithin * ShowWithin;
            if (rim.enabled != shown)
                rim.enabled = spot.enabled = edge.enabled = shown;
            // inside the house below the lamp its roof is folded away, and the beam would hang in the room
            bool above = shown && !SearchlightRules.IsBelow(onTower, body, QuarryModels.Feet(player));
            if (cone.enabled != above)
                cone.enabled = above;
            if (!shown)
                return false;

            Tint(alarm);
            Vector3 ground = Spot;
            Lay(ground);
            // the lamp looks to +z
            if (head != null)
                head.rotation = Quaternion.LookRotation(ground - source) * headRest;
            return Has(player);
        }

        // The light on the ground and the cone above it. Both end where a house begins.
        void Lay(Vector3 ground)
        {
            Vector3 from = source + (ground - source).normalized * GlassBefore;
            for (int i = 0; i < Around; i++)
            {
                float a = i * Mathf.PI * 2f / Around;
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float reach = BeamRoofs.Reach(ground, way, CheckpointPlan.BeamRadius);
                bool whole = reach > CheckpointPlan.BeamRadius - 0.01f;
                Vector3 low = ground + way * reach + Vector3.up * SpotLift, glass = from + way * LampRadius;
                Vector3 far = ground + way * CheckpointPlan.BeamRadius + Vector3.up * SpotLift;
                coneRing[i * 2] = glass;
                coneRing[i * 2 + 1] = Vector3.Lerp(glass, far, BeamRoofs.Enters(glass, far));
                rimRing[i * 2] = low;
                rimRing[i * 2 + 1] = low + Vector3.up * (whole ? RimHeight - SpotLift : 0f);
                spotRing[i * 2] = ground + Vector3.up * SpotLift;
                spotRing[i * 2 + 1] = low;
                edgeRing[i * 2] = ground + way * Mathf.Max(0f, reach - EdgeWidth) + Vector3.up * (SpotLift + 0.01f);
                edgeRing[i * 2 + 1] = low + Vector3.up * 0.01f;
            }
            BorderLight.Set(coneMesh, coneRing);
            BorderLight.Set(rimMesh, rimRing);
            BorderLight.Set(spotMesh, spotRing);
            BorderLight.Set(edgeMesh, edgeRing);
        }

        bool Has(Health player)
        {
            Vector3 body = player.transform.position;
            if (player.IsDead || !SearchlightRules.InSpot(at, body, QuarryModels.Feet(player)) || SearchlightRules.UnderRoof(body))
                return false;
            // a roll is too quick for them
            if (player.TryGetComponent(out DodgeAbility dodge) && dodge.IsDodging)
                return false;
            // behind a wall, a car, a tank trap
            Vector3 to = source - body;
            float far = to.magnitude - ownCover;
            if (far <= 0f)
                return true;
            return !Physics.Raycast(body, to.normalized, out RaycastHit hit, far, ~0, QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<Health>() == player;
        }

        void OnBroken(Destructible broken)
        {
            dead = true;
            cone.enabled = rim.enabled = spot.enabled = edge.enabled = false;
            QuarryModels.Switch(lamp, false);
            BorderSounds.Play(BorderSounds.LampBreak, source);
            BorderSounds.Play(BorderSounds.Spotted, source, 0.8f, 0.8f);
            CombatFx.Shock(source, 1.4f);
            CombatFx.Sparkle(source);
        }

        void OnDestroy()
        {
            if (coneMesh != null)
                Destroy(coneMesh);
            if (rimMesh != null)
                Destroy(rimMesh);
            if (spotMesh != null)
                Destroy(spotMesh);
            if (edgeMesh != null)
                Destroy(edgeMesh);
        }
    }
}
