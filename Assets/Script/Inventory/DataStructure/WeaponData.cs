using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "Inventory/Weapon")]
public class WeaponData : ItemData
{
    public float baseDamage = 10f;
    public DamageType damageType = DamageType.Physical;
    public float knockback = 0f;
    public float weight = 10;
    public override bool IsStackable => false;
}
