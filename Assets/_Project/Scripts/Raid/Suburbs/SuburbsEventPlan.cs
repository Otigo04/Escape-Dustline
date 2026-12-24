using UnityEngine;

namespace Dustline.Raid
{
    public enum SuburbsEvent { IceCreamTruck, PowerBack, CarAlarms, ClosingSale, FireDrill }

    // What happens in a raid in the Suburbs, and where: two of the five (PlaceEventPlan).
    public static class SuburbsEventPlan
    {
        public const string MapId = "suburbs";

        static readonly int[] all = { 0, 1, 2, 3, 4 };

        public static PlannedPlaceEvent[] Roll(int seed, float duration) => PlaceEventPlan.Roll(seed ^ 0x5B91, duration, all);

        public static string Banner(SuburbsEvent kind)
        {
            switch (kind)
            {
                case SuburbsEvent.IceCreamTruck: return "THE ICE CREAM MAN IS STILL ON SHIFT";
                case SuburbsEvent.PowerBack: return "SOMEBODY PAID THE ELECTRICITY BILL";
                case SuburbsEvent.CarAlarms: return "WHO TOUCHED THE CAR";
                case SuburbsEvent.ClosingSale: return "CLOSING SALE. SIXTY SECONDS";
                default: return "THIS IS A DRILL. WALK, DO NOT RUN";
            }
        }

        // on the big map
        public static string MapLabel(SuburbsEvent kind)
        {
            switch (kind)
            {
                case SuburbsEvent.IceCreamTruck: return "Ice cream";
                case SuburbsEvent.PowerBack: return "Lotto machine";
                case SuburbsEvent.CarAlarms: return "Open boot";
                case SuburbsEvent.ClosingSale: return "Closing sale";
                default: return "Lost and found";
            }
        }

        // ---------- places ----------

        // in from the east on the Landstrasse around everything that stands there, up the Kirchstrasse, along the Weiherstrasse
        public static readonly Vector3[] TruckWay =
        {
            new Vector3(92f, 0f, -56f), new Vector3(39.5f, 0f, -56f), new Vector3(37.5f, 0f, -57.2f), new Vector3(30.5f, 0f, -57.2f), new Vector3(28.5f, 0f, -56f),
            new Vector3(22f, 0f, -56f), new Vector3(19f, 0f, -54.4f), new Vector3(12.7f, 0f, -54.4f), new Vector3(10f, 0f, -56f), new Vector3(-20f, 0f, -56f),
            new Vector3(-23f, 0f, -57.5f), new Vector3(-30.5f, 0f, -57.5f), new Vector3(-33f, 0f, -56f), new Vector3(-41f, 0f, -56f), new Vector3(-44f, 0f, -52.5f),
            new Vector3(-44f, 0f, -25f), new Vector3(-42f, 0f, -20.7f), new Vector3(-39.5f, 0f, -20.4f), new Vector3(-34f, 0f, -20.4f), new Vector3(-31f, 0f, -22f),
            new Vector3(-11f, 0f, -22f)
        };
        public const float TruckHalfLength = 2.6f, TruckHalfWidth = 1.05f;
        // where it stops for customers
        public static readonly Vector3[] TruckStops = { new Vector3(48f, 0f, -56f), new Vector3(0f, 0f, -56f), new Vector3(-44f, 0f, -38f) };

        // on the plaza, east of the fountain
        public static readonly Vector3 Machine = new Vector3(4f, 0f, -4.5f);

        // the cars whose alarm goes off, in this order: middle, and half the size (x, height, z). They stand in the scene.
        public static readonly (Vector3 At, Vector3 Half)[] Cars =
        {
            (new Vector3(29.9f, 0f, 12.6f), new Vector3(0.85f, 0.75f, 1.8f)), (new Vector3(23.3f, 0f, 12.6f), new Vector3(1f, 1.1f, 2.5f)),
            (new Vector3(14f, 0f, 0.2f), new Vector3(1f, 0.75f, 1.85f)), (new Vector3(10f, 0f, -6.2f), new Vector3(1.05f, 1.1f, 2.5f))
        };
        // behind the last of them
        public static readonly Vector3 Boot = new Vector3(10f, 0f, -10.2f);

        // the store room with the shutter, behind the supermarket. Looks west into the yard.
        public static readonly Vector3 Store = new Vector3(48.2f, 0f, 40.3f);

        // where the school meets for the drill, and what stands behind the building meanwhile
        public static readonly Vector3 Yard = new Vector3(59.5f, 0f, 9.5f), LostAndFound = new Vector3(66f, 0f, 38f);
    }

    public sealed class SuburbsDirector : PlaceDirector
    {
        public static new SuburbsDirector Current => PlaceDirector.Current as SuburbsDirector;

        protected override PlaceEvent[] Make() => new PlaceEvent[] { new IceCreamTruck(this), new PowerBack(this), new CarAlarms(this), new ClosingSale(this), new FireDrill(this) };

        protected override PlannedPlaceEvent[] Roll(int seed, float duration) => SuburbsEventPlan.Roll(seed, duration);
        protected override string Banner(int kind) => SuburbsEventPlan.Banner((SuburbsEvent)kind);
        protected override string Icon(int kind) => EventIcons.Of((SuburbsEvent)kind);
        public override string MapLabel(int kind) => SuburbsEventPlan.MapLabel((SuburbsEvent)kind);

        public bool IsRunning(SuburbsEvent kind) => IsRunning((int)kind);
        public void Force(SuburbsEvent kind) => Force((int)kind);
    }
}
