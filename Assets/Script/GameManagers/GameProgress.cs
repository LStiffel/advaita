using System;
using System.Collections.Generic;
using UnityEngine;

// Progression qui survit à la mort (rechargement de scène) et à Continue (sauvegardée par SaveGame) :
// inventaire (sac, équipement, box), niveau du joueur, et état du monde (coffres ouverts, portes ouvertes,
// récompenses déjà données). Les ennemis n'y sont pas : ce sont les seuls à réapparaître à la mort.
// Statique, comme RespawnPoint ; les objets sont retrouvés par leur nom dans Resources/Items.
public static class GameProgress
{
    const string ItemsFolder = "Items";

    [Serializable]
    private class ItemEntry
    {
        public int index;
        public string item;
        public int quantity;
    }

    [Serializable]
    private class EquippedEntry
    {
        public EquipmentSlot slot;
        public string item;
    }

    [Serializable]
    private class Data
    {
        public List<ItemEntry> backpack = new List<ItemEntry>();
        public List<EquippedEntry> equipped = new List<EquippedEntry>();
        public List<ItemEntry> box = new List<ItemEntry>();
        public PlayerStats.Progress stats;
        public List<string> flags = new List<string>();
    }

    // null tant que rien n'a été enregistré : le joueur garde l'état de départ de la scène
    private static Data player;
    private static readonly HashSet<string> flags = new HashSet<string>();
    private static Dictionary<string, ItemData> itemsByName;

    // Remise à zéro au lancement du Play Mode (utile si le Domain Reload est désactivé)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        player = null;
        flags.Clear();
        itemsByName = null;
    }

    // Nouvelle partie
    public static void Clear() => ResetState();

    // ---------- État du monde ----------

    public static bool HasFlag(string id) => flags.Contains(id);

    public static void SetFlag(string id) => flags.Add(id);

    public static void ClearFlag(string id) => flags.Remove(id);

    // Identifiant stable entre deux chargements de la scène pour un objet posé dans la scène
    public static string SceneObjectId(Component component, string kind) =>
        $"{kind}:{component.gameObject.scene.name}/{component.transform.position}";

    // ---------- Joueur ----------

    // Relève l'inventaire et le niveau du joueur de la scène ; false s'il n'y a pas de joueur (menu principal)
    public static bool Capture()
    {
        var inventory = UnityEngine.Object.FindAnyObjectByType<PlayerInventory>();
        if (inventory == null || inventory.GetBackpack() == null) return false;

        var data = new Data();
        AddEntries(data.backpack, inventory.GetBackpack());
        foreach (var kvp in inventory.GetEquipped())
        {
            if (kvp.Value?.itemData != null)
                data.equipped.Add(new EquippedEntry { slot = kvp.Key, item = kvp.Value.itemData.name });
        }
        if (inventory.boxInventory != null)
            AddEntries(data.box, inventory.boxInventory.GetContent());

        var stats = inventory.GetComponent<PlayerStats>();
        if (stats != null) data.stats = stats.GetProgress();

        player = data;
        return true;
    }

    // Appelé une fois l'inventaire initialisé (GameManager)
    public static void ApplyTo(PlayerInventory inventory)
    {
        if (player == null) return;

        // Niveau d'abord : les bonus des objets équipés s'ajoutent ensuite aux stats de base
        var stats = inventory.GetComponent<PlayerStats>();
        if (stats != null) stats.SetProgress(player.stats);

        var equipped = new Dictionary<EquipmentSlot, InventoryItem>();
        foreach (var entry in player.equipped)
        {
            ItemData data = FindItem(entry.item);
            if (data != null) equipped[entry.slot] = new InventoryItem(data);
        }
        inventory.Restore(ToArray(player.backpack, inventory.inventorySize), equipped);

        if (inventory.boxInventory != null)
            inventory.boxInventory.Restore(ToArray(player.box, 0));
    }

    // ---------- Sauvegarde (SaveGame) ----------

    public static string ToJson()
    {
        var data = player ?? new Data { stats = PlayerStats.Progress.None };
        data.flags = new List<string>(flags);
        return JsonUtility.ToJson(data);
    }

    public static void FromJson(string json)
    {
        ResetState();
        if (string.IsNullOrEmpty(json)) return;

        var data = JsonUtility.FromJson<Data>(json);
        if (data == null) return;
        flags.UnionWith(data.flags);
        data.flags = null;
        // Sauvegarde faite sans joueur relevé : on garde l'état de départ de la scène
        if (data.stats.level > 0) player = data;
    }

    // ---------- Outils ----------

    private static void AddEntries(List<ItemEntry> entries, InventoryItem[] items)
    {
        if (items == null) return;
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i]?.itemData != null && items[i].quantity > 0)
                entries.Add(new ItemEntry { index = i, item = items[i].itemData.name, quantity = items[i].quantity });
        }
    }

    // minSize : taille du tableau voulue, agrandie si une case sauvegardée tombe au-delà
    private static InventoryItem[] ToArray(List<ItemEntry> entries, int minSize)
    {
        int size = minSize;
        foreach (var entry in entries) size = Mathf.Max(size, entry.index + 1);

        var items = new InventoryItem[size];
        foreach (var entry in entries)
        {
            ItemData data = FindItem(entry.item);
            if (data != null) items[entry.index] = new InventoryItem(data, entry.quantity);
        }
        return items;
    }

    private static ItemData FindItem(string name)
    {
        if (itemsByName == null)
        {
            itemsByName = new Dictionary<string, ItemData>();
            foreach (var item in Resources.LoadAll<ItemData>(ItemsFolder))
                itemsByName[item.name] = item;
        }

        if (itemsByName.TryGetValue(name, out var found)) return found;
        Debug.LogWarning($"GameProgress : objet \"{name}\" introuvable dans Resources/{ItemsFolder}, il est perdu.");
        return null;
    }
}
