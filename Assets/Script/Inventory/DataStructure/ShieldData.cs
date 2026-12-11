using UnityEngine;

[CreateAssetMenu(fileName = "NewShield", menuName = "Inventory/Shield")]
public class ShieldData : ItemData
{

    public float damageReductionPercent = 0.8f;
    public override bool IsStackable => false;
}
