using System;

namespace HighSchoolSimulator.Core
{
    [Serializable]
    public sealed class PlayerSnapshot
    {
        public double Energy;
        public double Focus;
        public double Stress;
        public double SleepDebtHours;
    }

    [Serializable]
    public sealed class RelationshipState
    {
        public string NpcId;
        public double Familiarity;
        public double Trust;
        public double Affection;
        public double Respect;
        public double Conflict;

        public RelationshipState(string npcId)
        {
            NpcId = npcId ?? throw new ArgumentNullException(nameof(npcId));
        }

        public void ApplyDelta(double familiarity, double trust, double affection, double respect, double conflict)
        {
            Familiarity = Clamp(Familiarity + familiarity);
            Trust = Clamp(Trust + trust);
            Affection = Clamp(Affection + affection);
            Respect = Clamp(Respect + respect);
            Conflict = Clamp(Conflict + conflict);
        }

        private static double Clamp(double value)
        {
            return Math.Max(-100d, Math.Min(100d, value));
        }
    }

    [Serializable]
    public sealed class MemoryRecord
    {
        public string Id;
        public string AtIso;
        public string ActorId;
        public string Tag;
        public int Valence;
        public int Salience;
        public string Summary;

        public MemoryRecord(string id, DateTime at, string actorId, string tag, int valence, int salience, string summary)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            AtIso = at.ToString("O");
            ActorId = actorId ?? string.Empty;
            Tag = tag ?? string.Empty;
            Valence = Math.Max(-100, Math.Min(100, valence));
            Salience = Math.Max(0, Math.Min(100, salience));
            Summary = summary ?? string.Empty;
        }
    }
}
