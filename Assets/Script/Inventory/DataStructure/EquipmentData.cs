using UnityEngine;

[CreateAssetMenu(fileName = "NewEquipment", menuName = "Inventory/Equipment")]
public class EquipmentData : ItemData
{   
    public float physicalResistance = 0f;
    public float fireResistance = 0f;
    public float lightningResistance = 0f;
    public float iceResistance = 0f;
    public override bool IsStackable => false;
}
