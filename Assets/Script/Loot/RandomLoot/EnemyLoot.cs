using UnityEngine;

public class EnemyLoot : MonoBehaviour
{
    public LootTable lootTable;
    public GameObject lootDropPrefab; // Le prefab qui agit comme un coffre visuel
    public Transform dropPoint;
    public int expDrop = 50;
    // Remplace dropPoint tant qu'il est défini (ex. ennemi dans des pics : butin au respawnPoint des pics)
    [System.NonSerialized] public Transform dropPointOverride;

    public void DropLoot()
    {
        PlayerStats playerStats = FindFirstObjectByType<PlayerStats>();
        playerStats.GainExp(expDrop);
        Debug.Log($"le joueur à gagné {expDrop} exp");
        if (lootTable == null || lootDropPrefab == null) return;

        var loot = lootTable.GetDroppedLoot();
        if (loot.Count == 0) return;

        GameObject drop = Instantiate(lootDropPrefab, (dropPointOverride != null ? dropPointOverride : dropPoint).position,Quaternion.identity);
        GameFeel.LootPop(drop);
        if (drop.TryGetComponent(out LootPickup lootPickup))
        {
            lootPickup.InitLoot(loot);
        }
    }
}
