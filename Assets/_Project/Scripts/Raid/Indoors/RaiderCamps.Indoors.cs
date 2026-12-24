using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // The people at home (IndoorPlan): finds places in the houses of this raid and puts them there.
    public sealed partial class RaiderCamps
    {
        // walls and doors swallow this much of a noise; more for whoever sleeps
        const float HearsIndoors = 0.6f, HearsAsleep = 0.35f;

        // Returns how many were added. most: no more than this many.
        int PlaceIndoors(SquadBrain[] squads, int most)
        {
            int inside = 0;
            var taken = new List<Vector3>();
            foreach (RangedEnemy enemy in FindObjectsByType<RangedEnemy>())
            {
                Vector3 at = enemy.transform.position;
                Houses.House home = houses.Find(h => h.Contains(at));
                if (home != null)
                {
                    inside++;
                    taken.Add(home.Centre);
                }
                else if (easy)
                    taken.Add(at);
            }
            if (fort != null)
                taken.Add(fort.Centre);

            int wanted = easy ? Mathf.Min(IndoorPlan.EasyMen(level), most) : IndoorPlan.More(rules, inside, most);
            int left = wanted;
            float fromStart = easy ? IndoorPlan.EasyFromStart : IndoorPlan.FromStart, apart = easy ? IndoorPlan.EasyApart : IndoorPlan.Apart;
            var used = new int[System.Enum.GetValues(typeof(HouseScene)).Length];
            foreach (Houses.House house in CampPlan.Shuffled(houses, random))
            {
                if (left <= 0)
                    break;
                if (house == fort || ArrivalPlan.Flat(house.Centre, start) < fromStart || house.Away(start) < fromStart - 8f || !ArrivalPlan.ClearOf(house.Centre, taken, apart))
                    continue;
                List<Houses.Spot> spots = Houses.Spots(house, Houses.Openings(house), random);
                spots.RemoveAll(s => ArrivalPlan.Dangerous(map.Id, s.At, s.At));
                if (spots.Count == 0)
                    continue;
                HouseScene scene = IndoorPlan.Pick(house.Area, left, easy, map.Difficulty, used, random);
                int came = Settle(house, scene, spots);
                // no room for that: a man on his own nearly always fits
                if (came == 0 && IndoorPlan.Men(scene) > 1)
                    came = Settle(house, scene = HouseScene.Looter, spots);
                if (came == 0)
                    continue;
                used[(int)scene]++;
                left -= came;
                taken.Add(house.Centre);
            }
            indoorsBefore = inside;
            return wanted - left;
        }

        int Settle(Houses.House house, HouseScene scene, List<Houses.Spot> spots)
        {
            if (!Pick(house, scene, spots, out List<Houses.Spot> places) || !Houses.Reaches(start, places[0].At))
                return 0;
            List<string> kinds = IndoorPlan.Who(scene, easy, rules, random);
            var squad = new List<RangedEnemy>();
            for (int i = 0; i < places.Count; i++)
            {
                RestPose pose = IndoorPlan.Pose(scene, i);
                Vector3 look = places[i].Out;
                if (scene == HouseScene.Cards)
                    look = places[1 - i].At - places[i].At;
                else if (scene == HouseScene.Squad)
                    look = i == 0 ? places[0].Out : places[0].At - places[i].At;
                look.y = 0f;
                Quaternion turn = Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward);
                RangedEnemy man = Make(kinds[i], places[i].At, turn, " (House)");
                if (man == null)
                    continue;
                squad.Add(man);
                EnemyRest.Settle(man, pose, easy ? IndoorPlan.EasyPatience : 0f);
                if (pose == RestPose.Sleep)
                    Thing(FortPlanner.Bedroll, places[i].At, turn * Quaternion.Euler(0f, 180f, 0f), house.Root);
                else if (pose == RestPose.Cards || pose == RestPose.Sit)
                    Thing(FortPlanner.Seat, places[i].At - turn * Vector3.forward * 0.1f, turn, house.Root);
            }
            if (squad.Count == 0)
                return 0;
            if (scene == HouseScene.Cards)
                Thing(FortPlanner.Cards, (places[0].At + places[1].At) * 0.5f, Quaternion.Euler(0f, house.Yaw, 0f), house.Root);
            SquadBrain brain = Squad("Squad House " + scene, places[0].At, SquadRoutine.Guard, null, squad);
            brain.Hearing = scene == HouseScene.Sleeper ? HearsAsleep : HearsIndoors;
            brain.Stays = true;
            return squad.Count;
        }

        // The places for a scene: cupboards and windows are on the wall, a bed and a game need room.
        bool Pick(Houses.House house, HouseScene scene, List<Houses.Spot> spots, out List<Houses.Spot> places)
        {
            places = new List<Houses.Spot>();
            foreach (Houses.Spot spot in spots)
            {
                if (IndoorPlan.GroundOnly(scene) && spot.Floor > 0)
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
                    case HouseScene.Squad:
                        places.Clear();
                        places.Add(spot);
                        foreach (Houses.Spot other in spots)
                            if (places.Count < 3 && other.Floor == 0 && ArrivalPlan.Flat(other.At, spot.At) < 6f && !places.Exists(p => ArrivalPlan.Flat(p.At, other.At) < 1.6f))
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
                return Pick(house, HouseScene.Looter, spots, out places);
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
            if (!Houses.Ground(house, local, from.Floor, out Vector3 at) || !Houses.IsClear(at) || Houses.IsLocked(at))
                return false;
            spot = new Houses.Spot(at, local, from.Floor, from.Wall, -from.Out);
            return true;
        }

        // Is there an opening in the wall at the height of his eyes?
        static bool SeesOut(in Houses.Spot spot) => !Physics.Raycast(spot.At + Vector3.up * 1.45f, spot.Out, spot.Wall + 1.5f, ~0, QueryTriggerInteraction.Ignore);

        // A thing somebody brought along. Under the house, so it hides with the rest of the room.
        void Thing(string model, Vector3 at, Quaternion turn, Transform parent)
        {
            GameObject prefab = content != null ? content.Piece(model) : null;
            if (prefab != null)
                Instantiate(prefab, at, turn, parent);
        }
    }
}
