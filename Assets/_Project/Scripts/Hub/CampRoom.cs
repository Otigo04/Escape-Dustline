using System.Collections.Generic;
using Dustline.BaseBuilding;
using UnityEngine;

namespace Dustline.Hub
{
    // What a step in the build mode does to the camp's own things (CampDressingPlan), known before it is done: the player
    // never loses something without a word. The heart of a quarter refuses the step, loose things move aside. Pure logic.
    //
    // Only the build mode asks. BaseLayout does not know the rule, so a saved camp with a building on the fire place loads as
    // it is; it can be changed freely as long as nothing new disappears.
    public static class CampRoom
    {
        public struct Change
        {
            // the heart that would have to go: the step is not allowed
            public string Blocked;
            // things that move aside, and things without any free ground near them
            public int Moved, Gone;
            public string Name;

            public bool IsBlocked => Blocked != null;

            // For the player; null when nothing happens.
            public string Line
            {
                get
                {
                    if (IsBlocked)
                        return $"The {Blocked} needs this space";
                    if (Gone > 0)
                        return Gone == 1 ? $"No room for the {Name}, it is back once there is space" : $"No room for {Gone} things, they are back once there is space";
                    if (Moved > 0)
                        return Moved == 1 ? $"The {Name} moves aside" : $"{Moved} things move aside";
                    return null;
                }
            }
        }

        // An object at a new place: one that stands already (its uid), or a new one (a uid that is not on the plot).
        public static Change Of(BaseLayout layout, CampQuarterPlaces places, PlacedObject target) =>
            Compare(PlanOf(places, Taken(layout)), PlanOf(places, Taken(layout, target)));

        // A quarter at a new place.
        public static Change Of(BaseLayout layout, CampQuarterPlaces places, QuarterId id, Vector2Int anchor)
        {
            var moved = new CampQuarterPlaces(places.Width, places.Depth);
            List<SavedQuarter> saved = places.ToSave();
            string key = CampQuarters.Of(id).Key;
            saved.RemoveAll(q => q.id == key);
            saved.Add(new SavedQuarter { id = key, x = anchor.x, z = anchor.y });
            moved.Restore(saved);
            List<Rect> taken = Taken(layout);
            return Compare(PlanOf(places, taken), PlanOf(moved, taken));
        }

        // The ground everything on the plot needs, optionally with one object at another place or added.
        public static List<Rect> Taken(BaseLayout layout, PlacedObject target = null)
        {
            var taken = new List<Rect>();
            foreach (PlacedObject placed in layout.Objects)
                if (target == null || placed.uid != target.uid)
                    taken.Add(RoomFor(layout, placed));
            if (target != null)
                taken.Add(RoomFor(layout, target));
            return taken;
        }

        static Rect RoomFor(BaseLayout layout, PlacedObject placed) => CampDressingPlan.KeepClear(layout.GetBounds(placed), placed.rotation,
            HubPlaceInfo.ForBuilding(placed.definitionId) != HubPlace.None || placed.definitionId == "tent");

        static CampDressingPlan PlanOf(CampQuarterPlaces places, List<Rect> taken)
        {
            var plan = new CampDressingPlan(places);
            plan.Apply(taken);
            return plan;
        }

        static Change Compare(CampDressingPlan before, CampDressingPlan after)
        {
            var change = new Change();
            string moved = null, gone = null;
            for (int i = 0; i < after.Entries.Count; i++)
            {
                CampDressingPlan.Entry old = before.Entries[i], now = after.Entries[i];
                if (!old.Visible)
                    continue;
                string name = NameOf(now.Piece.Model);
                if (!now.Visible)
                {
                    if (CampDressingPlan.IsHeart(now.Piece))
                        change.Blocked ??= name;
                    change.Gone++;
                    gone ??= name;
                }
                else if (now.Shift != old.Shift && now.Shift != Vector2Int.zero)
                {
                    change.Moved++;
                    moved ??= name;
                }
            }
            change.Name = gone ?? moved;
            return change;
        }

        public static string NameOf(string model)
        {
            switch (model)
            {
                case "AmmoCrates": return "ammo crate stack";
                case "Bale": return "hay bale";
                case "Barrels": return "barrel stack";
                case "Brazier": return "coal fire";
                case "Cart": return "cart";
                case "Caravan": return "caravan";
                case "ChopBlock": return "chopping block";
                case "Couch": return "couch";
                case "DummyBlue":
                case "DummyRed": return "training dummy";
                case "Engine": return "engine";
                case "Fire":
                case "Lights": return "camp fire";
                case "GateBags": return "sandbag wall";
                case "GoodsTable": return "goods table";
                case "Infirmary": return "infirmary";
                case "Lamp": return "lamp";
                case "Laundry": return "washing line";
                case "MapTable": return "map table";
                case "Notice": return "notice board";
                case "Pump": return "water pump";
                case "Sacks": return "pile of sacks";
                case "SawHorse": return "saw horse";
                case "SeatLogA":
                case "SeatLogB": return "log seat";
                case "StoolA":
                case "StoolB": return "stool";
                case "Smithy": return "smithy";
                case "Stump": return "tree stump";
                case "Target": return "target";
                case "TarpStack": return "supply stack";
                case "Tires": return "tire stack";
                case "TrophyWall": return "trophy wall";
                case "Trough": return "water trough";
                case "Washtub": return "washtub";
                case "Watchtower": return "watchtower";
                case "WoodPile": return "wood pile";
                case "Workbench": return "workbench";
                case "WorkshopRoof": return "workshop";
                default: return "camp decoration";
            }
        }
    }
}
