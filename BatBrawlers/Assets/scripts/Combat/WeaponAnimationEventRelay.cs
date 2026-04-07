using UnityEngine;

public class WeaponAnimationEventRelay : MonoBehaviour
{
    [SerializeField] private PlayerCombatSystem combatSystem;

    private void Reset()
    {
        combatSystem = GetComponentInParent<PlayerCombatSystem>();
    }

    public void AE_SwingWhoosh()
    {
        if (combatSystem != null)
            combatSystem.AnimEvent_SwingWhoosh();
    }

    public void AE_SwingHit()
    {
        if (combatSystem != null)
            combatSystem.AnimEvent_SwingHit();
    }

    public void AE_SwingEnd()
    {
        if (combatSystem != null)
            combatSystem.AnimEvent_SwingEnd();
    }

    public void AE_BlockStart()
    {
        if (combatSystem != null)
            combatSystem.AnimEvent_BlockStart();
    }

    public void AE_BlockEnd()
    {
        if (combatSystem != null)
            combatSystem.AnimEvent_BlockEnd();
    }
}