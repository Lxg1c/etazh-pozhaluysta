using System;
using System.Collections.Generic;
using System.Linq;

namespace Etazh.Prototype
{
    [Flags]
    public enum Upgrade
    {
        // Values 4 and 8 belong to retired purchases in existing saves.
        None = 0, Engine = 1, Doors = 2, Radio = 16, Platform = 32, Priority = 64
    }

    public enum Assignment { Deliver, Movers, Couriers, Guests, Downstairs, FromLobby, Special }

    public static class WorkWeek
    {
        public const int Days = 7;
        public const int Slots = 2;
        public const int PayPerPassenger = 5;
        public const int AssignmentPay = 150;
        public const int NoticeSeconds = 12;
        public const int EnginePassengers = 4;
        public const int EngineSavingTicks = 2;
        public const int CourierWeightKg = 50;
        public const int CourierSpace = 1;
        public const int ReserveSeconds = 12;
        public const int FastStopTicks = 6;
        public const int PlatformSpace = 2;
        public const Upgrade All = Upgrade.Engine | Upgrade.Doors | Upgrade.Platform | Upgrade.Priority | Upgrade.Radio;

        private static readonly int[] LevelPrices = { 600, 1400, 2800 };
        private static readonly int[] SpeedPrices = { 500, 1200, 2400 };
        public static int MaxSpeedLevel => SpeedPrices.Length + 1;
        public static int? NextSpeedPrice(int level) => level == MaxSpeedLevel ? null : SpeedPrices[level - 1];
        public static int TravelTicks(int speedLevel) => ShiftRules.TravelTicksPerFloor - (speedLevel - 1);
        public static int MaxLevel => LevelPrices.Length + 1;
        public static int? NextLevelPrice(int level) => level == MaxLevel ? null : LevelPrices[level - 1];
        public static int WeightLimit(int level) => ShiftRules.MaximumWeightKg + (level - 1) * 100;
        public static int SpaceLimit(int level) => ShiftRules.MaximumSpaceUnits + level - 1;

        public static readonly IReadOnlyList<Upgrade> Shop = Array.AsReadOnly(new[]
        {
            Upgrade.Radio, Upgrade.Platform, Upgrade.Priority, Upgrade.Doors, Upgrade.Engine
        });

        public static int Price(Upgrade item) => item switch
        {
            Upgrade.Engine => 1150,
            Upgrade.Doors => 540,
            Upgrade.Platform => 350,
            Upgrade.Priority => 380,
            Upgrade.Radio => 320,
            _ => throw new ArgumentOutOfRangeException(nameof(item))
        };

        public static (Assignment Goal, int Target) TaskFor(int day) => day switch
        {
            1 => (Assignment.Deliver, 30),
            2 => (Assignment.Movers, 2),
            3 => (Assignment.Couriers, 3),
            4 => (Assignment.Guests, 5),
            5 => (Assignment.Downstairs, 35),
            6 => (Assignment.FromLobby, 35),
            7 => (Assignment.Special, 7),
            _ => throw new ArgumentOutOfRangeException(nameof(day))
        };

        public static bool Counts(Assignment goal, PassengerCall call) => goal switch
        {
            Assignment.Deliver => true,
            Assignment.Movers => call.Kind == PassengerKind.Mover,
            Assignment.Couriers => call.Kind == PassengerKind.Courier,
            Assignment.Guests => call.Kind == PassengerKind.PartyGuest,
            Assignment.Downstairs => call.Destination == 1,
            Assignment.FromLobby => call.Origin == 1,
            Assignment.Special => call.Kind != PassengerKind.Resident,
            _ => false
        };

        public static IReadOnlyList<PassengerCall> Schedule(int day)
        {
            TaskFor(day);
            var calls = new List<PassengerCall>();
            void Move(int second, int to) => calls.Add(new PassengerCall(second * ShiftRules.TicksPerSecond,
                1, to, 100, 3, PassengerKind.Mover));
            void Courier(int second, int to) => calls.Add(new PassengerCall(second * ShiftRules.TicksPerSecond,
                1, to, CourierWeightKg, CourierSpace, PassengerKind.Courier));
            void Guests(int second)
            {
                for (int i = 0; i < 3; i++)
                    calls.Add(new PassengerCall((second + 3 * i) * ShiftRules.TicksPerSecond,
                        4, 1, i == 1 ? 100 : 50, 1, PassengerKind.PartyGuest));
            }

            switch (day)
            {
                case 1: Move(80, 4); break;
                case 2: Move(40, 4); Move(100, 3); Move(165, 5); Move(222, 4); break;
                case 3: Courier(35, 4); Courier(75, 5); Courier(125, 3); Courier(175, 4); Courier(230, 2); break;
                case 4: Guests(58); Guests(130); Guests(205); break;
                case 5: Guests(85); Guests(174); break;
                case 6: Courier(80, 5); Move(165, 3); break;
                case 7: Move(42, 4); Courier(82, 4); Guests(116); Move(150, 5); Courier(181, 2);
                    Guests(210); Courier(252, 5); break;
            }

            var random = new Random(710 + day);
            foreach (PassengerCall call in ShiftRules.CreateSchedule())
            {
                if (call.Kind != PassengerKind.Resident)
                    continue;
                if (day == 1 && call.Tick >= 1350 && call.Origin % 2 == 0)
                    continue;
                int from = call.Origin;
                int to = call.Destination;
                if (day == 5 && from != 1 && random.Next(2) == 0)
                    to = 1;
                if (day == 6 && from != 1 && to != 1 && random.Next(2) == 0)
                    from = 1;
                // Keep the approach to a special visitor visible in the hallway.
                if (calls.Any(other => other.Kind != PassengerKind.Resident && other.Origin == from
                    && Math.Abs(other.Tick - call.Tick) < ShiftRules.ApproachTicks))
                    continue;
                calls.Add(new PassengerCall(call.Tick, from, to, call.WeightKg, call.SpaceUnits));
            }
            return calls.OrderBy(call => call.Tick).ToArray();
        }
    }
}
