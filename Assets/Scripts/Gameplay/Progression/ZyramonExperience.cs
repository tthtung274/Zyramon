using System;
using UnityEngine;
using Zyramon.Data;

// SRP: progression mathematics and per-owned-monster save; no UI or combat logic.
public static class ZyramonExperience
{
    private static readonly int[] Threshold = { 0, 0, 40, 95, 165, 255, 370, 510, 680, 885, 1135 };
    public static int TotalForLevel(int level) => Threshold[Mathf.Clamp(level, 1, 10)];
    public static int LevelFromTotal(int total)
    {
        for (int lv = 10; lv >= 2; lv--) if (total >= Threshold[lv]) return lv;
        return 1;
    }
    public static int Award(int playerLevel, int enemyLevel, int participants)
    {
        if (playerLevel >= 10 || participants <= 0) return 0;
        return Mathf.Clamp(30 + 8 * (enemyLevel - playerLevel), 8, 60) / participants;
    }
    public static string Key(string id) => "Zyramon.Owned." + id;
    public static int LoadTotal(string id, int initialLevel)
    {
        if (string.IsNullOrWhiteSpace(id)) return TotalForLevel(initialLevel);
        return PlayerPrefs.GetInt(Key(id), TotalForLevel(initialLevel));
    }
    public static void SaveTotal(string id, int total)
    {
        if (string.IsNullOrWhiteSpace(id)) return;
        PlayerPrefs.SetInt(Key(id), Mathf.Clamp(total, 0, 1135));
        PlayerPrefs.Save();
    }
    // Runtime HP preserves HP ratio on level up; species .asset is never edited.
    public static int HealthAfterLevelUp(int oldHP, int oldMax, int newMax) =>
        Mathf.Clamp(Mathf.FloorToInt(((float)oldHP / Mathf.Max(1, oldMax)) * newMax + 0.5f), 0, newMax);
}

// OOP - Encapsulation: each captured copy has its OWN ID, Level, HP, EXP.
public sealed class OwnedBattleUnit
{
    public readonly string Id;
    public readonly ZyramonSpeciesData Species;
    public readonly int StartingTotal;
    public int TotalExp { get; private set; }
    public int PendingExp { get; private set; }
    public BattleUnit Unit { get; private set; }
    public bool Fainted => Unit == null || !Unit.IsAlive;
    public OwnedBattleUnit(BattleEncounterData.Entry entry)
    {
        if (entry == null || entry.species == null) throw new ArgumentException("Entry species missing");
        Id = entry.ownershipId;
        Species = entry.species;
        StartingTotal = TotalExp = ZyramonExperience.LoadTotal(Id, entry.initialLevel);
        Unit = new BattleUnit(Species, ZyramonExperience.LevelFromTotal(TotalExp));
    }
    public void AddPending(int amount) { if (!Fainted && Unit.Level < 10) PendingExp += Mathf.Max(0, amount); }
    public void LosePending() { PendingExp = 0; }
    public bool WillLevelUp => !Fainted && ZyramonExperience.LevelFromTotal(Mathf.Min(1135, TotalExp + PendingExp)) > Unit.Level;
    public void Commit()
    {
        if (Fainted) { PendingExp = 0; return; }
        int oldMax = Unit.MaxHP, oldHP = Unit.HP;
        TotalExp = Mathf.Min(1135, TotalExp + PendingExp);
        PendingExp = 0;
        int level = ZyramonExperience.LevelFromTotal(TotalExp);
        if (level != Unit.Level)
        {
            var newUnit = new BattleUnit(Species, level);
            newUnit.SetHP(ZyramonExperience.HealthAfterLevelUp(oldHP, oldMax, newUnit.MaxHP));
            Unit = newUnit;
        }
        ZyramonExperience.SaveTotal(Id, TotalExp);
    }
}
