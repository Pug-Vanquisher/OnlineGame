using UnityEngine;

public class PlayerCombatController : MonoBehaviour
{
    [SerializeField] private PlayerCombatSystem combatSystem;
    [SerializeField] private KeyCode inspectKey = KeyCode.R;

    private void Reset()
    {
        combatSystem = GetComponent<PlayerCombatSystem>();
    }

    private void Update()
    {
        if (combatSystem == null || !combatSystem.isLocalPlayer)
            return;

        if (Input.GetMouseButtonDown(0))
            combatSystem.RequestAttack();

        if (Input.GetMouseButtonDown(1))
            combatSystem.RequestBlock();

        if (Input.GetKeyDown(inspectKey))
            combatSystem.RequestInspect();
    }
}