using Mirror;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ArenaDeathZone : MonoBehaviour
{
    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    [ServerCallback]
    private void OnTriggerEnter(Collider other)
    {
        if (ArenaRoundManager.Instance == null)
            return;

        ServerProcessing player = other.GetComponentInParent<ServerProcessing>();
        if (player == null)
            return;

        ArenaRoundManager.Instance.ServerTryEliminatePlayer(player);
    }
}