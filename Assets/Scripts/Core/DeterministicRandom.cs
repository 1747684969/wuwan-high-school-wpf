using System;

namespace HighSchoolSimulator.Core
{
    /// <summary>
    /// Small deterministic generator. The same seed and event key produce the same result.
    /// </summary>
    public sealed class DeterministicRandom
    {
        private uint _state;

        public DeterministicRandom(uint seed)
        {
            _state = seed == 0u ? 0xA341316Cu : seed;
        }

        public uint NextUInt()
        {
            var x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
                throw new ArgumentException("The exclusive upper bound must exceed the lower bound.");

            var range = (uint)(maxExclusive - minInclusive);
            return minInclusive + (int)(NextUInt() % range);
        }

        public double NextUnit()
        {
            return NextUInt() / 4294967296d;
        }

        public static uint ForDay(int saveSeed, DateTime date, string eventId)
        {
            unchecked
            {
                uint hash = 2166136261u;
                hash = (hash ^ (uint)saveSeed) * 16777619u;
                hash = (hash ^ (uint)date.Year) * 16777619u;
                hash = (hash ^ (uint)date.Month) * 16777619u;
                hash = (hash ^ (uint)date.Day) * 16777619u;

                if (!string.IsNullOrEmpty(eventId))
                {
                    for (var i = 0; i < eventId.Length; i++)
                        hash = (hash ^ eventId[i]) * 16777619u;
                }

                return hash;
            }
        }
    }
}
