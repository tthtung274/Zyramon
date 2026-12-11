using UnityEngine;

namespace Zyramon.Data
{
    // SRP: centralizes the user-specified Lv1-Lv10 growth curve.
    public static class ZyramonLevelScaling
    {
        public const int MaxLevel = 10;
        private static readonly float[] Ratios =
            { 0.55f, 0.60f, 0.66f, 0.72f, 0.78f, 0.83f, 0.88f, 0.92f, 0.96f, 1f };

        // Round half up for positive stats, not Unity Mathf.RoundToInt (banker's rounding).
        public static int Scale(int level10Value, int level)
        {
            int safeLevel = Mathf.Clamp(level, 1, MaxLevel);
            return Mathf.FloorToInt(Mathf.Max(0, level10Value) * Ratios[safeLevel - 1] + 0.5f);
        }
    }
}
