using System;

namespace HighSchoolSimulator.Core
{
    [Serializable]
    public sealed class NpcProfile
    {
        public string Id;
        public string DisplayName;
        public NpcTier Tier;
        public string FamilyType;
        public string Goal;
        public int BaselineScore;
        public string ScheduleTemplateId;

        public NpcProfile(string id, string displayName, NpcTier tier)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
            Tier = tier;
        }
    }

    public enum NpcTier
    {
        Core,
        Secondary,
        Background
    }
}
