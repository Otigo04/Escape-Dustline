using Dustline.Fx;
using UnityEngine;

namespace Dustline.Combat
{
    // The Noise Maker on the ground: rings for a few seconds. Squads that hear it leave their post and come to look, like for
    // any noise; whoever is already fighting does not care.
    public sealed class NoiseDecoy : MonoBehaviour
    {
        const float Every = 1f;

        float until, next, radius;
        Transform body;

        public static NoiseDecoy Create(Vector3 ground, GrenadeDefinition definition)
        {
            var go = new GameObject("Noise Decoy");
            go.transform.position = ground;
            var decoy = go.AddComponent<NoiseDecoy>();
            decoy.until = Time.time + definition.EffectSeconds;
            decoy.radius = definition.NoiseRadius;
            decoy.body = Grenade.ModelOf(definition, go.transform);
            return decoy;
        }

        void Update()
        {
            if (Time.time >= until)
            {
                CombatFx.SmokePuff(transform.position + Vector3.up * 0.2f, 0.5f);
                Destroy(gameObject);
                return;
            }

            // it hops about while it rings
            if (body != null)
                body.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * 21f)) * 0.07f, 0f);
            if (Time.time < next)
                return;
            next = Time.time + Every;
            NoiseBus.Emit(transform.position, radius);
            CombatFx.NoiseRing(transform.position, 2.2f);
            Dustline.Audio.Sfx.Play("decoy_ring", transform.position);
        }
    }
}
