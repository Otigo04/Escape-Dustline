using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // The alarm of a raider camp. As soon as a guard fights the player somebody starts it up: the lamp blinks faster and
    // faster, then it rings and calls squads that are on the map already, one after the other (RaiderCalls). Shoot the siren
    // to pieces or finish the guards before, and nobody comes. It rings once.
    [RequireComponent(typeof(Health))]
    public sealed class CampAlarm : MonoBehaviour
    {
        public const float MaxHealth = 45f;
        // between two squads that answer
        public const float NextSquad = 14f;
        const float CheckEvery = 0.2f;

        static readonly Color Red = new Color(1f, 0.2f, 0.12f);

        Health health;
        readonly System.Collections.Generic.List<SquadBrain> guards = new System.Collections.Generic.List<SquadBrain>();
        bool fort;
        DifficultyRules.Row rules;
        Transform lamp;
        float nextCheck, charge, nextBlink, nextCall;
        int calls;
        bool rung;

        public void Init(SquadBrain squad, DifficultyRules.Row row) => Init(new[] { squad }, row, false);

        // stronghold: everybody who lives there comes, and on harder maps the others too
        public void Init(System.Collections.Generic.IEnumerable<SquadBrain> squads, DifficultyRules.Row row, bool stronghold)
        {
            guards.AddRange(squads);
            fort = stronghold;
            rules = row;
            health = GetComponent<Health>();
            health.Configure(Team.Enemy, MaxHealth);
            health.Died += OnBroken;
            lamp = EnemyAccents.Part(transform, "Lamp", PrimitiveType.Sphere, new Vector3(0f, 2.62f, 0f), Vector3.one * 0.26f, Red, glow: true);
            lamp.gameObject.SetActive(false);
            // as the Dynamo's fuse boxes: whoever hits it sees that it can be broken
            gameObject.AddComponent<EnemyHealthBar>();
            gameObject.AddComponent<HitFlash>();
        }

        void OnDestroy()
        {
            if (health != null)
                health.Died -= OnBroken;
        }

        // How long the lamp stays on or off, by how far it is.
        public static float Blink(float done) => Mathf.Lerp(0.45f, 0.1f, done);

        void Update()
        {
            if (rules == null || health.IsDead || Time.time < nextCheck)
                return;
            nextCheck = Time.time + CheckEvery;
            RangedEnemy fighter = Fighter(out bool alive);

            if (rung)
            {
                Ring(fighter);
                return;
            }
            if (fighter != null)
            {
                if (charge <= 0f)
                {
                    AbilityFx.Shout(fighter, "SOUND THE ALARM!", Red);
                    Audio.Sfx.Play("shift_siren", transform.position, 0.45f, 0.8f);
                }
                charge += CheckEvery;
            }
            // nobody left to start it, or nobody to call for: it runs down
            else
                charge = alive ? Mathf.Max(0f, charge - CheckEvery * 0.5f) : 0f;

            float done = charge / rules.AlarmSeconds;
            if (charge <= 0f)
                lamp.gameObject.SetActive(false);
            else if (Time.time >= nextBlink)
            {
                nextBlink = Time.time + Blink(done);
                lamp.gameObject.SetActive(!lamp.gameObject.activeSelf);
            }
            if (done < 1f)
                return;

            rung = true;
            calls = rules.AlarmSquads;
            nextCall = Time.time;
            lamp.gameObject.SetActive(true);
            Audio.Sfx.Play("quarry_siren", transform.position, 0.8f, 1.1f);
            if (!fort || fighter == null)
                return;
            foreach (SquadBrain squad in guards)
                if (squad != null)
                    squad.SendTo(fighter.Target.transform.position);
            RaidEscalation.Announce("STRONGHOLD ALARM! THEY ALL KNOW YOU ARE HERE");
        }

        void Ring(RangedEnemy fighter)
        {
            if (calls <= 0 || fighter == null || Time.time < nextCall)
                return;
            bool first = calls == rules.AlarmSquads;
            calls--;
            nextCall = Time.time + NextSquad;
            int come = RaiderCalls.Call(transform.position, fighter.Target.transform.position, rules.AlarmReach, 1, fighter.Faction);
            if (first && !fort)
                RaidEscalation.Announce(come > 0 ? "CAMP ALARM! HELP IS ON THE WAY" : "CAMP ALARM! NOBODY ANSWERS");
            if (come == 0)
                calls = 0;
        }

        // A guard who fights the player right now.
        RangedEnemy Fighter(out bool alive)
        {
            alive = false;
            for (int s = 0; s < guards.Count; s++)
            {
                if (guards[s] == null)
                    continue;
                for (int i = 0; i < guards[s].Members.Count; i++)
                {
                    RangedEnemy guard = guards[s].Members[i];
                    if (guard == null || guard.Health == null || guard.Health.IsDead)
                        continue;
                    alive = true;
                    if (guard.IsEngaged && guard.TargetIsPlayer && guard.Target != null)
                        return guard;
                }
            }
            return null;
        }

        void OnBroken(Health source)
        {
            lamp.gameObject.SetActive(false);
            CombatFx.Shatter(transform.position + Vector3.up * 1.6f, DestructibleKind.Wood, new Color(0.79f, 0.6f, 0.18f), 0.8f);
            foreach (Collider part in GetComponentsInChildren<Collider>())
                part.enabled = false;
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
                part.enabled = false;
            if (TryGetComponent(out UnityEngine.AI.NavMeshObstacle hole))
                hole.enabled = false;
        }
    }
}
