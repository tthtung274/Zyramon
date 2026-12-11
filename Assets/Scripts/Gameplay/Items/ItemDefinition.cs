using UnityEngine;

// One asset per item type. Contains only presentation data, never player-owned amounts.
[CreateAssetMenu(fileName = "Item_", menuName = "Zyramon/Items/Item Definition")]
public sealed class ItemDefinition : ScriptableObject
{
    [Tooltip("Stable unique ID; do not change it after a game has been saved.")]
    public string itemId = "zyraball";
    public string displayName = "Zyraball";
    [TextArea(2, 4)]
    public string description = "Used to catch Zyramons.";
    public Sprite icon;
}
