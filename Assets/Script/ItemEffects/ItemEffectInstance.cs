public class ItemEffectInstance
{
    private ScriptableItemEffect effect;

    public ItemEffectInstance(ScriptableItemEffect effect)
    {
        this.effect = effect;
    }

    public void Apply(PlayerStats stats) => effect.Apply(stats);
    public void Remove(PlayerStats stats) => effect.Remove(stats);
}
