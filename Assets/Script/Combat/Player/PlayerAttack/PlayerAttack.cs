using UnityEngine;
using UnityEngine.InputSystem;

public abstract class PlayerAttack : ScriptableObject
{
    public string attackName;
    [HideInInspector] public InputAction inputAction;
    public float cooldown;
    public float enduranceUsed;
    public EquipmentSlot equipmentUsed;

    public abstract void Execute(GameObject player);
    public abstract void DoAttack(GameObject player);
    public abstract void FinishAttack(GameObject player);
}
