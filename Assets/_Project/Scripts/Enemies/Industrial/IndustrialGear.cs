using System;
using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    public enum GearBone { Head, Chest }

    // One thing an industrial enemy wears: a model, or a colored block as long as the model does not exist.
    [Serializable]
    public class GearPart
    {
        public string name;
        public GameObject model;
        public GearBone bone;
        // from the bone, in the enemy's space: right, up, forward. A model with an "Attach" point fits by itself and needs
        // none, unless placed says that offset is where its origin goes (doors: in front of the body, not on the arm).
        public Vector3 offset;
        public bool placed;
        public Vector3 blockOffset;
        public Vector3 euler;
        public PrimitiveType shape = PrimitiveType.Cube;
        public Vector3 size;
        public Color color = Color.gray;
        public bool glow;
    }

    // Hangs the gear on the character at the start (helmet, tank, door ...), so every type reads from above.
    public class IndustrialGear : MonoBehaviour
    {
        [SerializeField] GearPart[] parts = new GearPart[0];

        readonly Dictionary<string, Transform> worn = new Dictionary<string, Transform>();
        bool built;

        void Start() => Build();

        // The part with this name, null if it is not worn. Builds the gear if it was not built yet.
        public Transform Find(string part)
        {
            Build();
            return worn.TryGetValue(part, out Transform t) ? t : null;
        }

        void Build()
        {
            if (built)
                return;
            built = true;
            foreach (GearPart part in parts)
            {
                Transform bone = part.bone == GearBone.Head ? EnemyAccents.Head(gameObject) : EnemyAccents.Chest(gameObject);
                worn[part.name] = part.model != null
                    ? Wear(part, bone)
                    : Turned(EnemyAccents.Attach(gameObject, bone, part.name, part.shape, part.blockOffset, part.size, part.color, part.glow), part);
            }
            GetComponent<HitFlash>()?.Refresh();
        }

        static Transform Child(Transform root, string child)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == child)
                    return t;
            return null;
        }

        Transform Turned(Transform t, GearPart part)
        {
            t.rotation = transform.rotation * Quaternion.Euler(part.euler);
            return t;
        }

        Transform Wear(GearPart part, Transform bone)
        {
            var holder = new GameObject(part.name).transform;
            holder.SetParent(transform, false);
            Vector3 anchor = bone != transform ? transform.InverseTransformPoint(bone.position) : new Vector3(0f, 1.1f, 0f);
            holder.localPosition = anchor;
            holder.localRotation = Quaternion.Euler(part.euler);
            holder.localScale = Vector3.one * CharacterVisual.ModelScale;

            GameObject model = Instantiate(part.model, holder);
            Transform attach = part.placed ? null : Child(model.transform, "Attach");
            model.transform.localPosition = attach != null ? model.transform.localPosition - holder.InverseTransformPoint(attach.position) : part.offset;
            foreach (Collider c in model.GetComponentsInChildren<Collider>())
                Destroy(c);

            // one mesh, one material, like the weapon in the hand; models with a texture keep their own material
            var renderers = new List<Renderer>(model.GetComponentsInChildren<Renderer>(true));
            bool plain = true;
            foreach (Renderer r in renderers)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                foreach (Material m in r.sharedMaterials)
                    plain &= m == null || !m.HasProperty("_BaseMap") || m.GetTexture("_BaseMap") == null;
            }
            if (plain && renderers.Count > 0 && Application.isPlaying)
                CharacterBake.Bake(holder, renderers, null);

            if (bone != transform)
                holder.SetParent(bone, true);
            return holder;
        }
    }
}
