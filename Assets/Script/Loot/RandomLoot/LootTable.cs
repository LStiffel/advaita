using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "NewLootTable", menuName = "Loot/Loot Table")]
public class LootTable : ScriptableObject
{
    [System.Serializable]
    public class LootEntry
    {
        public ItemData itemData;
        public float dropChance; // 0 à 1
        public int minQuantity = 1;
        public int maxQuantity = 1;
    }

    public List<LootEntry> possibleLoot;

    public List<InventoryItem> GetDroppedLoot()
    {
        List<InventoryItem> dropped = new();
        PlayerStats playerStats = FindFirstObjectByType<PlayerStats>();

        foreach (var entry in possibleLoot)
        {
            float dropChance = entry.dropChance * (1 + playerStats.Luck * 0.1f);
            //Debug.Log($"Les chances de drop pour cet item sont de {dropChance * 100}%");
            if (Random.value <= dropChance)
            {
                int quantity = Random.Range(entry.minQuantity, entry.maxQuantity + 1);
                for (int i = 0; i < quantity; i++)
                {
                    dropped.Add(new InventoryItem(entry.itemData));
                }
            }
        }

        return dropped;
    }
}
