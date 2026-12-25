using System;
using System.Collections.Generic;

namespace Dustline.Quests
{
    // The short English lines for quests: objectives, rewards. Shared by the trader window, the HUD tracker and the raid result.
    public static class QuestText
    {
        public static string Objective(QuestObjective o, QuestPack pack, Func<string, string> itemName)
        {
            if (!string.IsNullOrEmpty(o.text))
                return o.text;

            string item = itemName != null ? itemName(o.item) : o.item;
            string place = PlaceName(pack, o.place);
            string at = place != null ? " at " + place : "";
            string on = Maps(o.maps);
            string cond = Conditions(o.cond, itemName);
            string also = cond.Length > 0 ? "," + cond : "";
            int n = o.count;
            switch (o.kind)
            {
                case QuestKinds.Kill: return $"Defeat {Target(o.target, n)}{at}{on}{cond}";
                case QuestKinds.Boss: return $"Defeat {Boss(o.target)}{cond}";
                case QuestKinds.Extract: return (n == 1 ? $"Extract{on}" : $"Extract {n} times{on}") + at + cond;
                case QuestKinds.Search: return $"Search {Container(o.container, n)}{at}{on}{cond}";
                case QuestKinds.Fetch: return $"Find {item}{FetchAt(pack, o)} and extract{on}";
                case QuestKinds.HandIn: return $"Hand in {item}";
                case QuestKinds.Deliver: return $"Bring {item} to the {QuestKinds.GiverName(o.to)}";
                case QuestKinds.Visit when o.ByHand:
                    return $"{QuestActions.Of(o).Button} {(string.IsNullOrEmpty(o.thing) ? place : o.thing + at)}{cond}, extract";
                case QuestKinds.Visit: return (o.hold > 0 ? $"Hold {place} for {o.hold:0} s" : $"Reach {place}") + cond + ", extract";
                case QuestKinds.Place: return $"{QuestActions.Of(o).Button} {item}{at}";
                case QuestKinds.Streak: return $"Extract {n} raids in a row{on}" + (o.min_kills > 0 ? $", {o.min_kills}+ kills{at} each" : "") + also;
                case QuestKinds.Raids: return $"Extract {n} raids{on} with {o.min_kills}+ {KillGroup(o.target)}{at}{also}";
                case QuestKinds.Heal: return $"Heal {n} times in raids";
                case QuestKinds.Use: return n == 1 ? $"Use {item} in a raid" : $"Use {item} {n} times in raids";
                case QuestKinds.State: return State(o.item, n);
                default: return o.kind;
            }
        }

        static string KillGroup(string target)
        {
            switch (target)
            {
                case "raider": return "raiders down each";
                case "scavenger": return "scavengers down each";
                case "elite": return "veterans or champions down each";
                default: return "kills each";
            }
        }

        static string Target(string target, int n)
        {
            string s = n == 1 ? "" : "s";
            switch (target)
            {
                case "raider": return $"{n} raider{s}";
                case "scavenger": return $"{n} scavenger{s}";
                case "elite": return $"{n} veteran{s} or champion{s}";
                default: return n == 1 ? "1 enemy" : $"{n} enemies";
            }
        }

        public static string Boss(string id)
        {
            switch (id)
            {
                case "scrap_warlord": return "the Scrap Warlord";
                case "block_captain": return "the Block Captain";
                case "the_foreman": return "The Foreman";
                case "the_dynamo": return "The Dynamo";
                case "the_compactor": return "The Compactor";
                case "the_reaper": return "The Reaper";
                case "the_switchman": return "The Switchman";
                case "the_poacher": return "The Poacher";
                case "the_powderman": return "The Powderman";
                case "the_bullnuss": return "The Bullnuss";
                case "the_lampman": return "The Lampman";
                case "paulingo": return "Paulingo";
                case "the_dschungelmungel": return "The Dschungelmungel";
                default: return "a boss";
            }
        }

