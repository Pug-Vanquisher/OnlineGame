using Mirror;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class FinishZone : MonoBehaviour
{
    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    [ServerCallback]
    private void OnTriggerEnter(Collider other)
    {
        if (MatchFlowManager.Instance == null)
            return;

        if (MatchFlowManager.Instance.RoundEnded)
            return;

        ServerProcessing player = other.GetComponentInParent<ServerProcessing>();
        if (player == null)
            return;

        MatchFlowManager.Instance.ServerTryFinish(player);
    }
}