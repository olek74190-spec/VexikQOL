using System;
using QoLPlugin.Abstractions;

namespace QoLPlugin.Ores
{
    /// <param name="OresNeeded">Null, gdy ruda nie wnosi nic do awansu.</param>
    public readonly record struct OreEstimate(bool AtMaxLevel, long XpNeeded, long? OresNeeded);

    public static class OreCalculator
    {
        /// <summary>Liczba sztuk rudy brakująca do maksymalnego poziomu (zaokrąglona w górę).</summary>
        public static OreEstimate Estimate(LevelProgress progress, long xpPerOre, Func<int, long> xpToNextLevel)
        {
            if (progress.Level >= progress.MaxLevel)
            {
                return new OreEstimate(true, 0, 0);
            }

            long needed = -progress.XpIntoLevel;
            for (var level = progress.Level; level < progress.MaxLevel; level++)
            {
                needed = checked(needed + xpToNextLevel(level));
            }

            needed = Math.Max(0, needed);
            if (xpPerOre <= 0)
            {
                return new OreEstimate(false, needed, null);
            }

            var ores = needed / xpPerOre + (needed % xpPerOre == 0 ? 0 : 1);
            return new OreEstimate(false, needed, ores);
        }
    }
}
