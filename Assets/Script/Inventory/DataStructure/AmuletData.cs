using UnityEngine;

[CreateAssetMenu(fileName = "NewAmulet", menuName = "Inventory/Amulet")]
public class AmuletData : ItemData
{
    public override bool IsStackable => false;
}
