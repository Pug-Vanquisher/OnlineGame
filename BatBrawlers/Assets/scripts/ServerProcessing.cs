using Mirror;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(NetworkIdentity))]
[RequireComponent(typeof(NetworkTransformReliable))]
public class ServerProcessing : NetworkBehaviour
{
    [Header("Refs")]
    [SerializeField] private CharacterController controller;
    [SerializeField] private CharacterMover characterMover;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private PlayerCombatController combatController;
    [SerializeField] private PlayerCombatSystem combatSystem;
    [SerializeField] private PlayerNetworkAudio playerNetworkAudio;
    [SerializeField] private ArenaSpectatorView arenaSpectatorView;

    [Header("Visuals")]
    [Tooltip("Эти объекты будут скрываться при выбывании на арене")]
    [SerializeField] private GameObject[] visualsToHideOnRoundElimination;

    [Header("Move")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float jumpHeight = 1.6f;
    [SerializeField] private float gravity = -25f;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 12f;
    [SerializeField] private float dashDuration = 0.18f;
    [SerializeField] private float dashCooldown = 0.8f;

    [Header("Look")]
    [SerializeField] private float minPitch = -40f;
    [SerializeField] private float maxPitch = 90f;

    [Header("Knockback")]
    [SerializeField] private float knockbackDamping = 10f;

    [Header("Progress")]
    [SyncVar] private float syncedPitch;
    [SyncVar] private int activeCheckpointIndex = -1;
    [SyncVar] private int deathCount;
    [SyncVar] private int respawnCount;

    [Header("Arena")]
    [SyncVar(hook = nameof(OnRoundEliminatedChanged))]
    private bool isEliminatedForRound;

    private CheckpointManager checkpointManager;

    private float moveX;
    private float moveZ;
    private float yaw;
    private float pitch;

    private bool jumpRequested;
    private bool dashRequested;

    private float verticalVelocity;
    private float dashTimeLeft;
    private float nextDashReadyTime;
    private Vector3 dashDirection;

    private Vector3 externalHorizontalVelocity;

    public float SyncedPitch => syncedPitch;
    public int ActiveCheckpointIndex => activeCheckpointIndex;
    public int DeathCount => deathCount;
    public int RespawnCount => respawnCount;
    public bool IsEliminatedForRound => isEliminatedForRound;

    private void Reset()
    {
        controller = GetComponent<CharacterController>();
        characterMover = GetComponent<CharacterMover>();
        cameraController = GetComponent<CameraController>();
        combatController = GetComponent<PlayerCombatController>();
        combatSystem = GetComponent<PlayerCombatSystem>();
        playerNetworkAudio = GetComponent<PlayerNetworkAudio>();
        arenaSpectatorView = GetComponent<ArenaSpectatorView>();
    }

    public override void OnStartServer()
    {
        yaw = NormalizeAngle(transform.eulerAngles.y);
        pitch = Mathf.Clamp(syncedPitch, minPitch, maxPitch);
        checkpointManager = FindFirstObjectByType<CheckpointManager>();
        isEliminatedForRound = false;
    }

    public override void OnStartLocalPlayer()
    {
        if (cameraController != null)
            cameraController.SetupLocal(this);

        if (characterMover != null)
            characterMover.SetupLocal(this);
    }

    public override void OnStartClient()
    {
        if (!isLocalPlayer)
        {
            if (cameraController != null)
                cameraController.SetupRemote(this);

            if (characterMover != null)
                characterMover.SetupRemote(this);
        }

        if (!isServer && controller != null)
            controller.enabled = false;

        ApplyRoundEliminationVisualState(isEliminatedForRound);
    }

    public void RequestLook(float newYaw, float newPitch)
    {
        if (!isLocalPlayer)
            return;

        CmdLook(newYaw, newPitch);
    }

    public void RequestMove(float newMoveX, float newMoveZ, bool jumpPressed, bool dashPressed)
    {
        if (!isLocalPlayer)
            return;

        CmdMove(newMoveX, newMoveZ, jumpPressed, dashPressed);
    }

    [Command]
    private void CmdLook(float newYaw, float newPitch)
    {
        if (isEliminatedForRound)
            return;

        yaw = NormalizeAngle(newYaw);
        pitch = Mathf.Clamp(newPitch, minPitch, maxPitch);
    }

    [Command]
    private void CmdMove(float newMoveX, float newMoveZ, bool jumpPressed, bool dashPressed)
    {
        if (isEliminatedForRound)
            return;

        moveX = Mathf.Clamp(newMoveX, -1f, 1f);
        moveZ = Mathf.Clamp(newMoveZ, -1f, 1f);

        if (jumpPressed)
            jumpRequested = true;

        if (dashPressed)
            dashRequested = true;
    }

    [ServerCallback]
    private void Update()
    {
        SimulateMovement(Time.deltaTime);
    }

    [Server]
    private void SimulateMovement(float deltaTime)
    {
        if (isEliminatedForRound)
            return;

        if (controller == null || !controller.enabled)
            return;

        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        syncedPitch = pitch;

        bool grounded = controller.isGrounded;

        if (grounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        Vector3 moveDirection = transform.right * moveX + transform.forward * moveZ;

        if (moveDirection.sqrMagnitude > 1f)
            moveDirection.Normalize();

        if (jumpRequested && grounded)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

            if (playerNetworkAudio != null)
                playerNetworkAudio.ServerPlayShared(PlayerNetworkAudio.SharedSoundType.Jump);
        }

        jumpRequested = false;

        if (dashRequested)
        {
            if (Time.time >= nextDashReadyTime)
            {
                dashDirection = moveDirection.sqrMagnitude > 0.001f
                    ? moveDirection.normalized
                    : transform.forward;

                dashTimeLeft = dashDuration;
                nextDashReadyTime = Time.time + dashCooldown;

                if (playerNetworkAudio != null)
                    playerNetworkAudio.ServerPlayShared(PlayerNetworkAudio.SharedSoundType.Dash);
            }
        }

        dashRequested = false;

        Vector3 horizontalVelocity;

        if (dashTimeLeft > 0f)
        {
            horizontalVelocity = dashDirection * dashSpeed;
            dashTimeLeft -= deltaTime;
        }
        else
        {
            horizontalVelocity = moveDirection * moveSpeed;
        }

        horizontalVelocity += externalHorizontalVelocity;
        externalHorizontalVelocity = Vector3.Lerp(externalHorizontalVelocity, Vector3.zero, knockbackDamping * deltaTime);

        verticalVelocity += gravity * deltaTime;

        Vector3 finalVelocity = horizontalVelocity;
        finalVelocity.y = verticalVelocity;

        CollisionFlags flags = controller.Move(finalVelocity * deltaTime);

        if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            verticalVelocity = 0f;
    }

    [Server]
    public void ApplyKnockbackFrom(Vector3 attackerPosition, float horizontalForce, float upwardForce)
    {
        if (isEliminatedForRound)
            return;

        Vector3 away = transform.position - attackerPosition;
        away.y = 0f;

        if (away.sqrMagnitude < 0.0001f)
            away = -transform.forward;

        away.Normalize();

        externalHorizontalVelocity = away * horizontalForce;
        verticalVelocity = Mathf.Max(verticalVelocity, upwardForce);
        dashTimeLeft = 0f;
    }

    [Server]
    public void TryActivateCheckpoint(int checkpointIndex)
    {
        if (!EnsureCheckpointManager())
            return;

        if (!checkpointManager.IsValidIndex(checkpointIndex))
            return;

        if (checkpointIndex != activeCheckpointIndex + 1)
            return;

        activeCheckpointIndex = checkpointIndex;
    }

    [Server]
    public void HandleDeath()
    {
        deathCount++;
        respawnCount++;

        if (playerNetworkAudio != null)
            playerNetworkAudio.ServerPlayShared(PlayerNetworkAudio.SharedSoundType.Death);

        if (!EnsureCheckpointManager())
            return;

        if (activeCheckpointIndex < 0)
            activeCheckpointIndex = checkpointManager.FirstCheckpointIndex;

        Transform spawnPoint = checkpointManager.GetSpawnPoint(activeCheckpointIndex);
        if (spawnPoint == null)
            return;

        TeleportToCheckpoint(spawnPoint);
    }

    [Server]
    private void TeleportToCheckpoint(Transform spawnPoint)
    {
        if (controller != null)
            controller.enabled = false;

        transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);

        if (controller != null)
            controller.enabled = true;

        moveX = 0f;
        moveZ = 0f;
        jumpRequested = false;
        dashRequested = false;

        verticalVelocity = 0f;
        dashTimeLeft = 0f;
        externalHorizontalVelocity = Vector3.zero;

        yaw = NormalizeAngle(spawnPoint.eulerAngles.y);
        pitch = 0f;
        syncedPitch = 0f;

        if (connectionToClient != null)
            TargetSyncRespawnView(connectionToClient, yaw, pitch);
    }

