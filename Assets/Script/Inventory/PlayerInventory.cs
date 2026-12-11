using UnityEngine;
using System;
using System.Collections.Generic;

public class PlayerInventory : MonoBehaviour
{
    public int inventorySize = 36;

    private InventoryItem[] backpack;
    private Dictionary<EquipmentSlot, InventoryItem> equipped = new Dictionary<EquipmentSlot, InventoryItem>();
    public BoxInventory boxInventory;

    private InventoryUIManager uIManager;

    // Objet obtenu par le joueur (coffre, butin, récompense) : affiché par ItemReceivedFeed
    public static event Action<ItemData, int> ItemReceived;

    public void Init()
    {
        backpack = new InventoryItem[inventorySize];
        equipped = new Dictionary<EquipmentSlot, InventoryItem>();
        uIManager = FindFirstObjectByType<InventoryUIManager>();

        /*
        // Chargement initial d'objets pour test
        ItemData fireSword = Resources.Load<ItemData>("Items/Weapons/BasicSword");
        if (fireSword != null) AddItem(new InventoryItem(fireSword));

        ItemData sword = Resources.Load<ItemData>("Items/Weapons/BasicFireSword");
        if (sword != null) AddItem(new InventoryItem(sword));

        ItemData helmet = Resources.Load<ItemData>("Items/Helmets/BasicHelmet");
        if (helmet != null) AddItem(new InventoryItem(helmet));

        ItemData helmetBis = Resources.Load<ItemData>("Items/Helmets/RareHelmet");
        if (helmetBis != null) AddItem(new InventoryItem(helmetBis));

        ItemData amulet = Resources.Load<ItemData>("Items/Amulets/BasicAmulet");
        if (amulet != null) AddItem(new InventoryItem(amulet));
        ItemData amulet2 = Resources.Load<ItemData>("Items/Amulets/NoKnockBackAmulet");
        if (amulet2 != null) AddItem(new InventoryItem(amulet2));
        ItemData shield = Resources.Load<ItemData>("Items/Shields/BasicShield");
        if (shield != null) AddItem(new InventoryItem(shield));
        //ItemData armor = Resources.Load<ItemData>("Items/ChestArmors/BasicArmor");
        //if (armor != null) AddItem(new InventoryItem(armor));
        ItemData armor2 = Resources.Load<ItemData>("Items/ChestArmors/RareArmor");
        if (armor2 != null) AddItem(new InventoryItem(armor2));
        */
    }

    public void EquipItem(InventoryItem item, int slotIndex)
    {
        PlayerStats playerStats = GetComponent<PlayerStats>();
        var slot = item.itemData.validSlot;
        // Retire l'item du sac
        RemoveItem(item,slotIndex);

        // On range dans le sac l'item précédemment équipé
        UnequipItem(slot);

        // On remplace l'objet précédemment équipé
        equipped[slot] = item;
        if (item.itemData is ShieldData shield)
        {
            GetComponent<PlayerBlock>().enabled = true;
        }
        item.ApplyEffects(playerStats);

        //Mettre à jour l'UI
        uIManager.RefreshInventory();
    }

    public InventoryItem TryEquipUnequipItem(InventoryItem item, EquipmentSlot slot)
    {
        PlayerStats playerStats = GetComponent<PlayerStats>();
        equipped.TryGetValue(slot, out var equippedItem);
        if (equippedItem != null)
        {
            equippedItem.RemoveEffects(playerStats);
            if (equippedItem.itemData is ShieldData shield)
            {
                GetComponent<PlayerBlock>().enabled = false;
            }
        }
        if (item == null)
        {
            equipped.Remove(slot);
        }
        else
        {
            equipped[slot] = item;
            if (item.itemData is ShieldData shield)
            {
                GetComponent<PlayerBlock>().enabled = true;
            }
            item.ApplyEffects(playerStats);
        }
        return equippedItem;
    }

    public void UnequipItem(EquipmentSlot slot)
    {
        PlayerStats playerStats = GetComponent<PlayerStats>();
        if (equipped.ContainsKey(slot))
        {
            AddItem(equipped[slot]);
            equipped[slot].RemoveEffects(playerStats);
            if (equipped[slot].itemData is ShieldData shield)
            {
                GetComponent<PlayerBlock>().enabled = false;
            }
            equipped.Remove(slot);
        }
        uIManager.RefreshInventory();
    }

    // À utiliser quand le joueur obtient un objet ; AddItem seul sert aussi aux déplacements
    // internes (déséquiper, échanger...) qui ne doivent pas être annoncés
    public void ReceiveItem(ItemData data, int quantity = 1)
    {
        if (data == null || quantity <= 0) return;

        if (data.IsStackable)
        {
            AddItem(new InventoryItem(data, quantity));
        }
        else
        {
            // Un objet non empilable par case
            for (int i = 0; i < quantity; i++)
                AddItem(new InventoryItem(data, 1));
        }

        ItemReceived?.Invoke(data, quantity);
    }

    public void AddItem(InventoryItem item)
    {
        if (item.itemData.IsStackable)
        {
            // Si stackable, essaye de stacker
            for (int i = 0; i < backpack.Length; i++)
            {
                if (backpack[i] != null && backpack[i].itemData == item.itemData)
                {
                    backpack[i].quantity += item.quantity;
                    uIManager.RefreshInventory();
                    return;
                }
            }
        }

        // Sinon, place dans une case vide
        for (int i = 0; i < backpack.Length; i++)
        {
            if (backpack[i] == null)
            {
                backpack[i] = item;
                uIManager.RefreshInventory();
                return;
            }
        }

        Debug.LogWarning("Inventaire plein ! Stockage dans la box.");
        boxInventory.AddItem(item);
    }

    public void RemoveItem(InventoryItem item, int slotIndex)
    {
        if (backpack[slotIndex] != null)
        {
            backpack[slotIndex].quantity -= item.quantity;
            if (backpack[slotIndex].quantity <= 0)
            {
                backpack[slotIndex] = null;
            }
            uIManager.RefreshInventory();
        }
    }

    // Inventaire conservé à la mort ou repris d'une sauvegarde (GameProgress), après Init
    public void Restore(InventoryItem[] savedBackpack, Dictionary<EquipmentSlot, InventoryItem> savedEquipped)
    {
        for (int i = 0; i < savedBackpack.Length; i++)
        {
            if (savedBackpack[i] == null) continue;
            if (i < backpack.Length) backpack[i] = savedBackpack[i];
            else AddItem(savedBackpack[i]);
        }

        // Réapplique les effets des objets (bonus de stats, bouclier)
        foreach (var kvp in savedEquipped)
            TryEquipUnequipItem(kvp.Value, kvp.Key);

        if (uIManager != null) uIManager.RefreshInventory();
    }

    public InventoryItem[] GetBackpack()
    {
        return backpack;
    }

    public Dictionary<EquipmentSlot, InventoryItem> GetEquipped()
    {
        return equipped;
    }

}
