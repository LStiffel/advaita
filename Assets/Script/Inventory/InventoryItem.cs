using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class InventoryItem
{
    public ItemData itemData;
    public int quantity;
    private List<ItemEffectInstance> effectInstances;

    public InventoryItem(ItemData data, int quantity = 1)
    {
        this.itemData = data;
        this.quantity = quantity;
        effectInstances = new List<ItemEffectInstance>();
        foreach (var effect in data.effects)
        {
            effectInstances.Add(new ItemEffectInstance(effect));
        }
    }

    public void InitEffects()
    {
        if (itemData == null || itemData.effects == null)
            return;

        effectInstances = new List<ItemEffectInstance>();
        foreach (var effect in itemData.effects)
        {
            effectInstances.Add(new ItemEffectInstance(effect));
        }
    }

    public void ApplyEffects(PlayerStats stats)
    {
        foreach (var effect in effectInstances)
        {
            effect.Apply(stats);
        }
    }

    public void RemoveEffects(PlayerStats stats)
    {
        foreach (var effect in effectInstances)
        {
            effect.Remove(stats);
        }
    }
}
