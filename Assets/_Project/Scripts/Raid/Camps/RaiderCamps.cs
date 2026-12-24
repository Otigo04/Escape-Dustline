using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Puts the raiders on a map who do not belong to its own squads: a stronghold (Raid/Forts), people in the houses
    // (Raid/Indoors), camps with guards, a crate and an alarm, patrols on long rounds, and one more man here and there. How many of each says DifficultyRules, where says CampPlan; every raid rolls
    // again. All of them stand there before the raid starts, nobody is made while it runs. Beginners in
    // Valeria get no camps and patrols, but a few people at home, a quarrel to listen to, and from level 4 on a small stronghold.
    // Works on the loaded scene: after every Awake (squads, boss guards), before Start gives the squads their minds and
    // RaidManager counts everybody. So the enemies are only instantiated here, not registered (EnemyRoster.Spawn).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class RaiderCamps : MonoBehaviour
    {
        const float LevelWithin = 0.45f;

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
            if (map == null || Cheats.ArenaSession.Active || FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<RaiderCamps>() != null)
                return;
            var go = new GameObject("Raider Camps");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<RaiderCamps>().Place(map);
        }

        RaidMap map;
        DifficultyRules.Row rules;
        System.Random random;
        EnemyContent enemies;
        Vector3 start;
        bool easy;
        // extra: at home on top of what counts for DifficultyRules.Most
        int alive, level, indoorsBefore, homesNow, extra;
        Transform player;
        Material flame;
        RaiderCampContent content;
        List<Houses.House> houses;

        void Place(RaidMap raidMap)
        {
            map = raidMap;
            rules = DifficultyRules.Of(map);
            random = new System.Random(System.Environment.TickCount);
            enemies = EnemyContent.Load();
            var controller = FindAnyObjectByType<Player.PlayerController>();
            if (enemies == null || controller == null)
                return;
            player = controller.transform;
            start = player.position;
            easy = BeginnerValeria.ActiveIn(gameObject.scene.name);

            SquadBrain[] squads = FindObjectsByType<SquadBrain>();
            foreach (RangedEnemy enemy in FindObjectsByType<RangedEnemy>())
                if (enemy.Definition != null)
                    alive++;
            level = Save.GameSession.Current != null ? Save.GameSession.Current.Profile.Level : 1;
            content = RaiderCampContent.Load();
            houses = Houses.Find();
            Barks.Hushed = new HouseHush(houses, player).Hushed;
            Physics.SyncTransforms();

            float began = Time.realtimeSinceStartup;
            int before = alive;
            bool stronghold = PlaceFort(squads);
            int afterFort = alive;
            // the houses leave room for the camps
            int indoors = PlaceIndoors(rules.Most - alive - (easy ? 0 : Mathf.Max(0, rules.CampsMin - 1) * 3));
            int camps = 0, inCamps = alive;
            if (easy)
                PlaceQuarrels();
            else
            {
                camps = PlaceCamps(stronghold ? 1 : 0);
                inCamps = alive - inCamps;
                PlacePatrols();
                Strengthen(squads);
            }
            KeepAsleep();
            Debug.Log($"[Raider Camps] {map.Id} ({rules.Label}): {before} enemies of the map ({indoorsBefore} of them indoors), stronghold {(fort != null ? afterFort - before : 0)}, at home {indoors} ({homesNow} of {houses.Count} houses), {camps} camps with {(easy ? 0 : inCamps)}, in all {alive + extra}, {(Time.realtimeSinceStartup - began) * 1000f:0} ms");
        }

        // ----- camps -----

        // instead: a stronghold counts as one of them
        int PlaceCamps(int instead)
        {
            int wanted = random.Next(rules.CampsMin, rules.CampsMax + 1) - instead;
            if (content == null || wanted <= 0)
                return 0;

            var others = new List<Vector3>();
            if (fort != null)
                others.Add(fort.Centre);

            int placed = 0;
            foreach (CampPlan.Site site in CampPlan.Choose(CampPlan.Sites(map.Id), start, others, random))
            {
                // one patrol still has to fit
                if (placed >= wanted || placed > 0 && alive >= rules.Most - rules.PatrolSize - 1)
                    break;
                if (Free(site) && (fort == null || fort.Away(site.At) > FortPlanner.WallAt + 12f) && PlaceCamp(site))
                    placed++;
            }
            return placed;
        }

        // The map may have changed since the site was chosen: the ground must still be level and free all around.
        static bool Free(in CampPlan.Site site)
        {
            float radius = CampKits.Of(site.Size).Reach + 0.5f;
            for (int i = 0; i < 17; i++)
            {
                Vector3 point = site.At + (i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * (i > 8 ? radius : radius * 0.5f));
                if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 0.7f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - site.At.y) > LevelWithin
                    || ArrivalPlan.Flat(hit.position, point) > 0.35f)
                    return false;
            }
            return true;
        }

        bool PlaceCamp(in CampPlan.Site site)
        {
            CampKits.Kit kit = CampKits.Of(site.Size);
            GameObject prefab = content.Camp(site.Size);
            List<string> guards = CampPlan.Guards(site.Size, rules, random);
            if (prefab == null || guards.Count == 0)
                return false;

            Quaternion turn = Quaternion.Euler(0f, site.Yaw, 0f);
            Vector3 middle = site.At;
            Vector3 On(Vector2 at) => middle + turn * new Vector3(at.x, 0f, at.y);

            Transform camp = Instantiate(prefab, middle, turn, transform).transform;
            camp.name = "Camp " + site.Id;
            GameObject crate = content.Crate(site.Size);
            if (crate != null)
                Instantiate(crate, On(kit.Crate.At), turn * Quaternion.Euler(0f, kit.Crate.Yaw, 0f), camp);
            Fire(camp, On(kit.Fire));

            var squad = new List<RangedEnemy>();
            for (int i = 0; i < guards.Count && i < kit.Posts.Length && alive < rules.Most; i++)
            {
                Vector3 post = On(kit.Posts[i]);
                // looking outwards
                RangedEnemy guard = Make(guards[i], post, Quaternion.LookRotation(post - middle), " (Camp)");
                if (guard != null)
                    squad.Add(guard);
            }
            SquadBrain brain = Squad("Squad Camp " + site.Id, middle, SquadRoutine.Guard, null, squad);

            if (rules.AlarmSquads > 0 && content.siren != null)
            {
                GameObject siren = Instantiate(content.siren, On(kit.Siren.At), turn * Quaternion.Euler(0f, kit.Siren.Yaw, 0f), camp);
                siren.AddComponent<Combat.Health>();
                siren.AddComponent<CampAlarm>().Init(brain, rules);
            }
            return true;
        }

        void Fire(Transform camp, Vector3 at)
        {
            if (flame == null)
            {
                var particle = Resources.Load<Material>("Fx/CampParticle");
                if (particle != null)
                    flame = new Material(particle);
            }
            if (flame != null)
                AmbientParticles.Create(camp, "Camp Flames", at + Vector3.up * 0.15f, 12f, 0.6f, 0.9f, 0.35f, new Color(1f, 0.55f, 0.12f, 0.9f), new Vector3(0.35f, 0.05f, 0.35f), flame);
            if (!NightRaid.Active)
                return;
            var light = new GameObject("Camp Light").AddComponent<Light>();
            light.transform.SetParent(camp, false);
            light.transform.position = at + Vector3.up * 0.9f;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.6f, 0.25f);
            light.range = 7f;
            light.intensity = 2.4f;
            light.shadows = LightShadows.None;
        }

        void OnDestroy()
        {
            if (flame != null)
                Destroy(flame);
            foreach (Mesh mesh in merged)
                Destroy(mesh);
        }

        // ----- patrols -----

        void PlacePatrols()
        {
            int left = rules.Patrols;
            foreach (Vector3[] round in CampPlan.ChooseRounds(CampPlan.Rounds(map.Id), start, random))
            {
                if (left <= 0 || alive >= rules.Most)
                    break;
                int first = CampPlan.StartOf(round, start);
                var walk = new Vector3[round.Length];
                bool ground = true;
                for (int i = 0; i < round.Length; i++)
                {
                    ground &= NavMesh.SamplePosition(round[(first + i) % round.Length], out NavMeshHit hit, 1.5f, NavMesh.AllAreas);
                    walk[i] = hit.position;
                }
                if (!ground)
                    continue;

                left--;
                List<string> kinds = CampPlan.Patrol(rules, random);
                var squad = new List<RangedEnemy>();
                Quaternion look = Quaternion.LookRotation(Vector3.ProjectOnPlane(walk[1] - walk[0], Vector3.up));
                for (int i = 0; i < kinds.Count && alive < rules.Most; i++)
                {
                    Vector3 at = walk[0] + Vector3.right * ((i - (kinds.Count - 1) * 0.5f) * 1.4f);
                    RangedEnemy man = NavMesh.SamplePosition(at, out NavMeshHit hit, 1f, NavMesh.AllAreas) ? Make(kinds[i], hit.position, look, " (Patrol)") : null;
                    if (man != null)
                        squad.Add(man);
                }
                Squad("Squad Patrol " + left, walk[0], SquadRoutine.Patrol, walk, squad);
            }
        }

        // ----- one more man -----

        // A raider squad of one or two gets another man, beside the first one and only on ground that is part of the map: not on
        // trains and ships that carry their crew along.
        void Strengthen(SquadBrain[] squads)
        {
            foreach (SquadBrain squad in squads)
            {
                if (alive >= rules.Most)
                    return;
                if (squad == null || squad.Members.Count == 0 || squad.Members.Count >= EnemyRange.SquadMost || random.NextDouble() >= rules.ExtraMember)
                    continue;
                RangedEnemy first = squad.Members[0];
                bool raiders = true;
                foreach (RangedEnemy member in squad.Members)
                    raiders &= member != null && member.Definition != null && member.Definition.Rank == EnemyRank.Raider;
                if (!raiders || ArrivalPlan.Flat(first.transform.position, start) < EnemyRange.StartClear)
                    continue;
                Vector3 feet = first.transform.position + Vector3.down * (Storeys.CentreHeight * first.transform.lossyScale.y);
                if (!NavMesh.SamplePosition(feet, out NavMeshHit ground, 0.6f, NavMesh.AllAreas))
                    continue;
                Vector3 wish = ground.position + first.transform.right * 1.9f;
                // a straight way over to him, or he would stand behind a wall
                if (NavMesh.Raycast(ground.position, wish, out NavMeshHit _, NavMesh.AllAreas))
                {
                    wish = ground.position - first.transform.right * 1.9f;
                    if (NavMesh.Raycast(ground.position, wish, out NavMeshHit _, NavMesh.AllAreas))
                        continue;
                }
                if (!NavMesh.SamplePosition(wish, out NavMeshHit beside, 0.6f, NavMesh.AllAreas))
                    continue;
                RangedEnemy man = Make(CampPlan.Regular(rules, random), beside.position, first.transform.rotation, " (Extra)", tier: true);
                if (man != null)
                    squad.AddMember(man);
            }
        }

        // ----- shared -----

        // Not registered: RaidManager.Start finds him with everybody else.
        RangedEnemy Make(string kind, Vector3 floor, Quaternion look, string note, bool tier = false)
        {
            GameObject prefab = enemies.Prefab(kind);
            // before Dustline > Build Raider Specialists has run
            if (prefab == null)
                prefab = enemies.Prefab(EnemyRoster.Raider);
            if (prefab == null)
                return null;
            GameObject man = Instantiate(prefab, floor + Vector3.up * (Storeys.CentreHeight * prefab.transform.localScale.y), look);
            SceneManager.MoveGameObjectToScene(man, gameObject.scene);
            man.name = kind + note;
            var enemy = man.GetComponent<RangedEnemy>();
            if (tier)
                enemy.SetTier(EnemyTiers.Roll(rules.Danger + RaidThreat.Of(gameObject.scene.name).Elite, random));
            alive++;
            return enemy;
        }

        SquadBrain Squad(string title, Vector3 at, SquadRoutine routine, Vector3[] round, List<RangedEnemy> members)
        {
            var go = new GameObject(title);
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            go.AddComponent<RoamingSquad>();
            var brain = go.AddComponent<SquadBrain>();
            brain.Setup(routine, round, members.ToArray());
            if (!easy)
                SquadTiers.AssignSquad(brain, rules.Danger, false, random);
            return brain;
        }

        // More enemies than before: on the flat maps too everybody far away rests now (EnemySleep). In the Blackpine Forest the
        // patrols keep going, their footprints tell where they are.
        void KeepAsleep()
        {
            if (FindAnyObjectByType<EnemySleep>() == null)
                gameObject.AddComponent<EnemySleep>();
            if (map.Id != ForestPlan.MapId)
                return;
            foreach (SquadBrain squad in FindObjectsByType<SquadBrain>())
                if (squad.Routine == SquadRoutine.Patrol)
                    foreach (RangedEnemy member in squad.Members)
                        if (member != null)
                            member.StaysAwake = true;
        }
    }
}
