using Mirror;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class GlassBridgeStepTrigger : MonoBehaviour
{
    [SerializeField] private GlassBridgePair pair;
    [SerializeField] private int platformIndex; // 0 = left, 1 = right

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;

        if (pair == null)
            pair = GetComponentInParent<GlassBridgePair>();
    }

    [ServerCallback]
    private void OnTriggerEnter(Collider other)
    {
        if (pair == null)
            return;

        ServerProcessing player = other.GetComponentInParent<ServerProcessing>();
        if (player == null)
            return;

        pair.ServerTryBreakByStep(platformIndex);
    }
}