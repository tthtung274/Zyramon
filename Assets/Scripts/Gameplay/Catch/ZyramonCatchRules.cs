using UnityEngine;

// SOLID - SRP: Computes catch probability and random success, independent of battle UI.
public static class ZyramonCatchRules
{
    private const float CatchHpThreshold = 0.60f;

    // Enemy must be alive and strictly BELOW 60% of its real MaxHP at its current level.
    public static int CalculateRate(int level, int currentHP, int maxHP)
    {
        if (currentHP <= 0 || maxHP <= 0)
            return 0;

        // Exact integer comparison: 5 * HP >= 3 * MaxHP means HP >= 60%.
        // Using long avoids overflow and avoids floating-point errors at the boundary.
        if ((long)currentHP * 5 >= (long)maxHP * 3)
            return 0;

        level = Mathf.Clamp(level, 1, 10);
        float hpRatio = Mathf.Clamp01((float)currentHP / maxHP);
        float baseRate = 100f - 60f * (level - 1) / 9f;

        // At 60% HP: bonus = 0. Near 0% HP: bonus approaches +30.
        float hpBonus = 30f * (1f - hpRatio / CatchHpThreshold);
        return Mathf.Clamp(Mathf.RoundToInt(baseRate + hpBonus), 0, 100);
    }

    public static bool TryCatch(int level, int currentHP, int maxHP)
    {
        int rate = CalculateRate(level, currentHP, maxHP);
        return rate > 0 && Random.Range(0, 100) < rate;
    }
}
