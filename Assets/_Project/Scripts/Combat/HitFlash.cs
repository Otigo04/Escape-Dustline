using UnityEngine;

namespace Dustline.Combat
{
    // Briefly tints all renderers: on damage, and on request (e.g. an enemy telegraphing its shot).
    // Uses property blocks, so shared materials stay untouched.
    [RequireComponent(typeof(Health))]
    public class HitFlash : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        [SerializeField] Color damageColor = Color.white;
        [SerializeField, Min(0.01f)] float damageDuration = 0.1f;

        Health health;
        Renderer[] renderers;
        Color[] baseColors;
        MaterialPropertyBlock block;
        Color currentColor;
        float flashUntil = float.NegativeInfinity;
        bool flashing;

        void Awake()
        {
            health = GetComponent<Health>();
            block = new MaterialPropertyBlock();
            Refresh();
        }

        // Reads the renderers and their colors again. Call after the model or its colors changed (character appearance).
        public void Refresh()
        {
            if (flashing)
                Restore();

            renderers = GetComponentsInChildren<Renderer>();
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                Material material = renderers[i].sharedMaterial;
                baseColors[i] = material != null && material.HasProperty(BaseColorId) ? material.GetColor(BaseColorId) : Color.white;
            }
        }

        void OnEnable() => health.Damaged += OnDamaged;

        void OnDisable()
        {
            health.Damaged -= OnDamaged;
            if (flashing)
                Restore();
        }

        // Tints everything with the color for the given time. A later call replaces an earlier one.
        public void Flash(Color color, float seconds)
        {
            currentColor = color;
            flashUntil = Time.time + seconds;
            flashing = true;
            Tint(true);
        }

        void OnDamaged(Health source, DamageInfo info) => Flash(damageColor, damageDuration);

        void Update()
        {
            if (flashing && Time.time >= flashUntil)
                Restore();
        }

        void Restore()
        {
            flashing = false;
            Tint(false);
        }

        void Tint(bool tinted)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                    continue;

                Material material = renderers[i].sharedMaterial;
                if (material == null || !material.HasProperty(BaseColorId))
                    continue;

                if (!tinted)
                {
                    // clearing the block restores every material slot (a skinned character has several)
                    renderers[i].SetPropertyBlock(null);
                    continue;
                }

                renderers[i].GetPropertyBlock(block);
                block.SetColor(BaseColorId, currentColor);
                // baked characters take their colors from a texture: white under the flash, so it shows in full
                if (material.GetTexture(BaseMapId) != null)
                    block.SetTexture(BaseMapId, Texture2D.whiteTexture);
                renderers[i].SetPropertyBlock(block);
            }
        }
    }
}
