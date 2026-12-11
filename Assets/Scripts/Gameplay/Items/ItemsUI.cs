using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Displays up to eight inventory items in the existing SpriteRenderer/TMP scene hierarchy.
// Does not handle the Close sprite (GameScreenManager already does that).
public sealed class ItemsUI : MonoBehaviour
{
    [Serializable]
    private sealed class Slot
    {
        public GameObject root;
        public SpriteRenderer icon;
        public TMP_Text number;
        public TMP_Text description;
        private bool initialised;
        private Vector3 originalIconScale;

        public void Bind(Transform slot)
        {
            root = slot != null ? slot.gameObject : null;
            if (slot == null) return;
            Transform imageTransform = slot.Find("Zyramon_ball");
            Transform numberTransform = slot.Find("Txt_Number");
            Transform descriptionTransform = slot.Find("Txt_Description");
            icon = imageTransform != null ? imageTransform.GetComponent<SpriteRenderer>() : null;
            number = numberTransform != null ? numberTransform.GetComponent<TMP_Text>() : null;
            description = descriptionTransform != null ? descriptionTransform.GetComponent<TMP_Text>() : null;
            if (icon != null && !initialised)
            {
                originalIconScale = icon.transform.localScale;
                initialised = true;
            }
        }

        public void Draw(ItemDefinition definition, int quantity)
        {
            bool hasItem = definition != null && quantity > 0;
            // Keep the slot root/background itself active. Hide only empty content.
            if (icon != null)
            {
                icon.gameObject.SetActive(hasItem && definition.icon != null);
                if (hasItem)
                {
                    icon.sprite = definition.icon;
                    if (initialised) icon.transform.localScale = originalIconScale;
                }
            }
            if (number != null)
            {
                number.gameObject.SetActive(hasItem);
                if (hasItem) number.text = quantity.ToString();
            }
            if (description != null)
            {
                description.gameObject.SetActive(hasItem);
                if (hasItem) description.text = definition.description;
            }
        }
    }

    [Header("Existing hierarchy")]
    [SerializeField] private Transform itemSlotsRoot; // Items/Item_slots

    [Header("Item definitions (create Zyraball asset and drag here)")]
    [SerializeField] private ItemDefinition[] itemDefinitions;

    [Header("Diagnostics")]
    [SerializeField] private bool debugLogs;

    private readonly Slot[] slots = new Slot[8];
    private bool bound;

    private void Awake()
    {
        for (int i = 0; i < slots.Length; i++) slots[i] = new Slot();
        BindSlots();
    }

    private void OnEnable()
    {
        ItemInventory.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        ItemInventory.Changed -= Refresh;
    }

    private void BindSlots()
    {
        if (itemSlotsRoot == null)
            itemSlotsRoot = transform.Find("Item_slots");
        if (itemSlotsRoot == null)
        {
            Debug.LogError("[ItemsUI] Cannot find Items/Item_slots. Assign Item Slots Root.", this);
            return;
        }
        for (int i = 0; i < slots.Length; i++)
        {
            Transform t = itemSlotsRoot.Find("item_slot" + (i + 1));
            slots[i].Bind(t);
            if (t == null)
                Debug.LogWarning("[ItemsUI] Missing item_slot" + (i + 1), this);
        }
        bound = true;
    }

    public void Refresh()
    {
        if (!bound) BindSlots();
        if (!bound) return;

        Dictionary<string, ItemDefinition> catalog = new Dictionary<string, ItemDefinition>();
        if (itemDefinitions != null)
        {
            foreach (ItemDefinition definition in itemDefinitions)
            {
                if (definition == null || string.IsNullOrWhiteSpace(definition.itemId)) continue;
                if (!catalog.ContainsKey(definition.itemId)) catalog.Add(definition.itemId, definition);
            }
        }

        List<string> owned = ItemInventory.GetOwnedItemIds();
        int shown = 0;
        foreach (string itemId in owned)
        {
            if (!catalog.TryGetValue(itemId, out ItemDefinition definition))
            {
                Debug.LogWarning("[ItemsUI] No ItemDefinition for owned item ID: " + itemId, this);
                continue;
            }
            if (shown >= slots.Length) break;
            int qty = ItemInventory.GetQuantity(itemId);
            slots[shown].Draw(definition, qty);
            if (debugLogs)
                Debug.Log($"[ItemsUI] slot={shown + 1}, id={itemId}, quantity={qty}, icon={(definition.icon != null ? definition.icon.name : "NULL")}, description={definition.description}", this);
            shown++;
        }
        for (int i = shown; i < slots.Length; i++) slots[i].Draw(null, 0);
        if (debugLogs) Debug.Log($"[ItemsUI] Visible items={shown}/{slots.Length}, Zyraballs={ItemInventory.GetQuantity(ItemInventory.ZyraballId)}", this);
    }
}