        static string Container(string kind, int n)
        {
            string s = n == 1 ? "" : "s";
            if (kind == "body")
                return n == 1 ? "1 body" : $"{n} bodies";
            if (string.IsNullOrEmpty(kind))
                return $"{n} container{s}";
            // WeaponCase -> weapon case
            var words = new System.Text.StringBuilder();
            foreach (char c in kind)
            {
                if (char.IsUpper(c) && words.Length > 0)
                    words.Append(' ');
                words.Append(char.ToLowerInvariant(c));
            }
            return $"{n} {words}{(n == 1 ? "" : (words.ToString().EndsWith("x") ? "es" : "s"))}";
        }

        static string State(string what, int n)
        {
            switch (what)
            {
                case "tutorial": return "Survive the first raid";
                case "camp": return "Finish the tour of the camp";
                case "built": return $"Build {n} traders";
                case "rank2": return $"Reach rank 2 with {n} traders";
                default: return what;
            }
        }

        static string Maps(List<string> maps)
        {
            if (maps == null || maps.Count == 0)
                return "";
            var names = new List<string>();
            foreach (string m in maps)
                names.Add(MapName(m));
            return " in " + string.Join(" or ", names);
        }

        public static string MapName(string id)
        {
            switch (id)
            {
                case "valeria": return "Valeria";
                case "suburbs": return "the Suburbs";
                case "industrial": return "the Industrial Zone";
                case "fields": return "the Harvest Fields";
                case "depot": return "the Rail Depot";
                default: return System.Array.Find(Raid.RaidMaps.All, m => m.Id == id)?.Name ?? id;
            }
        }

        static string Conditions(List<string> cond, Func<string, string> itemName)
        {
            if (cond == null || cond.Count == 0)
                return "";
            var parts = new List<string>();
            var worn = new List<string>();
            foreach (string c in cond)
            {
                if (c == "night") parts.Add("at night");
                else if (c == "day") parts.Add("by day");
                else if (c == "pistol") parts.Add("with a pistol");
                else if (c == "rifle") parts.Add("with a rifle");
                else if (c == QuestKinds.InWheat) parts.Add("hidden in the crop");
                else if (c == QuestKinds.Storm) parts.Add("during the dust storm");
                else if (c == QuestKinds.RingStands) parts.Add("before his wheat ring is gone");
                else if (c == QuestKinds.OnTrain) parts.Add("while riding a moving train");
                else if (c == QuestKinds.The415) parts.Add("on the 4:15");
                else if (c == QuestKinds.OnSled) parts.Add("while riding the sled");
                else if (c == QuestKinds.LastGondola) parts.Add("with the gondola");
                else if (c == QuestKinds.OnRopeway) parts.Add("while riding the ropeway");
                else if (QuestKinds.BlastsOf(c) > 0) parts.Add(QuestKinds.BlastsOf(c) == 1 ? "with a way blasted open" : $"with {QuestKinds.BlastsOf(c)} ways blasted open");
                else if (c == QuestKinds.OnRoof) parts.Add("from a roof");
                else if (c == QuestKinds.BellRings) parts.Add("while the clock strikes");
                else if (c == QuestKinds.RodeTram) parts.Add("after a ride on the last tram");
                else if (QuestKinds.BellsOf(c) > 0) parts.Add(QuestKinds.BellsOf(c) == 1 ? "after the clock has struck" : $"after {QuestKinds.BellsOf(c)} strokes of the clock");
                else if (c == QuestKinds.Visa) parts.Add("with a stamped visa");
                else if (c == QuestKinds.RodeBelt) parts.Add("after a ride on the luggage belt");
                else if (c == QuestKinds.Alarm) parts.Add("after an alarm");
                else if (c == QuestKinds.NoAlarm) parts.Add("without an alarm");
                else if (c == QuestKinds.CrossedLine) parts.Add("after crossing the white line");
                else if (c == QuestKinds.WallGun) parts.Add("with a heavy gun on the wall");
                else if (c == QuestKinds.OnBoat) parts.Add("from a boat");
                else if (c == QuestKinds.Harpoon) parts.Add("with a harpoon gun");
                else if (c == QuestKinds.Drowned) parts.Add("by washing them into the harbor");
                else if (c == QuestKinds.FishNet) parts.Add("with a net full of fish");
                else if (c == QuestKinds.TankBurst) parts.Add("after breaking the great tank");
                else if (c == QuestKinds.LampLit) parts.Add("with the lighthouse lit");
                else if (QuestKinds.LandingOf(c) != null) parts.Add("after landing the boat at " + Landing(QuestKinds.LandingOf(c)));
                else if (c == "energy") parts.Add("with an energy weapon");
                else if (c.StartsWith("weapon:", StringComparison.Ordinal)) parts.Add("with the " + Name(c.Substring(7), itemName));
                else if (c.StartsWith(QuestKinds.Buff, StringComparison.Ordinal)) parts.Add("on " + Name(QuestKinds.ConditionItem(c), itemName));
                else if (c.StartsWith(QuestKinds.Wear, StringComparison.Ordinal)) worn.Add(Name(QuestKinds.ConditionItem(c), itemName));
                else if (c.StartsWith("dist:", StringComparison.Ordinal)) parts.Add($"from {c.Substring(5)}+ m");
            }
            if (worn.Count > 0)
                parts.Add("wearing " + string.Join(" + ", worn));
            return parts.Count > 0 ? " " + string.Join(", ", parts) : "";
        }

