using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Enemies
{
    // Enemies react to their dead. Whoever sees a fallen comrade goes there carefully and looks around, his squad comes along
    // and searches where the shot came from; afterwards they go back to their round and stay wary for a while (EnemyMind).
    // On every raid map and for every squad except a boss and his guards; how far they see and how long they search goes by the
    // difficulty (DifficultyRules): on Easy only the one who found him has a look. A squad in a fight notes the bodies it sees
    // and does not come back to them. Cheap: one squad after the other, all of them once a second, two rays a look at most.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class BodyWatch : MonoBehaviour
    {
        const float RoundSeconds = 1f;
        const int LinesPerLook = 2;
        const float EyeOverMiddle = 0.5f, BodyUnderMiddle = 0.5f;

        static readonly RaycastHit[] hits = new RaycastHit[16];
        static readonly BodyLedger.Line free = LineIsFree;

        static BodyWatch current;

        readonly BodyLedger ledger = new BodyLedger();
        DifficultyRules.Row rules;
        float nextLook;
        int next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Create(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Create(scene);

        static void Create(Scene scene)
        {
            RaidMap map = RaidMaps.ForScene(scene.name);
            if (map == null || Cheats.ArenaSession.Active || current != null || FindAnyObjectByType<RaidManager>() == null)
                return;
            var go = new GameObject("Body Watch");
            SceneManager.MoveGameObjectToScene(go, scene);
            current = go.AddComponent<BodyWatch>();
            current.rules = DifficultyRules.Of(map);
        }

        void OnDestroy()
        {
            if (current == this)
                current = null;
        }

        // Somebody fell (RangedEnemy). Where the shot came from is known when whoever fired it is still about.
        public static void Fell(RangedEnemy enemy)
        {
            if (current == null || enemy.Definition == null || enemy.Definition.Corpse == null)
                return;
            GameObject source = enemy.Health.LastDamage.Source;
            bool person = source != null && source != enemy.gameObject && source.TryGetComponent(out Health _);
            current.ledger.Add(enemy.transform.position, enemy.Faction, person ? source.transform.position : (Vector3?)null);
        }

        void Update()
        {
            IReadOnlyList<SquadBrain> squads = SquadBrain.All;
            if (ledger.Count == 0 || squads.Count == 0 || Time.time < nextLook)
                return;
            nextLook = Time.time + RoundSeconds / squads.Count;
            next = (next + 1) % squads.Count;
            Look(squads[next]);
        }

        void Look(SquadBrain squad)
        {
            IReadOnlyList<RangedEnemy> members = squad.Members;
            for (int i = 0; i < members.Count; i++)
                if (members[i] != null && members[i].Definition != null && members[i].Definition.Rank == EnemyRank.Boss)
                    return;

            int lines = LinesPerLook;
            for (int i = 0; i < members.Count && lines > 0; i++)
            {
                RangedEnemy member = members[i];
                if (member == null || member.Mind == null || member.Health.IsDead || member.Asleep || member.Rest != null && member.Rest.Resting && member.Rest.Pose == Characters.RestPose.Sleep)
                    continue;
                BodyLedger.Body body = ledger.Look(squad, member.Faction, member.transform.position, member.transform.forward, rules.BodySight, free, ref lines);
                if (body == null)
                    continue;
                if (member.Mind.CanInvestigate)
                    Send(squad, member, body);
                return;
            }
        }

        void Send(SquadBrain squad, RangedEnemy finder, BodyLedger.Body body)
        {
            IReadOnlyList<RangedEnemy> members = squad.Members;
            Barks.Say(finder, BarkKind.Body);
            for (int i = 0; i < members.Count; i++)
            {
                RangedEnemy member = members[i];
                if (member == null || member.Mind == null || member.Health.IsDead || member != finder && !rules.BodyWarnsSquad)
                    continue;
                member.Asleep = false;
                Vector3 at = member == finder ? body.At : OnFloor(body.At + SquadBrain.SpreadAround(i, members.Count), body.At);
                Vector3? further = rules.BodyWarnsSquad ? OnFloor(BodyRules.Further(body.At, body.ShotFrom, i, members.Count), body.At) : (Vector3?)null;
                member.Mind.Investigate(at, further, rules.BodySeconds, rules.WarySeconds);
            }
        }

        // the point on the walkable ground of the body's storey, else the body itself
        static Vector3 OnFloor(Vector3 point, Vector3 body) => Storeys.Sample(point, Storeys.FeetOf(body), 3f, out Vector3 floor) ? floor : body;

        // Walls, houses and cover hide a body, people do not.
        static bool LineIsFree(Vector3 eye, Vector3 body)
        {
            Vector3 from = eye + Vector3.up * EyeOverMiddle, delta = body + Vector3.down * BodyUnderMiddle - from;
            float length = delta.magnitude;
            if (length < 0.5f)
                return true;
            int count = Physics.RaycastNonAlloc(from, delta / length, hits, length - 0.4f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].collider.GetComponentInParent<Health>() == null)
                    return false;
            return true;
        }
    }
}
