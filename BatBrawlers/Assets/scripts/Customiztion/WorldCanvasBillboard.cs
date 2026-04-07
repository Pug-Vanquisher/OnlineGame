using UnityEngine;

public class WorldCanvasBillboard : MonoBehaviour
{
    public enum BillboardMode
    {
        YAxisOnly,
        FullLook
    }

    [SerializeField] private BillboardMode mode = BillboardMode.YAxisOnly;

    [Tooltip("Если текст смотрит в обратную сторону, включи этот флаг.")]
    [SerializeField] private bool invertForward = false;

    private Camera cachedCamera;

    private void LateUpdate()
    {
        Camera cam = GetTargetCamera();
        if (cam == null)
            return;

        Vector3 direction;

        if (mode == BillboardMode.FullLook)
        {
            direction = transform.position - cam.transform.position;

            if (direction.sqrMagnitude < 0.0001f)
                return;

            if (invertForward)
                direction = -direction;

            transform.rotation = Quaternion.LookRotation(direction.normalized, cam.transform.up);
        }
        else
        {
            direction = transform.position - cam.transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.0001f)
                return;

            if (invertForward)
                direction = -direction;

            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }
    }

    private Camera GetTargetCamera()
    {
        if (cachedCamera != null && cachedCamera.isActiveAndEnabled)
            return cachedCamera;

        if (Camera.main != null && Camera.main.isActiveAndEnabled)
        {
            cachedCamera = Camera.main;
            return cachedCamera;
        }

        cachedCamera = FindFirstObjectByType<Camera>();
        return cachedCamera;
    }
}