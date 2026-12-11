using UnityEngine;

[CreateAssetMenu(menuName = "ItemEffects/ForcedKnockback")]
public class ForcedKnockbackEffectSO : ScriptableItemEffect
{
    public float value;
    public override void Apply(PlayerStats stats)
    {
        stats.SetKnockback(value);
    }

    public override void Remove(PlayerStats stats)
    {
        stats.SetKnockback(-1);
    }
}
