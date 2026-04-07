using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private ServerProcessing serverProcessing;
    [SerializeField] private Transform yawRoot;
    [SerializeField] private Transform headPitchRoot;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private AudioListener audioListener;

    [Header("Hide For Owner")]
    [SerializeField] private Renderer[] hideForOwner;

    [Header("Look")]
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float minPitch = -40f;
    [SerializeField] private float maxPitch = 90f;
    [SerializeField] private float remotePitchSmooth = 15f;

    private bool canReadInput;
    private float yaw;
    private float pitch;
    private float remotePitch;
    private bool uiInputBlocked;

    private void Reset()
    {
        serverProcessing = GetComponent<ServerProcessing>();
        yawRoot = transform;
    }

    public void SetupLocal(ServerProcessing server)
    {
        serverProcessing = server;
        canReadInput = true;

        if (yawRoot == null)
            yawRoot = transform;

        float startPitch = serverProcessing != null ? serverProcessing.SyncedPitch : 0f;
        SetViewInstant(NormalizeAngle(yawRoot.eulerAngles.y), startPitch);

        if (playerCamera != null)
            playerCamera.enabled = true;

        if (audioListener != null)
            audioListener.enabled = true;

        foreach (Renderer r in hideForOwner)
        {
            if (r != null)
                r.enabled = false;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void SetUiInputBlocked(bool blocked)
    {
        uiInputBlocked = blocked;

        if (blocked)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (canReadInput)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void SetupRemote(ServerProcessing server)
    {
        serverProcessing = server;
        canReadInput = false;

        if (playerCamera != null)
            playerCamera.enabled = false;

        if (audioListener != null)
            audioListener.enabled = false;

        remotePitch = serverProcessing != null ? serverProcessing.SyncedPitch : 0f;
        ApplyPitch(remotePitch);
    }

    private void LateUpdate()
    {
        if (serverProcessing == null)
            return;

        if (canReadInput)
        {
            if (uiInputBlocked)
                return;

            HandleLocalLook();
        }
        else
        {
            remotePitch = Mathf.Lerp(remotePitch, serverProcessing.SyncedPitch, remotePitchSmooth * Time.deltaTime);
            ApplyPitch(remotePitch);
        }
    }

    private void HandleLocalLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        yaw += mouseX;
        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        if (yawRoot != null)
            yawRoot.rotation = Quaternion.Euler(0f, yaw, 0f);

        ApplyPitch(pitch);

        serverProcessing.RequestLook(yaw, pitch);
    }

    public void SetViewInstant(float newYaw, float newPitch)
    {
        yaw = NormalizeAngle(newYaw);
        pitch = Mathf.Clamp(newPitch, minPitch, maxPitch);

        if (yawRoot != null)
            yawRoot.rotation = Quaternion.Euler(0f, yaw, 0f);

        ApplyPitch(pitch);
    }

    private void ApplyPitch(float value)
    {
        if (headPitchRoot != null)
            headPitchRoot.localRotation = Quaternion.Euler(value, 0f, 0f);
    }

    private float NormalizeAngle(float angle)
    {
        while (angle > 180f) angle -= 360f;
        while (angle < -180f) angle += 360f;
        return angle;
    }
}