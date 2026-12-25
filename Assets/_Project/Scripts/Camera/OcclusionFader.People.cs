using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;

namespace Dustline.CameraRig
{
    // Somebody out in the open behind a house: the player looks straight at him, the camera sees only walls and roof. The
    // hole of OcclusionFader.Houses is around the player, not around him. So what the house covers of him is drawn over it as
    // a flat figure (Resources/Fx/Behind.shader). Only with a clear line from the player: whoever stands in a house, behind
    // one, in smoke, in the crop or on another storey stays a secret.
    public partial class OcclusionFader
    {
        // further away nobody is worth a second draw call; and never more than this at once
        public const float PeopleRange = 28f;
        const int MostPeople = 8;
        const float PeopleSpeed = 6f;
        // the roof sticks out over the walls
        const float Eaves = 0.6f;
        const float ByDay = 1f, ByNight = 0.65f;
        static readonly int ShownId = Shader.PropertyToID("_Shown");

        sealed class Figure
        {
            public readonly List<Renderer> Renderers = new List<Renderer>();
            public Material Material;
            public float Shown;
            public bool Wanted;
        }

        Shader behindShader;
        readonly Dictionary<GameObject, Figure> figures = new Dictionary<GameObject, Figure>();
        readonly List<GameObject> figuresDone = new List<GameObject>();
        readonly List<SkinnedMeshRenderer> bodies = new List<SkinnedMeshRenderer>();

        // Can a house with these walls (and its eaves) stand between this point and the camera?
        public static bool StandsBefore(Vector3 centre, float yaw, Vector2 size, float ground, float top, Vector3 point, Vector3 toCamera)
        {
            Quaternion turn = Quaternion.Euler(0f, -yaw, 0f);
            var box = new Bounds(new Vector3(0f, (ground + top) * 0.5f, 0f), new Vector3(size.x + Eaves * 2f, top - ground, size.y + Eaves * 2f));
            var from = new Vector3(centre.x, 0f, centre.z);
            return box.IntersectRay(new Ray(turn * (point - from), turn * toCamera));
        }

        // With the other looks, ten times a second.
        void ViewPeople()
        {
            foreach (var pair in figures)
                pair.Value.Wanted = false;
            int count = 0;
            if (nearHouses.Count > 0)
                for (int i = 0; i < Health.Active.Count && count < MostPeople; i++)
                {
                    Health body = Health.Active[i];
                    if (!IsHiddenFromCamera(body))
                        continue;
                    count++;
                    if (!figures.TryGetValue(body.gameObject, out Figure f))
                        figures[body.gameObject] = f = NewFigure(body.gameObject);
                    f.Wanted = true;
                }
        }

        bool IsHiddenFromCamera(Health body)
        {
            if (body.Team != Team.Enemy || body.IsDead)
                return false;
            GameObject go = body.gameObject;
            Vector3 at = go.transform.position;
            if ((at - target.position).sqrMagnitude > PeopleRange * PeopleRange || !go.TryGetComponent(out CharacterController _))
                return false;
            Vector3 onScreen = cam.WorldToViewportPoint(at);
            if (onScreen.x < -0.05f || onScreen.x > 1.05f || onScreen.y < -0.05f || onScreen.y > 1.05f)
                return false;
            if (Unseen.Is(go) || EnemyHealthBar.Concealed(body) || !Storeys.SameFeet(target, go.transform) || HouseAround(at) != null)
                return false;
            // the looks come last, they cost the most
            return HouseBefore(at) && !SmokeCloud.Blocks(target.position, at) && Sees(go, at);
        }

        bool HouseBefore(Vector3 at)
        {
            Vector3 toCamera = -cam.transform.forward;
            foreach (House house in nearHouses)
            {
                // these are see-through already
                if (!house.Alive || house.PlayerInside || house.Aside)
                    continue;
                Footprint(house, out Vector3 centre, out float yaw, out Vector2 size);
                float ground = GroundOf(house), top = house.Bounds.max.y;
                if (StandsBefore(centre, yaw, size, ground, top, at, toCamera) || StandsBefore(centre, yaw, size, ground, top, at + Vector3.up * 0.7f, toCamera))
                    return true;
            }
            return false;
        }

        // Every frame: nobody pops up or goes out at once.
        void FadePeople()
        {
            if (figures.Count == 0)
                return;
            float full = Mathf.Lerp(ByDay, ByNight, DayNightCycle.CurrentDarkness);
            figuresDone.Clear();
            foreach (var pair in figures)
            {
                Figure f = pair.Value;
                bool wanted = f.Wanted && pair.Key != null;
                f.Shown = Mathf.MoveTowards(f.Shown, wanted ? 1f : 0f, PeopleSpeed * Time.unscaledDeltaTime);
                if (!wanted && f.Shown <= 0f)
                    figuresDone.Add(pair.Key);
                else if (f.Material != null)
                    f.Material.SetFloat(ShownId, f.Shown * full);
            }
            foreach (GameObject go in figuresDone)
            {
                Drop(figures[go]);
                figures.Remove(go);
            }
        }

        Figure NewFigure(GameObject go)
        {
            var f = new Figure();
            behindShader ??= Resources.Load<Shader>("Fx/Behind");
            if (behindShader == null)
                return f;
            f.Material = new Material(behindShader) { name = "Behind", hideFlags = HideFlags.DontSave };
            f.Material.SetFloat(ShownId, 0f);
            go.GetComponentsInChildren(false, bodies);
            foreach (SkinnedMeshRenderer r in bodies)
                if (r.enabled && r.sharedMesh != null)
                {
                    AddLast(r, f.Material);
                    f.Renderers.Add(r);
                }
            bodies.Clear();
            return f;
        }

        // One material more than the mesh has parts: the last part is drawn with it once more. A character is one part
        // (CharacterBake).
        public static void AddLast(Renderer r, Material extra)
        {
            Material[] now = r.sharedMaterials;
            System.Array.Resize(ref now, now.Length + 1);
            now[now.Length - 1] = extra;
            r.sharedMaterials = now;
        }

        public static void TakeOff(Renderer r, Material extra)
        {
            var left = new List<Material>(r.sharedMaterials);
            if (left.Remove(extra))
                r.sharedMaterials = left.ToArray();
        }

        static void Drop(Figure f)
        {
            foreach (Renderer r in f.Renderers)
                if (r != null)
                    TakeOff(r, f.Material);
            if (f.Material != null)
                Destroy(f.Material);
        }

        void DropPeople()
        {
            foreach (var pair in figures)
                Drop(pair.Value);
            figures.Clear();
        }
    }
}
