using System.Collections;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class PlayerCombatSystem : NetworkBehaviour
{
    private enum CombatActionType
    {
        Attack = 0,
        Inspect = 1,
        Block = 2
    }

    [Header("Refs")]
    [SerializeField] private Animator weaponAnimator;
    [SerializeField] private PlayerNetworkAudio playerNetworkAudio;
    [SerializeField] private ServerProcessing serverProcessing;

    [Header("Attack Hitbox")]
    [SerializeField] private Transform hitBoxPoint;
    [SerializeField] private Vector3 hitBoxSize = new Vector3(1.2f, 1f, 1.4f);
    [SerializeField] private LayerMask hitMask = ~0;
    [SerializeField] private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;

    [Header("Hit Forces")]
    [SerializeField] private float hitHorizontalForce = 8f;
    [SerializeField] private float hitUpwardForce = 4.5f;

    [Header("Block")]
    [SerializeField][Range(0f, 360f)] private float blockTotalAngle = 140f;

    [Header("Scream")]
    [SerializeField] private float screamDelay = 0.5f;

    [Header("Animator Params")]
    [SerializeField] private string attackTriggerName = "Attack";
    [SerializeField] private string inspectTriggerName = "Inspect";
    [SerializeField] private string blockTriggerName = "Block";
    [SerializeField] private string canCancelAttackBoolName = "CanCancelAttack";
    [SerializeField] private string blockWindowActiveBoolName = "BlockWindowActive";

    [Header("Debug")]
    [SerializeField] private int overlapBufferSize = 8;

    private Collider[] overlapResults;
    private readonly HashSet<PlayerCombatSystem> uniqueTargets = new HashSet<PlayerCombatSystem>();

    private int attackTriggerHash;
    private int inspectTriggerHash;
    private int blockTriggerHash;
    private int canCancelAttackHash;
    private int blockWindowActiveHash;

    private bool isAttackInProgress;
    private bool canCancelAttack;
    private bool isBlockAnimationPlaying;
    private bool isBlockWindowActive;

    private Coroutine screamCoroutine;

    private void Awake()
    {
        overlapResults = new Collider[Mathf.Max(1, overlapBufferSize)];

        attackTriggerHash = Animator.StringToHash(attackTriggerName);
        inspectTriggerHash = Animator.StringToHash(inspectTriggerName);
        blockTriggerHash = Animator.StringToHash(blockTriggerName);
        canCancelAttackHash = Animator.StringToHash(canCancelAttackBoolName);
        blockWindowActiveHash = Animator.StringToHash(blockWindowActiveBoolName);
    }

    private void Reset()
    {
        weaponAnimator = GetComponentInChildren<Animator>();
        playerNetworkAudio = GetComponent<PlayerNetworkAudio>();
        serverProcessing = GetComponent<ServerProcessing>();
    }

    public void RequestAttack()
    {
        if (!isLocalPlayer)
            return;

        CmdRequestAttack();
    }

    public void RequestInspect()
    {
        if (!isLocalPlayer)
            return;

        CmdRequestInspect();
    }

    public void RequestBlock()
    {
        if (!isLocalPlayer)
            return;

        CmdRequestBlock();
    }

    [Command]
    private void CmdRequestAttack()
    {
        ServerTryAttack();
    }

    [Command]
    private void CmdRequestInspect()
    {
        ServerTryInspect();
    }

    [Command]
    private void CmdRequestBlock()
    {
        ServerTryBlock();
    }

    [Server]
    private void ServerTryAttack()
    {
        if (serverProcessing != null && serverProcessing.IsEliminatedForRound)
            return;

        if (isBlockAnimationPlaying)
            return;

        if (isAttackInProgress)
            return;

        isAttackInProgress = true;
        canCancelAttack = true;

        ServerSyncCanCancelAttack(true);
        ServerSyncBlockWindow(false);

        RpcPlayAction((int)CombatActionType.Attack);
    }

    [Server]
    private void ServerTryInspect()
    {
        if (serverProcessing != null && serverProcessing.IsEliminatedForRound)
            return;

        if (isBlockAnimationPlaying)
            return;

        if (isAttackInProgress && !canCancelAttack)
            return;

        if (isAttackInProgress && canCancelAttack)
            ServerCancelAttackState();

        RpcPlayAction((int)CombatActionType.Inspect);
    }

    [Server]
    private void ServerTryBlock()
    {
        if (serverProcessing != null && serverProcessing.IsEliminatedForRound)
            return;

        if (isBlockAnimationPlaying)
            return;

        if (isAttackInProgress && !canCancelAttack)
            return;

        if (isAttackInProgress && canCancelAttack)
            ServerCancelAttackState();

        isBlockAnimationPlaying = true;
        isBlockWindowActive = false;

        ServerSyncCanCancelAttack(false);
        ServerSyncBlockWindow(false);

        RpcPlayAction((int)CombatActionType.Block);
    }

    [Server]
    private void ServerCancelAttackState()
    {
        isAttackInProgress = false;
        canCancelAttack = false;
        ServerSyncCanCancelAttack(false);
    }

    public void AnimEvent_SwingWhoosh()
    {
        if (!isServer)
            return;

        if (!isAttackInProgress)
            return;

        if (playerNetworkAudio != null)
            playerNetworkAudio.ServerPlayShared(PlayerNetworkAudio.SharedSoundType.Attack);
    }

    public void AnimEvent_SwingHit()
    {
        if (!isServer)
            return;

        if (!isAttackInProgress)
            return;

        canCancelAttack = false;
        ServerSyncCanCancelAttack(false);

        ServerPerformHitCheck();
    }

    public void AnimEvent_SwingEnd()
    {
        if (!isServer)
            return;

        isAttackInProgress = false;
        canCancelAttack = false;
        ServerSyncCanCancelAttack(false);
    }

    public void AnimEvent_BlockStart()
    {
        if (!isServer)
            return;

        if (!isBlockAnimationPlaying)
            return;

        isBlockWindowActive = true;
        ServerSyncBlockWindow(true);
    }

    public void AnimEvent_BlockEnd()
    {
        if (!isServer)
            return;

        isBlockWindowActive = false;
        isBlockAnimationPlaying = false;
        ServerSyncBlockWindow(false);
    }

    [Server]
    private void ServerPerformHitCheck()
    {
        if (hitBoxPoint == null)
            return;

        uniqueTargets.Clear();

        int count = Physics.OverlapBoxNonAlloc(
            hitBoxPoint.position,
            hitBoxSize * 0.5f,
            overlapResults,
            hitBoxPoint.rotation,
            hitMask,
            triggerInteraction
        );

        for (int i = 0; i < count; i++)
        {
            Collider col = overlapResults[i];
            if (col == null)
                continue;

            PlayerCombatSystem target = col.GetComponentInParent<PlayerCombatSystem>();
            if (target == null)
                continue;

            if (target == this)
                continue;

            if (!uniqueTargets.Add(target))
                continue;

            if (target.serverProcessing != null && target.serverProcessing.IsEliminatedForRound)
                continue;

            target.ServerReceiveAttack(this);
        }
    }

    [Server]
    public void ServerReceiveAttack(PlayerCombatSystem attacker)
    {
        if (attacker == null || attacker == this)
            return;

        if (serverProcessing != null && serverProcessing.IsEliminatedForRound)
            return;

        if (attacker.serverProcessing != null && attacker.serverProcessing.IsEliminatedForRound)
            return;

        if (ServerIsSuccessfulBlock(attacker.transform.position))
        {
            if (playerNetworkAudio != null)
                playerNetworkAudio.ServerPlayShared(PlayerNetworkAudio.SharedSoundType.Block);

            return;
        }

        if (playerNetworkAudio != null)
            playerNetworkAudio.ServerPlayShared(PlayerNetworkAudio.SharedSoundType.Hit);

        if (serverProcessing != null)
            serverProcessing.ApplyKnockbackFrom(attacker.transform.position, attacker.hitHorizontalForce, attacker.hitUpwardForce);

        if (screamCoroutine != null)
            StopCoroutine(screamCoroutine);

        screamCoroutine = StartCoroutine(ServerPlayDelayedScream());
    }

    [Server]
    private bool ServerIsSuccessfulBlock(Vector3 attackerWorldPosition)
    {
        if (!isBlockWindowActive)
            return false;

        Vector3 toAttacker = attackerWorldPosition - transform.position;
        toAttacker.y = 0f;

        if (toAttacker.sqrMagnitude < 0.0001f)
            return true;

        float halfAngle = Mathf.Clamp(blockTotalAngle, 0f, 360f) * 0.5f;
        float angle = Vector3.Angle(transform.forward, toAttacker.normalized);

        return angle <= halfAngle;
    }

    [Server]
    private IEnumerator ServerPlayDelayedScream()
    {
        yield return new WaitForSeconds(screamDelay);

        if (playerNetworkAudio != null)
            playerNetworkAudio.ServerPlayShared(PlayerNetworkAudio.SharedSoundType.Scream);

        screamCoroutine = null;
    }

    [ClientRpc]
    private void RpcPlayAction(int actionValue)
    {
        if (weaponAnimator == null)
            return;

        ResetAnimatorTriggers();

        CombatActionType action = (CombatActionType)actionValue;

        switch (action)
        {
            case CombatActionType.Attack:
                weaponAnimator.SetTrigger(attackTriggerHash);
                break;

            case CombatActionType.Inspect:
                weaponAnimator.SetTrigger(inspectTriggerHash);
                break;

            case CombatActionType.Block:
                weaponAnimator.SetTrigger(blockTriggerHash);
                break;
        }
    }

    [Server]
    private void ServerSyncCanCancelAttack(bool value)
    {
        canCancelAttack = value;
        RpcSetCanCancelAttack(value);
    }

    [Server]
    private void ServerSyncBlockWindow(bool value)
    {
        isBlockWindowActive = value;
        RpcSetBlockWindow(value);
    }

    [ClientRpc]
    private void RpcSetCanCancelAttack(bool value)
    {
        if (weaponAnimator == null)
            return;

        weaponAnimator.SetBool(canCancelAttackHash, value);
    }

    [ClientRpc]
    private void RpcSetBlockWindow(bool value)
    {
        if (weaponAnimator == null)
            return;

        weaponAnimator.SetBool(blockWindowActiveHash, value);
    }

    private void ResetAnimatorTriggers()
    {
        if (weaponAnimator == null)
            return;

        weaponAnimator.ResetTrigger(attackTriggerHash);
        weaponAnimator.ResetTrigger(inspectTriggerHash);
        weaponAnimator.ResetTrigger(blockTriggerHash);
    }

    private void OnDrawGizmosSelected()
    {
        if (hitBoxPoint == null)
            return;

        Gizmos.color = Color.red;
        Matrix4x4 oldMatrix = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(hitBoxPoint.position, hitBoxPoint.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, hitBoxSize);
        Gizmos.matrix = oldMatrix;
    }
}