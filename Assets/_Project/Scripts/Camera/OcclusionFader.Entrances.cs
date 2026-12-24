using System.Collections.Generic;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.CameraRig
{
    // In the hole the walls of a building are faint, and with them the frame of its door. While a building gives way, and
    // while the player stands in it, a mark on the ground shows the nearest ways in: a bar on the threshold and an arrow
    // that points into the building. It is drawn before the faint walls, so it shows through them.
    public partial class OcclusionFader
    {
        const int MostEntrances = 3;
        const float EntranceRange = 9f;
        // before the steps of the houses, not under them
        const float EntranceHeight = 0.06f, EntranceAhead = 1.25f;
        // more than this above or below the ground floor the doors do not concern the player
        const float EntranceLevel = 2.6f;
        static readonly Color EntranceColor = new Color(1f, 0.78f, 0.3f);

        readonly Transform[] entranceMarks = new Transform[MostEntrances];
        readonly RaycastHit[] feel = new RaycastHit[12];
        Material entranceMaterial;
        Mesh entranceMesh;
        House entrancesOf;

        void ShowEntrances(House house)
        {
            if (house == null || Mathf.Abs(target.position.y - GroundOf(house)) > EntranceLevel)
            {
                HideEntrances();
                return;
            }

            house.Doorways ??= FindDoorways(house);
            entrancesOf = house;
            int shown = 0;
            // the nearest ones, without sorting: a building has few
            for (int i = 0; i < house.Doorways.Count && shown < MostEntrances; i++)
            {
                Doorway door = house.Doorways[i];
                float mine = Flat(door.Position - target.position);
                if (mine > EntranceRange * EntranceRange || Nearer(house.Doorways, i, mine) >= MostEntrances)
                    continue;
                Transform mark = entranceMarks[shown] ??= NewMark();
                mark.SetPositionAndRotation(door.Position + door.Out * EntranceAhead + Vector3.up * EntranceHeight, Quaternion.LookRotation(-door.Out, Vector3.up));
                mark.localScale = new Vector3(Mathf.Clamp(door.Width, 0.9f, 2.4f), 1f, 1f);
                if (!mark.gameObject.activeSelf)
                    mark.gameObject.SetActive(true);
                shown++;
            }

            for (int i = shown; i < MostEntrances; i++)
                if (entranceMarks[i] != null && entranceMarks[i].gameObject.activeSelf)
                    entranceMarks[i].gameObject.SetActive(false);
        }

        void HideEntrances()
        {
            if (entrancesOf == null)
                return;
            entrancesOf = null;
            foreach (Transform mark in entranceMarks)
                if (mark != null)
                    mark.gameObject.SetActive(false);
        }

        int Nearer(List<Doorway> doors, int than, float distance)
        {
            int count = 0;
            for (int i = 0; i < doors.Count; i++)
            {
                float other = Flat(doors[i].Position - target.position);
                if (i != than && (other < distance || other == distance && i < than))
                    count++;
            }
            return count;
        }

        static float Flat(Vector3 v) => v.x * v.x + v.z * v.z;

        static float GroundOf(House house) => (house.Cutaway != null ? house.Cutaway.transform : house.Storeys.transform).position.y;

        List<Doorway> FindDoorways(House house)
        {
            float ground = GroundOf(house) + 1f;
            if (house.Cutaway != null)
            {
                BuildingCutaway c = house.Cutaway;
                return Doorways.Find(new Vector3(c.Center.x, ground, c.Center.z), c.Yaw, c.Size, CanWalkIn);
            }

            Rect r = house.Storeys.Footprint;
            return Doorways.Find(new Vector3(r.center.x, ground, r.center.y), 0f, r.size, CanWalkIn);
        }

        // From a step outside to a good step inside nothing solid. People and doors that swing open do not count.
        bool CanWalkIn(Vector3 onWall, Vector3 outward)
        {
            int count = Physics.SphereCastNonAlloc(onWall + outward * 0.35f, 0.2f, -outward, feel, 1.5f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider c = feel[i].collider;
                if (!(c is CharacterController) && c.GetComponentInParent<SwingDoor>() == null)
                    return false;
            }
            return true;
        }

        Transform NewMark()
        {
            if (entranceMaterial == null)
            {
                var source = Resources.Load<Material>("Fx/Guide");
                entranceMaterial = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                entranceMaterial.name = "Entrance Mark";
                entranceMaterial.color = EntranceColor;
                entranceMesh = EntranceMesh();
            }

            var go = new GameObject("Entrance Mark");
            go.AddComponent<MeshFilter>().sharedMesh = entranceMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = entranceMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        // one meter wide, looking along z into the building: the bar on the threshold, before it the arrow
        static Mesh EntranceMesh()
        {
            var mesh = new Mesh { name = "Entrance Mark" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, 0f, 0.42f), new Vector3(-0.5f, 0f, 0.54f), new Vector3(0.5f, 0f, 0.54f), new Vector3(0.5f, 0f, 0.42f),
                new Vector3(-0.24f, 0f, -0.1f), new Vector3(0f, 0f, 0.24f), new Vector3(0.24f, 0f, -0.1f),
                new Vector3(-0.24f, 0f, -0.26f), new Vector3(0f, 0f, 0.08f), new Vector3(0.24f, 0f, -0.26f)
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 7, 4, 5, 7, 5, 8, 8, 5, 6, 8, 6, 9 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        void DropEntrances()
        {
            foreach (Transform mark in entranceMarks)
                if (mark != null)
                    Destroy(mark.gameObject);
            if (entranceMaterial != null)
                Destroy(entranceMaterial);
            if (entranceMesh != null)
                Destroy(entranceMesh);
        }
    }
}