        // The landings of Rust Harbor (HarborPlan.Landings).
        public static string Landing(string id)
        {
            switch (id)
            {
                case "market": return "the fish market";
                case "steps": return "the harbor steps";
                case "mole": return "the lighthouse mole";
                case "beach": return "Cutters' Beach";
                case "south": return "the south quay";
                case "barge": return "The Lucky Herring";
                default: return id;
            }
        }

        static string Name(string id, Func<string, string> itemName) => itemName != null ? itemName(id) : Pretty(id);

        static string Pretty(string id)
        {
            string[] words = id.Split('_');
            for (int i = 0; i < words.Length; i++)
                if (words[i].Length > 0)
                    words[i] = char.ToUpperInvariant(words[i][0]) + words[i].Substring(1);
            return string.Join("-", words);
        }

        // where a quest item lies: the place when there is one, so the player knows where to go (the map marks it too)
        static string FetchAt(QuestPack pack, QuestObjective o)
        {
            if (o.places == null || o.places.Count != 1)
                return "";
            string place = PlaceName(pack, o.places[0]);
            return place != null ? " at " + place : "";
        }

        static string PlaceName(QuestPack pack, string placeId)
        {
            if (string.IsNullOrEmpty(placeId))
                return null;
            QuestPlace place = pack?.Place(placeId);
            return place != null && !string.IsNullOrEmpty(place.name) ? place.name : placeId;
        }

        // What the wardrobe calls it.
        public static string CosmeticName(string id)
        {
            var catalog = UnityEngine.Resources.Load<Profile.CosmeticCatalog>("CosmeticCatalog");
            return catalog != null && catalog.TryGet(id, out Profile.CosmeticDefinition cosmetic) ? cosmetic.DisplayName : id;
        }

        // "+900 XP  180 coins  3 crystals  Blueprint: Molotov"
        public static string Reward(QuestReward r, Func<string, string> itemName)
        {
            var parts = new List<string>();
            if (r.Xp > 0) parts.Add($"+{Save.GameSession.Current?.XpGain(r.Xp) ?? r.Xp} XP");
            if (r.coins > 0) parts.Add($"{r.coins} coins");
            if (r.crystals > 0) parts.Add($"{r.crystals} {(r.crystals == 1 ? "crystal" : "crystals")}");
            foreach (QuestItemCount item in r.items)
                parts.Add((item.count > 1 ? item.count + "x " : "") + (itemName != null ? itemName(item.item) : item.item));
            if (!string.IsNullOrEmpty(r.title)) parts.Add($"title \"{r.title}\"");
            if (!string.IsNullOrEmpty(r.cosmetic)) parts.Add(CosmeticName(r.cosmetic));
            foreach (QuestDeal deal in r.deals)
                parts.Add($"early deal: {(itemName != null ? itemName(deal.item) : deal.item)}");
            return string.Join("  ", parts);
        }
    }
}
