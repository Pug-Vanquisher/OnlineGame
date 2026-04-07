using System.Collections;
using Mirror;
using UnityEngine;

public class GlassBridgePair : NetworkBehaviour
{
    [Header("Platforms")]
    [SerializeField] private Transform leftPlatform;
    [SerializeField] private Transform rightPlatform;

    [SerializeField] private Collider leftSolidCollider;
    [SerializeField] private Collider rightSolidCollider;

    [Header("Fall")]
    [SerializeField] private float fallDistance = 15f;
    [SerializeField] private float fallDuration = 0.18f;
    [SerializeField] private float startDelay = 0.02f;
    [SerializeField] private AnimationCurve fallCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Debug")]
    [SerializeField] private bool logChosenPlatform;

    [SyncVar] private int brokenPlatformIndex = -1; // 0 = left, 1 = right
    [SyncVar] private bool hasFallen;

    private Vector3 leftStartLocalPos;
    private Vector3 rightStartLocalPos;

    private Coroutine leftFallRoutine;
    private Coroutine rightFallRoutine;

    public int BrokenPlatformIndex => brokenPlatformIndex;
    public bool HasFallen => hasFallen;

    private void Awake()
    {
        if (leftPlatform != null)
            leftStartLocalPos = leftPlatform.localPosition;

        if (rightPlatform != null)
            rightStartLocalPos = rightPlatform.localPosition;
    }

    public override void OnStartServer()
    {
        base.OnStartServer();

        brokenPlatformIndex = Random.Range(0, 2);
        hasFallen = false;

        if (logChosenPlatform)
            Debug.Log($"[GlassBridgePair] {name} broken platform = {(brokenPlatformIndex == 0 ? "LEFT" : "RIGHT")}");
    }

    [Server]
    public void ServerTryBreakByStep(int steppedPlatformIndex)
    {
        if (hasFallen)
            return;

        if (steppedPlatformIndex != brokenPlatformIndex)
            return;

        hasFallen = true;

        RpcStartFall(steppedPlatformIndex);
    }

    [ClientRpc]
    private void RpcStartFall(int platformIndex)
    {
        if (platformIndex == 0)
        {
            if (leftSolidCollider != null)
                leftSolidCollider.enabled = false;

            if (leftFallRoutine != null)
                StopCoroutine(leftFallRoutine);

            if (leftPlatform != null)
                leftFallRoutine = StartCoroutine(FallRoutine(leftPlatform, leftStartLocalPos));
        }
        else
        {
            if (rightSolidCollider != null)
                rightSolidCollider.enabled = false;

            if (rightFallRoutine != null)
                StopCoroutine(rightFallRoutine);

            if (rightPlatform != null)
                rightFallRoutine = StartCoroutine(FallRoutine(rightPlatform, rightStartLocalPos));
        }
    }

    private IEnumerator FallRoutine(Transform target, Vector3 startLocalPosition)
    {
        if (startDelay > 0f)
            yield return new WaitForSeconds(startDelay);

        Vector3 endLocalPosition = startLocalPosition + Vector3.down * fallDistance;

        float safeDuration = Mathf.Max(0.01f, fallDuration);
        float elapsed = 0f;

        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);
            float curveT = fallCurve != null ? fallCurve.Evaluate(t) : t;

            target.localPosition = Vector3.LerpUnclamped(startLocalPosition, endLocalPosition, curveT);
            yield return null;
        }

        target.localPosition = endLocalPosition;
    }
}