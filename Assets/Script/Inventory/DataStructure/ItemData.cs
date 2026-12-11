using UnityEngine;
using System.Collections.Generic;

public enum EquipmentSlot
{
    Head, Chest, Legs, Boots, Amulet, PrimaryWeapon, SecondaryWeapon, Shield, Backpack //On rajoutera les armes à deux mains plus tard
}

[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item")] // permet de le voir dans unity en faisant clic droit
public class ItemData : ScriptableObject
{
    public string itemName;
    public List<ScriptableItemEffect> effects; // référence vers des effets à appliquer
    public Sprite icon;
    public EquipmentSlot validSlot;
    public virtual bool IsStackable => true;
}
