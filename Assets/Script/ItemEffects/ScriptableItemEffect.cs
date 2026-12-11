using UnityEngine;
public abstract class ScriptableItemEffect : ScriptableObject
{
    public abstract void Apply(PlayerStats stats);
    public abstract void Remove(PlayerStats stats);

    #if UNITY_EDITOR
    private void OnValidate()
    {
        //Debug.LogWarning($"[OnValidate] {name} a été modifié !");
    }
    #endif
}
