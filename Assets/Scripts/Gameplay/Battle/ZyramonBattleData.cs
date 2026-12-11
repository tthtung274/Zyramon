
using System;
using UnityEngine;

// OOP - Encapsulation:
// Tập hợp dữ liệu của một Zyramon ở dạng riêng biệt.

// Dữ liệu runtime dùng cho Battle UI.
// Sau này có thể tạo từ dữ liệu gốc của từng monster.
public enum ZyramonElement
{
    Water,
    Fire,
    Grass
}

[Serializable]
public class ZyramonBattleData
{
    public string monsterName;
    public ZyramonElement element;

    [Min(1)] public int level = 1;
    [Min(1)] public int maxHP = 100;
    [Min(0)] public int currentHP = 100;

    public Sprite battleSprite;
    public Sprite iconSprite;

    // Tối đa ba Ability.
    public AbilityData[] abilities = new AbilityData[3];

    public float HealthRatio =>
        Mathf.Clamp01(
            (float)currentHP / Mathf.Max(1, maxHP)
        );
}

[Serializable]
public class AbilityData
{
    public string abilityName;
    public Sprite icon;
    public ZyramonElement element;
}
