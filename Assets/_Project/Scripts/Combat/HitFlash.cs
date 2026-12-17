using UnityEngine;

namespace Dustline.Combat
{
    // Briefly tints all renderers when the object takes damage. Uses property blocks, so shared materials stay untouched.
    [RequireComponent(typeof(Health))]
    public class HitFlash : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] Color flashColor = Color.white;
        [SerializeField, Min(0.01f)] float duration = 0.1f;

        Health health;
        Renderer[] renderers;
        Color[] baseColors;
        MaterialPropertyBlock block;
        float flashUntil = float.NegativeInfinity;
        bool flashing;

        void Awake()
        {
            health = GetComponent<Health>();
            block = new MaterialPropertyBlock();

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
                Apply(false);
        }

        void OnDamaged(Health source, DamageInfo info)
        {
            flashUntil = Time.time + duration;
            if (!flashing)
                Apply(true);
        }

        void Update()
        {
            if (flashing && Time.time >= flashUntil)
                Apply(false);
        }

        void Apply(bool flash)
        {
            flashing = flash;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                    continue;

                Material material = renderers[i].sharedMaterial;
                if (material == null || !material.HasProperty(BaseColorId))
                    continue;

                renderers[i].GetPropertyBlock(block);
                block.SetColor(BaseColorId, flash ? flashColor : baseColors[i]);
                renderers[i].SetPropertyBlock(block);
            }
        }
    }
}
