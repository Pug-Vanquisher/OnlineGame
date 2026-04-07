using UnityEngine;

public class CharacterMover : MonoBehaviour
{
    [SerializeField] private ServerProcessing serverProcessing;

    private bool canReadInput;
    private bool uiInputBlocked;

    private void Reset()
    {
        serverProcessing = GetComponent<ServerProcessing>();
    }

    public void SetupLocal(ServerProcessing server)
    {
        serverProcessing = server;
        canReadInput = true;
    }

    public void SetUiInputBlocked(bool blocked)
    {
        uiInputBlocked = blocked;
    }

    public void SetupRemote(ServerProcessing server)
    {
        serverProcessing = server;
        canReadInput = false;
    }

    private void Update()
    {
        if (!canReadInput || uiInputBlocked || serverProcessing == null)
            return;

        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");

        bool jumpPressed = Input.GetButtonDown("Jump");
        bool dashPressed = Input.GetKeyDown(KeyCode.E);

        serverProcessing.RequestMove(moveX, moveZ, jumpPressed, dashPressed);
    }
}