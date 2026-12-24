using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Enemies;
using Dustline.World;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // The people at home (IndoorPlan): finds places in the houses of this raid and puts them there.
    public sealed partial class RaiderCamps
    {
        // Returns how many were added. room: how many the map can still take; those beyond it do not count for DifficultyRules.Most.
        int PlaceIndoors(int room)
        {
            int inside = 0;
            var taken = new List<Vector3>();
            var homes = new HashSet<Houses.House>();
            foreach (RangedEnemy enemy in FindObjectsByType<RangedEnemy>())
            {
                Vector3 at = enemy.transform.position;
                Houses.House home = houses.Find(h => h.Contains(at));
                if (home != null)
                {
                    inside++;
                    if (homes.Add(home))
                        taken.Add(home.Centre);
                }
                else if (easy)
                    taken.Add(at);
            }
            if (fort != null && homes.Add(fort))
                taken.Add(fort.Centre);

            int open = houses.FindAll(h => !Houses.IsLocked(h.Centre)).Count;
            int wanted = IndoorPlan.Homes(rules, easy, level, open), most = IndoorPlan.Most(rules, easy, level, inside), counted = IndoorPlan.Counted(rules, easy, inside, room);
            int came = 0;
            float fromStart = easy ? IndoorPlan.EasyFromStart : IndoorPlan.FromStart, apart = easy ? IndoorPlan.EasyApart : IndoorPlan.Apart;
            var used = new int[System.Enum.GetValues(typeof(HouseScene)).Length];
            foreach (Houses.House house in CampPlan.Shuffled(houses, random))
            {
                // a map with few houses still gets its men
                if (came >= most || homes.Count >= wanted && came >= counted)
                    break;
                if (homes.Contains(house) || ArrivalPlan.Flat(house.Centre, start) < fromStart || house.Away(start) < fromStart - 8f || !ArrivalPlan.ClearOf(house.Centre, taken, apart))
                    continue;
                List<Vector2> doors = Houses.Openings(house);
                List<Houses.Spot> spots = Houses.Spots(house, doors, random);
                spots.RemoveAll(s => ArrivalPlan.Dangerous(map.Id, s.At, s.At));
                if (spots.Count == 0)
                    continue;
                HouseScene scene = IndoorPlan.Pick(house.Area, most - came, easy, level, map.Difficulty, used, random);
                int men = Settle(house, scene, spots, doors);
                // no room for that: a man on his own nearly always fits
                if (men == 0 && scene != HouseScene.Looter)
                    men = Settle(house, scene = HouseScene.Looter, spots, doors);
                if (men == 0)
                    continue;
                used[(int)scene]++;
                came += men;
                homes.Add(house);
                taken.Add(house.Centre);
            }
            indoorsBefore = inside;
            homesNow = homes.Count;
            extra = Mathf.Max(0, came - counted);
            alive -= extra;
            return came;
        }

        int Settle(Houses.House house, HouseScene scene, List<Houses.Spot> spots, List<Vector2> doors)
        {
            if (!Pick(house, scene, spots, doors, out List<Houses.Spot> places) || !Houses.Reaches(start, places[0].At))
                return 0;
            List<string> kinds = IndoorPlan.Who(scene, easy, rules, random);
            var squad = new List<RangedEnemy>();
            for (int i = 0; i < places.Count; i++)
            {
                RestPose pose = IndoorPlan.Pose(scene, i);
                Vector3 look = places[i].Out;
                if (places.Count == 2)
                    look = places[1 - i].At - places[i].At;
                else if (scene == HouseScene.Squad)
                    look = i == 0 ? places[0].Out : places[0].At - places[i].At;
                look.y = 0f;
                Quaternion turn = Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward);
                RangedEnemy man = Make(kinds[i], places[i].At, turn, " (House)");
                if (man == null)
                    continue;
                man.AtHome = true;
                squad.Add(man);
                EnemyRest rest = EnemyRest.Settle(man, pose, (easy ? IndoorPlan.EasyPatience : 0f) + (scene == HouseScene.Hider ? IndoorPlan.HiderPatience : 0f));
                if (scene == HouseScene.Talk)
                    rest.Attention = IndoorPlan.TalkAttention;
                else if (scene == HouseScene.Hider)
                    rest.Unaware = () => player != null && !house.Contains(player.position);
                int floor = places[i].Floor;
                if (pose == RestPose.Sleep)
                    Thing(FortPlanner.Bedroll, places[i].At, turn * Quaternion.Euler(0f, 180f, 0f), house.Root, floor);
                else if (pose == RestPose.Cards || pose == RestPose.Sit)
                    Thing(FortPlanner.Seat, places[i].At - turn * Vector3.forward * 0.1f, turn, house.Root, floor);
                if (scene == HouseScene.Meal)
                    Thing(Table, places[i].At + turn * Vector3.forward * TableAt, turn, house.Root, floor);
            }
            if (squad.Count == 0)
                return 0;
            if (scene == HouseScene.Cards)
                Thing(FortPlanner.Cards, (places[0].At + places[1].At) * 0.5f, Quaternion.Euler(0f, house.Yaw, 0f), house.Root, places[0].Floor);
            // two who are no friends are two squads
            if (scene == HouseScene.Rivals)
                foreach (RangedEnemy man in squad)
                    AtHome(scene, man.transform.position, new List<RangedEnemy> { man });
            else
                AtHome(scene, places[0].At, squad);
            return squad.Count;
        }

        void AtHome(HouseScene scene, Vector3 at, List<RangedEnemy> men)
        {
            SquadBrain brain = Squad("Squad House " + scene, at, SquadRoutine.Guard, null, men);
            brain.Hearing = IndoorPlan.Hearing(scene);
            brain.Stays = true;
        }

        const string Table = "Camp_Table";
        // from the middle of the man to that of the table he sits at, half as wide as the table, and the free ground behind it
        const float TableAt = 0.95f, TableHalf = 0.75f, BehindTable = 1.9f;

        // The places for a scene: cupboards and windows are on the wall, a bed and a game need room.
        bool Pick(Houses.House house, HouseScene scene, List<Houses.Spot> spots, List<Vector2> doors, out List<Houses.Spot> places)
        {
            places = new List<Houses.Spot>();
            foreach (Houses.Spot spot in spots)
            {
                if (IndoorPlan.GroundOnly(scene) && spot.Floor > 0 || Houses.InPassage(house, spot.At))
                    continue;
                switch (scene)
                {
                    case HouseScene.Looter:
                    case HouseScene.Window:
                        if (spot.Wall > 1.6f || scene == HouseScene.Window && !SeesOut(spot))
                            continue;
                        break;
                    case HouseScene.Sleeper:
                        // lies with the head to the wall
                        if (!Free(house, spot, spot.Local + Turned(house, -spot.Out) * 0.75f) || !Free(house, spot, spot.Local + Turned(house, spot.Out) * 0.5f))
                            continue;
                        places.Add(new Houses.Spot(spot.At, spot.Local, spot.Floor, spot.Wall, -spot.Out));
                        return true;
                    case HouseScene.Cards:
                        foreach (Vector2 way in new[] { Vector2.right, Vector2.up })
                            if (Beside(house, spot, way * 1.5f, out Houses.Spot across) && Free(house, spot, spot.Local + way * 0.75f)
                                && Free(house, spot, spot.Local + way * 0.75f + new Vector2(way.y, way.x)) && Free(house, spot, spot.Local + way * 0.75f - new Vector2(way.y, way.x)))
                            {
                                places.Add(spot);
                                places.Add(across);
                                return true;
                            }
                        continue;
                    case HouseScene.Meal:
                        foreach (Vector2 way in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
                        {
                            Vector2 table = spot.Local + way * TableAt, side = new Vector2(way.y, way.x) * TableHalf;
                            if (!Free(house, spot, table) || !Free(house, spot, table + side) || !Free(house, spot, table - side) || !Free(house, spot, spot.Local + way * BehindTable))
                                continue;
                            places.Add(new Houses.Spot(spot.At, spot.Local, spot.Floor, spot.Wall, Quaternion.Euler(0f, house.Yaw, 0f) * new Vector3(way.x, 0f, way.y)));
                            return true;
                        }
                        continue;
                    case HouseScene.Talk:
                        foreach (Vector2 way in new[] { Vector2.right, Vector2.up })
                            if (Beside(house, spot, way * 1.4f, out Houses.Spot friend))
                            {
                                places.Add(spot);
                                places.Add(friend);
                                return true;
                            }
                        continue;
                    case HouseScene.Hider:
                        // his back to the wall, and something between him and every way in
                        if (spot.Wall > 1.6f || SeenFromDoor(house, spot, doors))
                            continue;
                        places.Add(new Houses.Spot(spot.At, spot.Local, spot.Floor, spot.Wall, -spot.Out));
                        return true;
                    case HouseScene.Rivals:
                        foreach (Houses.Spot other in spots)
                            if (other.Floor == spot.Floor && ArrivalPlan.Flat(other.At, spot.At) is float away && away > 3f && away < 7f && !Houses.InPassage(house, other.At)
                                && !Physics.Linecast(spot.At + Vector3.up * 1.2f, other.At + Vector3.up * 1.2f, ~0, QueryTriggerInteraction.Ignore))
                            {
                                places.Add(spot);
                                places.Add(other);
                                return true;
                            }
                        continue;
                    case HouseScene.Squad:
                        places.Clear();
                        places.Add(spot);
                        foreach (Houses.Spot other in spots)
                            if (places.Count < 3 && other.Floor == 0 && ArrivalPlan.Flat(other.At, spot.At) < 6f && !Houses.InPassage(house, other.At) && !places.Exists(p => ArrivalPlan.Flat(p.At, other.At) < 1.6f))
                                places.Add(other);
                        if (places.Count == 3)
                            return true;
                        places.Clear();
                        continue;
                }
                places.Add(spot);
                return true;
            }
            // no window with a view: any place at a wall
            if (scene == HouseScene.Window)
                return Pick(house, HouseScene.Looter, spots, doors, out places);
            return false;
        }

        static Vector2 Turned(Houses.House house, Vector3 way)
        {
            Vector3 local = Quaternion.Euler(0f, -house.Yaw, 0f) * way;
            return new Vector2(local.x, local.z);
        }

        static bool Free(Houses.House house, in Houses.Spot from, Vector2 local) => Houses.Ground(house, local, from.Floor, out Vector3 at) && Houses.IsClear(at);

        static bool Beside(Houses.House house, in Houses.Spot from, Vector2 way, out Houses.Spot spot)
        {
            Vector2 local = from.Local + way;
            spot = default;
            if (!Houses.Ground(house, local, from.Floor, out Vector3 at) || !Houses.IsClear(at) || Houses.IsLocked(at) || Houses.InPassage(house, at)
                || NavMesh.Raycast(from.At, at, out NavMeshHit _, NavMesh.AllAreas))
                return false;
            spot = new Houses.Spot(at, local, from.Floor, from.Wall, -from.Out);
            return true;
        }

        // From a doorway one looks straight at him. Upstairs nobody does.
        static bool SeenFromDoor(Houses.House house, in Houses.Spot spot, List<Vector2> doors)
        {
            if (spot.Floor > 0)
                return false;
            foreach (Vector2 door in doors)
            {
                Vector3 from = house.World(door);
                from.y = spot.At.y + 1.1f;
                if (!Physics.Linecast(from, spot.At + Vector3.up * 0.8f, ~0, QueryTriggerInteraction.Ignore))
                    return true;
            }
            return false;
        }

        // Is there an opening in the wall at the height of his eyes?
        static bool SeesOut(in Houses.Spot spot) => !Physics.Raycast(spot.At + Vector3.up * 1.45f, spot.Out, spot.Wall + 1.5f, ~0, QueryTriggerInteraction.Ignore);

        // A thing somebody brought along. Under the house, so it hides with the rest of the room; upstairs FloorTracker hides it.
        void Thing(string model, Vector3 at, Quaternion turn, Transform parent, int floor)
        {
            GameObject prefab = content != null ? content.Piece(model) : null;
            if (prefab == null)
                return;
            GameObject thing = Instantiate(prefab, at, turn, parent);
            if (floor > 0)
                FloorTracker.Keep(thing);
        }
    }
}
