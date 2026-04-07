using UnityEngine;

public class LobbyPedestalManager : MonoBehaviour
{
    public static LobbyPedestalManager Instance { get; private set; }

    [SerializeField] private Transform[] pedestals;

    private void Awake()
    {
        Instance = this;
    }

    public Transform GetPedestal(int index)
    {
        if (pedestals == null || index < 0 || index >= pedestals.Length)
            return null;

        return pedestals[index];
    }
}