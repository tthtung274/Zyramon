using System;
using UnityEngine;
using Zyramon.Data;

// SRP: setup data only; no battle rules or UI. ScriptableObject = data-driven encounter preset.
[CreateAssetMenu(fileName = "BattleEncounter", menuName = "Zyramon/Battle/Encounter")]
public sealed class BattleEncounterData : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public ZyramonSpeciesData species;
        [Range(1, 10)] public int initialLevel = 1;
        [Tooltip("Stable unique ID for each OWNED Zyramon. Different copies of the same species need different IDs.")]
        public string ownershipId;
    }
    [Header("Player: one active, up to two reserves")]
    public Entry player = new Entry();
    public Entry playerReserve01 = new Entry();
    public Entry playerReserve02 = new Entry();
    [Header("Enemy: one active, up to two reserves (DATA ONLY)")]
    public Entry enemy = new Entry();
    public Entry enemyReserve01 = new Entry();
    public Entry enemyReserve02 = new Entry();
    [Header("Arena background")]
    public Sprite bgA;
    public Sprite bgB;
    public Sprite ActiveBackground => bgB != null ? bgB : bgA;
}
