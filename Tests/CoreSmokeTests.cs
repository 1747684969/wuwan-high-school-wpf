using System;
using HighSchoolSimulator.Core;

namespace HighSchoolSimulator.Tests
{
    /// <summary>
    /// Unity Test Runner can call these methods after the project is opened.
    /// The methods deliberately use no third-party test framework.
    /// </summary>
    public static class CoreSmokeTests
    {
        public static void AcademicCalendarClampsGaokaoCountdown()
        {
            var calendar = new AcademicCalendar(
                new DateTime(2027, 9, 1),
                new DateTime(2030, 6, 7),
                new DateTime(2030, 8, 31));

            Assert(calendar.DaysUntilGaokao(new DateTime(2027, 9, 1)) > 900);
            Assert(calendar.DaysUntilGaokao(new DateTime(2030, 6, 8)) == 0);
            Assert(calendar.SummerDay(new DateTime(2030, 6, 7)) == 1);
        }

        public static void GameClockCannotMoveBackwards()
        {
            var clock = new GameClock(new DateTime(2027, 9, 1, 6, 30, 0));
            clock.AdvanceMinutes(40);
            Assert(clock.Current == new DateTime(2027, 9, 1, 7, 10, 0));

            var threw = false;
            try
            {
                clock.AdvanceTo(new DateTime(2027, 9, 1, 7, 0, 0));
            }
            catch (ArgumentException)
            {
                threw = true;
            }

            Assert(threw);
        }

        public static void SleepDebtChangesPlayerState()
        {
            var player = new PlayerState();
            player.ApplySleep(5d, 1d, 0d);
            var debtAfterShortSleep = player.SleepDebtHours;
            player.ApplySleep(9d, 1d, 0d);
            Assert(debtAfterShortSleep > 0d);
            Assert(player.SleepDebtHours < debtAfterShortSleep);
        }

        public static void DeterministicRandomReplaysSameDayEvent()
        {
            var seedA = DeterministicRandom.ForDay(7, new DateTime(2027, 9, 5), "street.snack");
            var seedB = DeterministicRandom.ForDay(7, new DateTime(2027, 9, 5), "street.snack");
            Assert(seedA == seedB);
        }

        public static void RelationshipValuesStayWithinBounds()
        {
            var relationship = new RelationshipState("npc_001");
            relationship.ApplyDelta(150d, -150d, 45d, 25d, 120d);
            Assert(relationship.Familiarity == 100d);
            Assert(relationship.Trust == -100d);
            Assert(relationship.Conflict == 100d);
        }

        public static void SaveSnapshotKeepsRoundTripDate()
        {
            var current = new DateTime(2027, 9, 10, 22, 30, 0, DateTimeKind.Unspecified);
            var player = new PlayerState();
            var snapshot = SaveSnapshotFactory.Capture(42, current, "home", player);
            Assert(snapshot.SaveSeed == 42);
            Assert(snapshot.CurrentZone == "home");
            Assert(snapshot.GetCurrentTime() == current);
        }

        public static void EventCooldownBlocksRepeatedEvent()
        {
            var definition = new EventDefinition("family.dinner", "home", "night", 50, 3, true);
            var ledger = new EventCooldownLedger();
            var day = new DateTime(2027, 9, 10, 20, 0, 0);
            Assert(ledger.CanTrigger(day, definition));
            ledger.MarkTriggered(day);
            Assert(!ledger.CanTrigger(day.AddDays(2), definition));
            Assert(ledger.CanTrigger(day.AddDays(3), definition));
        }

        private static void Assert(bool condition)
        {
            if (!condition)
                throw new InvalidOperationException("Core smoke test failed.");
        }
    }
}
