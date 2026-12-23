using Dustline.Characters;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // One splinter of the iron shells: flies straight, hurts the first one it meets, ends at anything solid. Used again.
    public sealed class BullnussSplinter : MonoBehaviour
    {
        const float Spin = 720f;
        static readonly Color Iron = new Color(0.3f, 0.31f, 0.33f);

        GameObject source;
        Faction side;
        Vector3 way;
        float damage, left;

        public bool Idle { get; private set; } = true;

        public static BullnussSplinter Create(GameObject look, float scale)
        {
            var go = new GameObject("Shell Splinter");
            go.transform.localScale = Vector3.one * (CharacterVisual.ModelScale * scale);
            if (look != null)
                foreach (Collider c in Instantiate(look, go.transform).GetComponentsInChildren<Collider>())
                    Destroy(c);
            else
                EnemyAccents.Part(go.transform, "Block", PrimitiveType.Cube, Vector3.zero, new Vector3(0.16f, 0.06f, 0.24f), Iron);
            go.SetActive(false);
            return go.AddComponent<BullnussSplinter>();
        }

        public void Launch(Vector3 from, Vector3 direction, float metres, float hurt, GameObject owner, Faction faction)
        {
            transform.SetPositionAndRotation(from, Quaternion.LookRotation(direction));
            way = direction;
            left = metres;
            damage = hurt;
            source = owner;
            side = faction;
            Idle = false;
            gameObject.SetActive(true);
        }

        public void Vanish()
        {
            Idle = true;
            gameObject.SetActive(false);
        }

        void Update()
        {
            float step = Mathf.Min(left, BullnussMath.SplinterSpeed * Time.deltaTime);
            Vector3 from = transform.position, to = from + way * step;
            for (int i = Health.Active.Count - 1; i >= 0; i--)
            {
                Health victim = Health.Active[i];
                if (victim.gameObject == source || BullnussMath.ToSegment(victim.transform.position, from, to) > BullnussMath.SplinterRadius + 0.35f)
                    continue;
                // the shove comes from where it flew; a roll lets it pass
                Vector3 behind = victim.transform.position - way;
                behind.y = from.y - 1f;
                if (!AbilityFx.Hurt(victim, behind, damage, source, side))
                    continue;
                CombatFx.Splinters(from, DestructibleKind.Wood, Iron);
                Vanish();
                return;
            }
            float free = AbilityFx.FreeWay(from, way, step, 0.12f);
            left -= step;
            if (free < step || left <= 0f)
            {
                CombatFx.Splinters(from + way * free, DestructibleKind.Wood, Iron);
                Vanish();
                return;
            }
            transform.position = to;
            transform.Rotate(Spin * Time.deltaTime, 0f, 0f, Space.Self);
        }
    }
}
