using System;
using System.Linq;
using NUnit.Framework;

namespace Etazh.Prototype.Tests
{
    public sealed class CareerTests
    {
        [Test]
        public void WeekHasSevenRepeatableSchedulesAndClosesWithoutLosingUpgrades()
        {
            var career = new Career(money: 320);
            Assert.That(career.TryToggle(Upgrade.Radio), Is.True);
            for (int day = 1; day <= WorkWeek.Days; day++)
            {
                var shift = career.BeginShift();
                Assert.That(shift.Day, Is.EqualTo(day));
                Assert.That(shift.Schedule, Is.EqualTo(WorkWeek.Schedule(day)));
                Assert.That(shift.Schedule.Count(c => WorkWeek.Counts(shift.Goal, c)), Is.GreaterThanOrEqualTo(shift.GoalTarget));
                while (!shift.Finished)
                    shift.Advance();
                Assert.That(career.Finish(shift).Total, Is.Zero);
            }
            Assert.That(career.Day, Is.EqualTo(1));
            Assert.That(career.Week, Is.EqualTo(2));
            Assert.That(career.Installed, Is.EqualTo(Upgrade.Radio));
        }

        [Test]
        public void OnlyDeliveredAssignmentsCountAndUnfinishedTripsDoNotPay()
        {
            var shift = new ShiftModel(new PassengerCall[]
            {
                new(0, 1, 2, 50, 1, PassengerKind.Mover),
                new(0, 1, 2),
                new(0, 1, 3, 50, 1, PassengerKind.Mover)
            }, day: 2);
            Assert.That(shift.GoalProgress, Is.Zero);
            shift.TrySelectFloor(2);
            while (!shift.Finished)
                shift.Advance();
            Assert.That(shift.Delivered, Is.EqualTo(2));
            Assert.That(shift.GoalProgress, Is.EqualTo(1));
            Assert.That(shift.GoalReached, Is.False);
            Assert.That(new PaySlip(shift).Assignment, Is.Zero);
        }

        [Test]
        public void PurchasesRequireFundsAndSlotsAndCanBeReinstalledForFree()
        {
            var career = new Career(money: 1000);
            Assert.That(career.TryToggle(Upgrade.Engine), Is.False);
            Assert.That(career.TryToggle(Upgrade.Radio), Is.True);
            Assert.That(career.TryToggle(Upgrade.Platform), Is.True);
            Assert.That(career.TryToggle(Upgrade.Doors), Is.False);
            Assert.That(career.TryToggle(Upgrade.Platform), Is.True);
            Assert.That(career.TryToggle(Upgrade.Platform), Is.True);
            Assert.That(career.Money, Is.EqualTo(330));
            Assert.That(career.UsedSlots, Is.EqualTo(2));
            var shift = career.BeginShift();
            Assert.That(career.TryToggle(Upgrade.Radio), Is.False);
            Assert.That(shift.MaximumWeightKg, Is.EqualTo(400));
            Assert.Throws<InvalidOperationException>(() => career.Finish(shift));
            career.Abandon();
            Assert.That(career.Completed, Is.Zero);
            Assert.That(career.Money, Is.EqualTo(330));
            Assert.Throws<ArgumentException>(() => new Career(installed: Upgrade.Radio));
            Assert.Throws<ArgumentException>(() => new Career(owned: WorkWeek.All, installed: WorkWeek.All));
        }

        [Test]
        public void UpgradesApplyToMovementAndBoardingWithoutChangingClassicMode()
        {
            var calls = Enumerable.Repeat(new PassengerCall(0, 1, 2, 100), 5).ToArray();
            Assert.That(new ShiftModel(calls).OnBoardCount, Is.EqualTo(4));
            Assert.That(new ShiftModel(calls, level: 2).OnBoardCount, Is.EqualTo(5));

            var fast = new ShiftModel(calls, Upgrade.Engine | Upgrade.Doors);
            fast.TrySelectFloor(2);
            while (fast.Tick < 15)
                fast.Advance();
            Assert.That(fast.Delivered, Is.Zero);
            fast.Advance();
            Assert.That(fast.Delivered, Is.EqualTo(4));
            Assert.That(new ShiftModel(calls).DoorsCloseAt, Is.EqualTo(7));
        }

