using UnityEngine;

namespace Dustline.Fx
{
    // Where a quest place is, for somebody who is close already: a small thin ring on the floor, see-through and still. It fades
    // away when the player is in the place, from there on the button or the tracker tells the rest.
    public class QuestSpotMarker : MonoBehaviour
    {
        const float Line = 0.06f;
        const float Visible = 0.34f, Faint = 0.12f;
        const float FadePerSecond = 1.2f;

        static readonly Color Gold = new Color(1f, 0.84f, 0.47f);

        MeshRenderer ring;
        Material material;
        Mesh mesh;
        float alpha, wanted;

        // How large the ring is for a place of this radius, in meters.
        public static float RadiusFor(float placeRadius) => Mathf.Clamp(placeRadius * 0.3f, 0.9f, 2.2f);

        public static QuestSpotMarker Create(Vector3 at, float placeRadius)
        {
            var marker = new GameObject("Quest Spot").AddComponent<QuestSpotMarker>();
            marker.Build(at, RadiusFor(placeRadius));
            return marker;
        }

        void Build(Vector3 at, float radius)
        {
            // the see-through particle material that ships with the effects, blended instead of added
            material = new Material(Resources.Load<Material>("Fx/Fx_Ring"));
            material.SetTexture("_BaseMap", null);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            // the mesh has both sides, only one may be drawn
            material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Back);

            mesh = GuideMarkers.RingMesh(radius, radius - Line, 48);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            ring = gameObject.AddComponent<MeshRenderer>();
            ring.sharedMaterial = material;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            transform.position = at;
            floor = at;
            Paint();
        }

        Vector3 floor;

        public void Show() => wanted = Visible;

        // the player is in the place, but the moment is not right yet (the storm, the crop)
        public void ShowFaint() => wanted = Faint;

        public void Hide() => wanted = 0f;

        void LateUpdate()
        {
            if (alpha != wanted)
            {
                alpha = Mathf.MoveTowards(alpha, wanted, FadePerSecond * Time.deltaTime);
                Paint();
            }
            if (ring.enabled)
                transform.position = GuideMarkers.OnGround(floor);
        }

        void Paint()
        {
            ring.enabled = alpha > 0.001f;
            material.SetColor("_BaseColor", new Color(Gold.r, Gold.g, Gold.b, alpha));
        }

        void OnDestroy()
        {
            if (material != null)
                Destroy(material);
            if (mesh != null)
                Destroy(mesh);
        }
    }
}
