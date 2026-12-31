using System;

namespace HighSchoolSimulator.Core
{
    [Serializable]
    public sealed class EventDefinition
    {
        public string Id;
        public string Zone;
        public string TimeSlot;
        public int Priority;
        public int CooldownDays;
        public bool Interruptible;

        public EventDefinition(string id, string zone, string timeSlot, int priority, int cooldownDays, bool interruptible)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Zone = zone ?? string.Empty;
            TimeSlot = timeSlot ?? string.Empty;
            Priority = priority;
            CooldownDays = Math.Max(0, cooldownDays);
            Interruptible = interruptible;
        }
    }

    public sealed class EventCooldownLedger
    {
        public DateTime? LastTriggered { get; private set; }

        public bool CanTrigger(DateTime current, EventDefinition definition)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));
            if (!LastTriggered.HasValue)
                return true;

            return (current.Date - LastTriggered.Value.Date).Days >= definition.CooldownDays;
        }

        public void MarkTriggered(DateTime current)
        {
            LastTriggered = current;
        }
    }
}
