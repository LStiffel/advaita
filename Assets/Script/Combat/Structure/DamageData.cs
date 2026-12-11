using UnityEngine;

public enum DamageType { Physical, Fire, Lightning, Ice }

[System.Serializable]
public class DamageData
{
    public float amount;
    public DamageType type;
    public float knockback;
    public GameObject source;

    public DamageData(float amount, DamageType type, GameObject source, float knockback = 0f)
    {
        this.amount = amount;
        this.type = type;
        this.source = source;
        this.knockback = knockback;
    }
}
