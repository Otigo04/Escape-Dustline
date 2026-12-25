using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dustline.Raid
{
    public enum SignalNews { Shots, Caught, OffAir, SpeakerDown, Studio }

    // What the voice of the mountain says and when. No scene: tested on its own.
    public sealed class SignalVoice
    {
        // it does not talk without a pause, and about shots only now and then
        public const float Pause = 6f, ShotsPause = 24f;
        // squads this near to the place go and look
        public const float Calls = 42f;
        // one hears it, and it hears, this far around a loudspeaker
        public const float Reach = 34f;

        readonly Dictionary<SignalNews, int> said = new Dictionary<SignalNews, int>();
        float free, shotsFree;

        // Null: not now.
        public string Say(SignalNews news, Vector3 at, float time)
        {
            // what the player did to a transmitter is always news
            bool urgent = news == SignalNews.OffAir || news == SignalNews.Studio;
            if (!urgent && time < free || news == SignalNews.Shots && time < shotsFree)
                return null;
            free = time + Pause;
            if (news == SignalNews.Shots)
                shotsFree = time + ShotsPause;
            said.TryGetValue(news, out int turn);
            said[news] = turn + 1;
            string[] lines = Lines(news);
            string words = string.Format(lines[turn % lines.Length], NameOf(at));
            return char.ToUpperInvariant(words[0]) + words.Substring(1);
        }

        public static string[] Lines(SignalNews news)
        {
            switch (news)
            {
                case SignalNews.Shots: return new[] { "Shots at {0}.", "It is getting loud at {0}.", "Someone is shooting at {0}. Go and see." };
                case SignalNews.Caught: return new[] { "There. At {0}.", "We can see you at {0}.", "A visitor at {0}. Say hello." };
                case SignalNews.OffAir: return new[] { "We have lost {0}.", "{0} is silent. Please stay tuned.", "{0} is off the air. I am still here." };
                case SignalNews.SpeakerDown: return new[] { "That was one of my voices.", "Do not touch the equipment.", "I have more of those." };
                default: return new[] { "The studio is open. Come up." };
            }
        }

        // The place somebody is at, or the nearest one on his level.
        public static string NameOf(Vector3 at)
        {
            var flat = new Vector2(at.x, at.z);
            int level = SignalPlan.LevelAt(at.x, at.z);
            return NameOf(SignalPlan.Places.Where(p => p.Level == level).OrderBy(p => Vector2.Distance(p.Center, flat) - p.Radius).First().Zone);
        }

        public static string NameOf(SignalZone zone)
        {
            switch (zone)
            {
                case SignalZone.PassRoad: return "the pass road";
                case SignalZone.PilgrimCamp: return "the camp";
                case SignalZone.ValleyStation: return "the valley station";
                case SignalZone.AntennaFarm: return "the antenna farm";
                case SignalZone.RadioMuseum: return "the museum";
                case SignalZone.TruckPark: return "the truck park";
                case SignalZone.WestDish: return "the west dish";
                case SignalZone.TapeArchive: return "the archive";
                case SignalZone.StaffVillage: return "the village";
                case SignalZone.RelayHall: return "the relay hall";
                case SignalZone.WeatherGarden: return "the weather garden";
                case SignalZone.BunkerDoor: return "the bunker";
                case SignalZone.ConcertHall: return "the concert hall";
                case SignalZone.MirrorLake: return "the lake";
                default: return "the studio";
            }
        }
    }

    // The three transmitters, each gives the mountain one of its abilities: searchlights, weather, jamming.
    public sealed class SignalTransmitters
    {
        readonly bool[] off = new bool[SignalPlan.Transmitters.Length];

        public int Off => off.Count(o => o);
        public bool StudioOpen => Off == off.Length;
        public bool Searchlights => !IsOff(SignalZone.WestDish);
        public bool Weather => !IsOff(SignalZone.WeatherGarden);
        public bool Jams => !IsOff(SignalZone.RelayHall);

        public bool IsOff(SignalZone zone) => off[Index(zone)];

        // True if it was still on the air.
        public bool Shut(SignalZone zone)
        {
            int i = Index(zone);
            if (off[i])
                return false;
            off[i] = true;
            return true;
        }

        public static int Index(SignalZone zone) => System.Array.IndexOf(SignalPlan.Transmitters, zone);

        // Which placed transmitter belongs to which place, and where one stands to shut it down: in front of its wheel.
        public static SignalLayout.Spot SpotOf(SignalZone zone)
        {
            Vector2 center = SignalPlan.Of(zone).Center;
            return SignalLayout.Props.Where(p => p.Piece == "Transmitter").OrderBy(p => Vector2.Distance(center, new Vector2(p.X, p.Z))).First();
        }

        public static Vector3 StandOf(SignalZone zone)
        {
            SignalLayout.Spot spot = SpotOf(zone);
            Vector3 at = spot.Position + Quaternion.Euler(0f, spot.Yaw, 0f) * Vector3.back * 2.3f;
            return SignalLayout.On(at.x, at.z);
        }
    }

    // Where the beams of the searchlights walk.
    public static class SignalBeams
    {
        public const float Radius = 2.6f, Speed = 3.2f, CaughtAfter = 0.9f;
        const float Far = 15f, Near = 5f;

        public static IEnumerable<SignalLayout.Spot> Lamps => SignalLayout.Props.Where(p => p.Piece == "Searchlight");

        // An arc before the lamp. The whole light stays on its level and out of the houses. Null: no room.
        public static Vector2[] Path(SignalLayout.Spot lamp)
        {
            var path = new List<Vector2>();
            for (float a = -75f; a <= 75f; a += 15f)
            {
                Vector3 way = Quaternion.Euler(0f, lamp.Yaw + 180f + a, 0f) * Vector3.forward;
                float reach = 0f;
                for (float d = Near; d <= Far && Open(new Vector2(lamp.X + way.x * d, lamp.Z + way.z * d), lamp.Position.y); d += 0.5f)
                    reach = d;
                if (reach > 0f)
                    path.Add(new Vector2(lamp.X + way.x * reach, lamp.Z + way.z * reach));
                else if (path.Count > 1)
                    break;
                else
                    path.Clear();
            }
            return path.Count > 1 ? path.ToArray() : null;
        }

        public static bool Open(Vector2 p, float ground)
        {
            for (int i = 0; i <= 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector2 q = i == 8 ? p : p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Radius;
                if (Mathf.Max(Mathf.Abs(q.x), Mathf.Abs(q.y)) > SignalPlan.Half || Mathf.Abs(SignalPlan.GroundAt(q.x, q.y) - ground) > 0.01f)
                    return false;
                foreach (SignalLayout.Building b in SignalLayout.Buildings)
                    if (b.Covers(0f).Contains(q))
                        return false;
            }
            return true;
        }
    }
}