        [Test]
        public void LevelsPersistAcrossWeeksWithoutUsingModuleSlots()
        {
            var career = new Career(completed: 6, money: 4800, owned: WorkWeek.All,
                installed: Upgrade.Engine | Upgrade.Doors);
            Assert.That(new Career(money: 599).TryLevelUp(), Is.False);
            foreach (int balance in new[] { 4200, 2800, 0 })
            {
                var shift = career.BeginShift();
                Assert.That(career.TryLevelUp(), Is.False);
                career.Abandon();
                Assert.That(career.TryLevelUp(), Is.True);
                Assert.That(career.Money, Is.EqualTo(balance));
                Assert.That(career.UsedSlots, Is.EqualTo(2));
                var next = career.BeginShift();
                Assert.That(next.MaximumWeightKg, Is.EqualTo(shift.MaximumWeightKg + 100));
                Assert.That(next.MaximumSpaceUnits, Is.EqualTo(shift.MaximumSpaceUnits + 1));
                career.Abandon();
            }
            Assert.That(new Career(level: 4, money: 5000).TryLevelUp(), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => new ShiftModel(Array.Empty<PassengerCall>(), level: 5));
            var sunday = career.BeginShift();
            while (!sunday.Finished) sunday.Advance();
            career.Finish(sunday);
            Assert.That(career.Week, Is.EqualTo(2));
            Assert.That(career.BeginShift().MaximumSpaceUnits, Is.EqualTo(7));
        }

        [Test]
        public void PlatformChangesOnlyCargoAndFreesItsTwoSpacesOnDelivery()
        {
            var calls = new PassengerCall[] { new(0, 1, 2, 100, 3, PassengerKind.Mover), new(0, 1, 3, 150, 2) };
            Assert.That(new ShiftModel(calls).OnBoardCount, Is.EqualTo(1));
            var shift = new ShiftModel(calls, Upgrade.Platform | Upgrade.Radio, 2);
            Assert.That(shift.OnBoardCount, Is.EqualTo(2));
            Assert.That(shift.UsedSpace, Is.EqualTo(4));
            Assert.That(shift.WeightKg, Is.EqualTo(250));
            Assert.That(calls[0].SpaceUnits, Is.EqualTo(3));
            shift.TrySelectFloor(2);
            while (shift.Tick < 19) shift.Advance();
            Assert.That(shift.UsedSpace, Is.EqualTo(2));
            Assert.That(shift.GoalProgress, Is.EqualTo(1));
        }

        [Test]
        public void CourierPriorityBreaksQueueTiesWithoutExceedingCapacity()
        {
            var calls = Enumerable.Repeat(new PassengerCall(0, 1, 2, 100), 4)
                .Append(new PassengerCall(0, 1, 5, 50, 1, PassengerKind.Courier)).ToArray();
            Assert.That(new ShiftModel(calls).RidingTo(5), Is.Zero);
            var shift = new ShiftModel(calls, Upgrade.Priority | Upgrade.Radio, 3);
            Assert.That(shift.RidingTo(5), Is.EqualTo(1));
            Assert.That(shift.RidingTo(2), Is.EqualTo(3));
            Assert.That(shift.WaitingPassengerAt(1, 0).Kind, Is.EqualTo(PassengerKind.Resident));
            Assert.That(shift.WeightKg, Is.EqualTo(350));
        }

        [Test]
        public void EngineBoostStopsWhenFourthPassengerGetsOut()
        {
            var calls = new PassengerCall[] { new(0, 1, 2), new(0, 1, 3), new(0, 1, 3), new(0, 1, 3) };
            var shift = new ShiftModel(calls, Upgrade.Engine | Upgrade.Doors);
            shift.TrySelectFloor(3);
            while (shift.Tick < 16) shift.Advance();
            Assert.That(shift.Delivered, Is.EqualTo(1));
            Assert.That(shift.EngineBoost, Is.False);
            while (shift.Tick < 33) shift.Advance();
            Assert.That(shift.Delivered, Is.EqualTo(1));
            shift.Advance();
            Assert.That(shift.Delivered, Is.EqualTo(4));
        }

        [Test]
        public void PayAndMissionAreCreditedExactlyOnce()
        {
            var career = new Career();
            var shift = career.BeginShift();
            while (!shift.Finished)
            {
                if (shift.Direction == 0)
                {
                    bool up = shift.CurrentFloor == 1;
                    shift.TrySelectFloor(up ? 5 : 1);
                    for (int i = 2; i < 5; i++)
                        shift.TrySelectFloor(i);
                }
                shift.Advance();
            }
            var pay = career.Finish(shift);
            Assert.That(pay.Wages, Is.EqualTo(shift.Delivered * 5));
            Assert.That(pay.Bonus, Is.InRange(1, 100));
            Assert.That(pay.Assignment, Is.EqualTo(150));
            Assert.That(career.Missions, Is.EqualTo(1));
            Assert.Throws<InvalidOperationException>(() => career.Finish(shift));
            Assert.That(career.Money, Is.EqualTo(pay.Total));
            Assert.That(career.Day, Is.EqualTo(2));
        }
    }
}
