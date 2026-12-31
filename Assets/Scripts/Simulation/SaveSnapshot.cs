using System;
using System.Collections.Generic;
using System.Globalization;

namespace HighSchoolSimulator.Core
{
    /// <summary>
    /// Serializable DTO for a save slot. Runtime services should treat this as a snapshot,
    /// not as the source of truth for active scene objects.
    /// </summary>
    [Serializable]
    public sealed partial class SaveSnapshot
    {
        public int SchemaVersion = 1;
        public int SaveSeed;
        public string CurrentTimeIso;
        public string CurrentZone;
        public PlayerSnapshot Player = new PlayerSnapshot();
        public List<RelationshipState> Relationships = new List<RelationshipState>();
        public List<MemoryRecord> Memories = new List<MemoryRecord>();
        public List<string> Flags = new List<string>();

        public DateTime GetCurrentTime()
        {
            if (string.IsNullOrEmpty(CurrentTimeIso))
                throw new InvalidOperationException("CurrentTimeIso is required.");

            return DateTime.Parse(CurrentTimeIso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }
    }

    public static class SaveSnapshotFactory
    {
        public static SaveSnapshot Capture(int saveSeed, DateTime current, string currentZone, PlayerState player)
        {
            if (player == null)
                throw new ArgumentNullException(nameof(player));

            return new SaveSnapshot
            {
                SaveSeed = saveSeed,
                CurrentTimeIso = current.ToString("O"),
                CurrentZone = currentZone ?? string.Empty,
                Player = new PlayerSnapshot
                {
                    Energy = player.Energy,
                    Focus = player.Focus,
                    Stress = player.Stress,
                    SleepDebtHours = player.SleepDebtHours
                }
            };
        }
    }
}
