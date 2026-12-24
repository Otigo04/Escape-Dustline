using UnityEngine;

namespace Dustline.Raid
{
    public enum ValeriaEvent { ChapelBell, RunawayHay, StuckTrader, HenRun, PondFog }

    // What happens in a raid in Valeria, and where: two of the five (PlaceEventPlan). In the first raids only what helps or
    // does no harm: nobody is called together and nothing rolls down the road.
    public static class ValeriaEventPlan
    {
        public const string MapId = "valeria";

        static readonly int[] all = { 0, 1, 2, 3, 4 };
        static readonly int[] gentle = { (int)ValeriaEvent.StuckTrader, (int)ValeriaEvent.HenRun, (int)ValeriaEvent.PondFog };

        public static int[] KindsAt(int level) => level <= BeginnerValeria.LastFirstLevel ? gentle : all;

        public static PlannedPlaceEvent[] Roll(int seed, float duration, int level) => PlaceEventPlan.Roll(seed ^ 0x1E57, duration, KindsAt(level));

        public static string Banner(ValeriaEvent kind)
        {
            switch (kind)
            {
                case ValeriaEvent.ChapelBell: return "THE BELL RINGS. NOBODY IS PULLING";
                case ValeriaEvent.RunawayHay: return "HAY COMING THROUGH";
                case ValeriaEvent.StuckTrader: return "A TRADER LOST A WHEEL AND HIS TEMPER";
                case ValeriaEvent.HenRun: return "THE HENS HAVE HAD ENOUGH";
                default: return "THE POND IS BREATHING";
            }
        }

        // on the big map
        public static string MapLabel(ValeriaEvent kind)
        {
            switch (kind)
            {
                case ValeriaEvent.ChapelBell: return "Church crate";
                case ValeriaEvent.RunawayHay: return "Hay cart";
                case ValeriaEvent.StuckTrader: return "Trader";
                case ValeriaEvent.HenRun: return "Hens";
                default: return "Lantern";
            }
        }

        // ---------- places ----------

        // the bell in the tower, where everybody goes, and what stands in the churchyard behind their backs
        public static readonly Vector3 Bell = new Vector3(-21f, 9f, -2.6f), Square = new Vector3(-12.5f, 0f, 2.5f), Churchyard = new Vector3(-16f, 0f, -11f);

        // from the village street down over the bend to the crash site. Ends beside the road.
        public static readonly Vector3[] HayWay =
        {
            new Vector3(3.2f, 0f, 20f), new Vector3(4f, 0f, 13f), new Vector3(4f, 0f, -8f), new Vector3(0f, 0f, -16f),
            new Vector3(-10f, 0f, -28f), new Vector3(-26f, 0f, -38f), new Vector3(-34f, 0f, -41f)
        };
        public const float HayHalfLength = 1.8f, HayHalfWidth = 1f;

        // on the verge, never on the road: from, and the way the cart looks
        public static readonly (Vector3 At, float Yaw)[] TraderSpots =
        {
            (new Vector3(-9f, 0f, -20.5f), 40f), (new Vector3(13.5f, 0f, -8f), 95f), (new Vector3(-46f, 0f, 19.5f), 30f)
        };

        // from the farm gate over the crossing into the village and up the Obergasse
        public static readonly Vector3[] HenWay =
        {
            new Vector3(14f, 0f, -33.5f), new Vector3(8f, 0f, -24f), new Vector3(-2f, 0f, -18.4f), new Vector3(1.5f, 0f, -12.5f),
            new Vector3(4f, 0f, -8f), new Vector3(4f, 0f, 10.5f), new Vector3(1.5f, 0f, 12.5f), new Vector3(-21f, 0f, 12.5f)
        };

        // north east bank, at the Teichweg
        public static readonly Vector3 Lantern = new Vector3(-26.5f, 0f, -23.5f);
    }

    public sealed class ValeriaDirector : PlaceDirector
    {
        public static new ValeriaDirector Current => PlaceDirector.Current as ValeriaDirector;

        protected override PlaceEvent[] Make() => new PlaceEvent[] { new ChapelBell(this), new RunawayHay(this), new StuckTrader(this), new HenRun(this), new PondFog(this) };

        protected override PlannedPlaceEvent[] Roll(int seed, float duration)
        {
            Save.GameState state = Save.GameSession.Current;
            return ValeriaEventPlan.Roll(seed, duration, state != null ? state.Profile.Level : 1);
        }

        protected override string Banner(int kind) => ValeriaEventPlan.Banner((ValeriaEvent)kind);
        protected override string Icon(int kind) => EventIcons.Of((ValeriaEvent)kind);
        public override string MapLabel(int kind) => ValeriaEventPlan.MapLabel((ValeriaEvent)kind);

        public bool IsRunning(ValeriaEvent kind) => IsRunning((int)kind);
        public void Force(ValeriaEvent kind) => Force((int)kind);
    }
}
