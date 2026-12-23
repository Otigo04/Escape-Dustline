using Dustline.Audio;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // A piece of the clock tower that comes down during the stampede: a ring on the floor first, then the stone. Used again.
    public sealed class BullnussStone : MonoBehaviour
    {
        const float From = 16f, Falls = 0.7f;
        static readonly Color Stone = new Color(0.7f, 0.62f, 0.52f);

        GroundMark ring;
        Transform model;
        GameObject source;
        Faction side;
        Vector3 ground;
        float damage, start;

        public bool Idle { get; private set; } = true;

        public static BullnussStone Create(GameObject look, float scale)
        {
            var go = new GameObject("Falling Stone");
            var stone = go.AddComponent<BullnussStone>();
            stone.ring = GroundMark.Disc(AbilityFx.Danger);
            stone.model = new GameObject("Stone").transform;
            stone.model.SetParent(go.transform, false);
            stone.model.localScale = Vector3.one * (CharacterVisual.ModelScale * scale);
            if (look != null)
                foreach (Collider c in Instantiate(look, stone.model).GetComponentsInChildren<Collider>())
                    Destroy(c);
            else
                EnemyAccents.Part(stone.model, "Block", PrimitiveType.Cube, Vector3.zero, new Vector3(0.6f, 0.5f, 0.5f), Stone);
            go.SetActive(false);
            return stone;
        }

        public void Drop(Vector3 at, float hurt, GameObject owner, Faction faction)
        {
            ground = at;
            damage = hurt;
            source = owner;
            side = faction;
            start = Time.time;
            Idle = false;
            model.gameObject.SetActive(false);
            model.rotation = Random.rotation;
            gameObject.SetActive(true);
        }

        public void Vanish()
        {
            Idle = true;
            ring.Hide();
            gameObject.SetActive(false);
        }

        void Update()
        {
            float age = Time.time - start;
            ring.ShowDisc(ground, BullnussMath.StoneRadius, age / BullnussMath.StoneWarn);
            float fall = 1f - (BullnussMath.StoneWarn - age) / Falls;
            if (fall > 0f)
            {
                model.gameObject.SetActive(true);
                model.position = ground + Vector3.up * (From * (1f - fall * fall));
                model.Rotate(260f * Time.deltaTime, 140f * Time.deltaTime, 0f);
            }
            if (age < BullnussMath.StoneWarn)
                return;
            AbilityFx.HurtCircle(ground, BullnussMath.StoneRadius, damage, source, side);
            CombatFx.Shatter(ground, DestructibleKind.Sandbag, Stone, 1.6f);
            CombatFx.Shake(0.22f, 0.08f);
            Sfx.Play("rubble_fall", ground, 0.8f, 1.1f);
            Vanish();
        }

        void OnDestroy() => ring?.Destroy();
    }
}