    [Server]
    public void ServerEliminateForRound()
    {
        if (isEliminatedForRound)
            return;

        isEliminatedForRound = true;

        moveX = 0f;
        moveZ = 0f;
        jumpRequested = false;
        dashRequested = false;
        dashTimeLeft = 0f;
        verticalVelocity = 0f;
        externalHorizontalVelocity = Vector3.zero;

        if (controller != null)
            controller.enabled = false;

        TargetSetRoundEliminated(connectionToClient, true);
    }

    [Server]
    public void ServerReviveForRound(Transform spawnPoint)
    {
        isEliminatedForRound = false;

        if (controller != null)
            controller.enabled = false;

        if (spawnPoint != null)
            transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);

        if (controller != null)
            controller.enabled = true;

        moveX = 0f;
        moveZ = 0f;
        jumpRequested = false;
        dashRequested = false;
        dashTimeLeft = 0f;
        verticalVelocity = 0f;
        externalHorizontalVelocity = Vector3.zero;

        yaw = NormalizeAngle(transform.eulerAngles.y);
        pitch = 0f;
        syncedPitch = 0f;

        if (connectionToClient != null)
        {
            TargetSyncRespawnView(connectionToClient, yaw, pitch);
            TargetSetRoundEliminated(connectionToClient, false);
        }
    }

    [TargetRpc]
    private void TargetSetRoundEliminated(NetworkConnectionToClient target, bool eliminated)
    {
        if (characterMover != null)
            characterMover.SetUiInputBlocked(eliminated);

        if (cameraController != null)
            cameraController.SetUiInputBlocked(eliminated);

        if (combatController != null)
            combatController.enabled = !eliminated;

        if (arenaSpectatorView != null)
            arenaSpectatorView.SetSpectatorMode(eliminated);
    }

    [TargetRpc]
    private void TargetSyncRespawnView(NetworkConnectionToClient target, float newYaw, float newPitch)
    {
        if (cameraController != null)
            cameraController.SetViewInstant(newYaw, newPitch);
    }

    private void OnRoundEliminatedChanged(bool oldValue, bool newValue)
    {
        ApplyRoundEliminationVisualState(newValue);
    }

    private void ApplyRoundEliminationVisualState(bool eliminated)
    {
        if (visualsToHideOnRoundElimination == null)
            return;

        for (int i = 0; i < visualsToHideOnRoundElimination.Length; i++)
        {
            if (visualsToHideOnRoundElimination[i] != null)
                visualsToHideOnRoundElimination[i].SetActive(!eliminated);
        }
    }

    [Server]
    private bool EnsureCheckpointManager()
    {
        if (checkpointManager == null)
            checkpointManager = FindFirstObjectByType<CheckpointManager>();

        return checkpointManager != null && checkpointManager.Count > 0;
    }

    [Server]
    public void ServerPlaceAtSpawnPoint(Transform spawnPoint)
    {
        if (spawnPoint == null)
            return;

        if (controller != null)
            controller.enabled = false;

        transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);

        if (controller != null)
            controller.enabled = true;

        moveX = 0f;
        moveZ = 0f;
        jumpRequested = false;
        dashRequested = false;
        dashTimeLeft = 0f;
        verticalVelocity = 0f;
        externalHorizontalVelocity = Vector3.zero;

        yaw = NormalizeAngle(transform.eulerAngles.y);
        pitch = 0f;
        syncedPitch = 0f;

        if (connectionToClient != null)
            TargetSyncRespawnView(connectionToClient, yaw, pitch);
    }

    private float NormalizeAngle(float angle)
    {
        while (angle > 180f) angle -= 360f;
        while (angle < -180f) angle += 360f;
        return angle;
    }
}