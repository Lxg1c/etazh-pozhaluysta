using System;

namespace Etazh.Prototype
{
    public readonly struct PaySlip
    {
        public PaySlip(ShiftModel shift)
        {
            Wages = shift.Delivered * WorkWeek.PayPerPassenger;
            Bonus = shift.Delivered == 0 ? 0 : shift.AverageSatisfaction;
            Assignment = shift.GoalReached ? WorkWeek.AssignmentPay : 0;
        }

        public int Wages { get; }
        public int Bonus { get; }
        public int Assignment { get; }
        public int Total => Wages + Bonus + Assignment;
    }

    public sealed class Career
    {
        private ShiftModel _current;

        public Career(int completed = 0, int money = 0, Upgrade owned = Upgrade.None,
            Upgrade installed = Upgrade.None, int missions = 0, int level = 1, int speedLevel = 1)
        {
            if (completed < 0 || completed > 1000000 || money < 0 || money > 1500000000 ||
                missions < 0 || missions > completed || (owned & ~WorkWeek.All) != 0 ||
                (installed & ~owned) != 0 || Count(installed) > WorkWeek.Slots ||
                level < 1 || level > WorkWeek.MaxLevel || speedLevel < 1 || speedLevel > WorkWeek.MaxSpeedLevel)
                throw new ArgumentException("Invalid career save.");
            Completed = completed;
            Money = money;
            Owned = owned;
            Installed = installed;
            Missions = missions;
            Level = level;
            SpeedLevel = speedLevel;
        }

        public int Completed { get; private set; }
        public int Missions { get; private set; }
        public int Week => Completed / WorkWeek.Days + 1;
        public int Day => Completed % WorkWeek.Days + 1;
        public int Money { get; private set; }
        public int Level { get; private set; }
        public int? NextLevelPrice => WorkWeek.NextLevelPrice(Level);
        public int SpeedLevel { get; private set; }
        public int? NextSpeedPrice => WorkWeek.NextSpeedPrice(SpeedLevel);
        public Upgrade Owned { get; private set; }
        public Upgrade Installed { get; private set; }
        public int UsedSlots => Count(Installed);

        private static int Count(Upgrade items)
        {
            int count = 0;
            foreach (var item in WorkWeek.Shop)
                if ((items & item) != 0)
                    count++;
            return count;
        }

        public bool TryLevelUp()
        {
            if (_current != null || NextLevelPrice is not int price || Money < price)
                return false;
            Money -= price;
            Level++;
            return true;
        }

        public bool TryImproveSpeed()
        {
            if (_current != null || NextSpeedPrice is not int price || Money < price)
                return false;
            Money -= price;
            SpeedLevel++;
            return true;
        }

        public bool TryToggle(Upgrade item)
        {
            int price = WorkWeek.Price(item);
            if (_current != null)
                return false;
            if ((Installed & item) != 0)
            {
                Installed &= ~item;
                return true;
            }
            if (UsedSlots >= WorkWeek.Slots)
                return false;
            if ((Owned & item) == 0)
            {
                if (Money < price)
                    return false;
                Money -= price;
                Owned |= item;
            }
            Installed |= item;
            return true;
        }

        public ShiftModel BeginShift()
        {
            if (_current != null)
                throw new InvalidOperationException("Shift in progress.");
            return _current = new ShiftModel(WorkWeek.Schedule(Day), Installed, Day, Level, SpeedLevel);
        }

        public void Abandon() => _current = null;

        public PaySlip Finish(ShiftModel shift)
        {
            if (shift == null || shift != _current || !shift.Finished)
                throw new InvalidOperationException("No completed shift to pay.");
            var pay = new PaySlip(shift);
            Money += pay.Total;
            if (shift.GoalReached)
                Missions++;
            Completed++;
            _current = null;
            return pay;
        }
    }
}
