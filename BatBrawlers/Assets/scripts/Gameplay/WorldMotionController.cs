using Mirror;
using UnityEngine;

public class WorldMotionController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private bool moveEnabled = true;

    [Tooltip("Локальная ось движения. Примеры: (1,0,0), (0,1,0), (0,0,1)")]
    [SerializeField] private Vector3 localMoveAxis = Vector3.right;

    [SerializeField] private float moveDistance = 3f;
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float returnSpeed = 2f;

    [Tooltip("Сколько ждать в стартовой точке перед движением к цели")]
    [SerializeField] private float waitAtStart = 0f;

    [Tooltip("Сколько ждать в конечной точке перед возвратом")]
    [SerializeField] private float waitAtEnd = 0f;

    [Tooltip("Через сколько секунд после запуска сцены объект начнёт двигаться/вращаться")]
    [SerializeField] private float startDelay = 0f;

    [Header("Rotation")]
    [SerializeField] private bool rotateEnabled = false;

    [Tooltip("Скорость вращения по локальным осям в градусах в секунду")]
    [SerializeField] private Vector3 localRotationSpeed = new Vector3(0f, 90f, 0f);

    [Header("Debug")]
    [SerializeField] private bool drawGizmos = true;

    private Vector3 initialLocalPosition;
    private Quaternion initialLocalRotation;

    private void Awake()
    {
        initialLocalPosition = transform.localPosition;
        initialLocalRotation = transform.localRotation;
    }

    private void Update()
    {
        double syncedTime = GetSharedTime();
        double elapsed = syncedTime - startDelay;

        if (elapsed < 0.0)
        {
            transform.localPosition = initialLocalPosition;
            transform.localRotation = initialLocalRotation;
            return;
        }

        if (moveEnabled)
            ApplyMovement((float)elapsed);
        else
            transform.localPosition = initialLocalPosition;

        if (rotateEnabled)
            ApplyRotation((float)elapsed);
        else
            transform.localRotation = initialLocalRotation;
    }

    private void ApplyMovement(float elapsed)
    {
        if (moveDistance <= 0f)
        {
            transform.localPosition = initialLocalPosition;
            return;
        }

        Vector3 axis = localMoveAxis;
        if (axis.sqrMagnitude < 0.0001f)
        {
            transform.localPosition = initialLocalPosition;
            return;
        }

        axis.Normalize();

        float safeMoveSpeed = Mathf.Max(0.0001f, moveSpeed);
        float safeReturnSpeed = Mathf.Max(0.0001f, returnSpeed);

        float moveDuration = moveDistance / safeMoveSpeed;
        float returnDuration = moveDistance / safeReturnSpeed;

        float cycleDuration = waitAtStart + moveDuration + waitAtEnd + returnDuration;
        if (cycleDuration <= 0f)
        {
            transform.localPosition = initialLocalPosition;
            return;
        }

        float t = Mathf.Repeat(elapsed, cycleDuration);

        float currentDistance;

        if (t < waitAtStart)
        {
            currentDistance = 0f;
        }
        else if (t < waitAtStart + moveDuration)
        {
            currentDistance = (t - waitAtStart) * safeMoveSpeed;
        }
        else if (t < waitAtStart + moveDuration + waitAtEnd)
        {
            currentDistance = moveDistance;
        }
        else
        {
            float returnTime = t - waitAtStart - moveDuration - waitAtEnd;
            currentDistance = moveDistance - returnTime * safeReturnSpeed;
        }

        currentDistance = Mathf.Clamp(currentDistance, 0f, moveDistance);

        // Важно:
        // движение идёт вдоль ОСИ ОБЪЕКТА в его стартовом повороте,
        // а не вдоль текущего поворота во время вращения.
        Vector3 offsetInParentSpace = initialLocalRotation * axis * currentDistance;
        transform.localPosition = initialLocalPosition + offsetInParentSpace;
    }

    private void ApplyRotation(float elapsed)
    {
        Quaternion deltaRotation = Quaternion.Euler(localRotationSpeed * elapsed);
        transform.localRotation = initialLocalRotation * deltaRotation;
    }

    private double GetSharedTime()
    {
        if (NetworkServer.active || NetworkClient.isConnected)
            return NetworkTime.time;

        return Time.timeAsDouble;
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawGizmos || !moveEnabled)
            return;

        Vector3 axis = localMoveAxis;
        if (axis.sqrMagnitude < 0.0001f)
            return;

        axis.Normalize();

        Transform parent = transform.parent;

        Vector3 startWorldPos;
        Quaternion baseLocalRotation;

        if (Application.isPlaying)
        {
            startWorldPos = parent != null
                ? parent.TransformPoint(initialLocalPosition)
                : initialLocalPosition;

            baseLocalRotation = initialLocalRotation;
        }
        else
        {
            startWorldPos = transform.position;
            baseLocalRotation = transform.localRotation;
        }

        Vector3 endOffsetInParentSpace = baseLocalRotation * axis * moveDistance;
        Vector3 endWorldPos = parent != null
            ? parent.TransformPoint((Application.isPlaying ? initialLocalPosition : transform.localPosition) + endOffsetInParentSpace)
            : startWorldPos + endOffsetInParentSpace;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(startWorldPos, endWorldPos);
        Gizmos.DrawWireSphere(startWorldPos, 0.12f);
        Gizmos.DrawWireSphere(endWorldPos, 0.12f);
    }
}