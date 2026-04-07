using System.Collections;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MatchUiController : MonoBehaviour
{
    public static MatchUiController Instance { get; private set; }

    [Header("Objective UI")]
    [SerializeField] private GameObject objectiveRoot;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private float objectiveShowTime = 5f;
    [SerializeField] private string objectiveMessage = "Цель: добраться до финиша";

    [Header("Winner UI")]
    [SerializeField] private GameObject winnerRoot;
    [SerializeField] private TMP_Text winnerText;
    [SerializeField] private string winnerPrefix = "Победитель: ";

    [Header("Pause UI")]
    [SerializeField] private GameObject pauseMenuRoot;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private bool pauseOpened;
    private CharacterMover localMover;
    private CameraController localCameraController;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (objectiveRoot != null)
            objectiveRoot.SetActive(true);

        if (objectiveText != null)
            objectiveText.text = objectiveMessage;

        if (winnerRoot != null)
            winnerRoot.SetActive(false);

        if (pauseMenuRoot != null)
            pauseMenuRoot.SetActive(false);

        StartCoroutine(HideObjectiveRoutine());
        CacheLocalPlayerRefs();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            TogglePauseMenu();
    }

    private IEnumerator HideObjectiveRoutine()
    {
        yield return new WaitForSeconds(objectiveShowTime);

        if (objectiveRoot != null)
            objectiveRoot.SetActive(false);
    }

    private void CacheLocalPlayerRefs()
    {
        ServerProcessing[] players = FindObjectsOfType<ServerProcessing>();

        for (int i = 0; i < players.Length; i++)
        {
            if (!players[i].isLocalPlayer)
                continue;

            localMover = players[i].GetComponent<CharacterMover>();
            localCameraController = players[i].GetComponent<CameraController>();
            return;
        }
    }

    public void ShowWinner(string nickname)
    {
        if (winnerRoot != null)
            winnerRoot.SetActive(true);

        if (winnerText != null)
            winnerText.text = winnerPrefix + nickname;
    }

    public void TogglePauseMenu()
    {
        pauseOpened = !pauseOpened;

        if (pauseMenuRoot != null)
            pauseMenuRoot.SetActive(pauseOpened);

        ApplyPauseState(pauseOpened);
    }

    private void ApplyPauseState(bool paused)
    {
        if (localMover == null || localCameraController == null)
            CacheLocalPlayerRefs();

        if (localMover != null)
            localMover.SetUiInputBlocked(paused);

        if (localCameraController != null)
            localCameraController.SetUiInputBlocked(paused);

        if (paused)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void ExitToMenu()
    {
        NetworkManager manager = NetworkManager.singleton;

        if (manager != null)
            manager.offlineScene = mainMenuSceneName;

        if (NetworkServer.active && NetworkClient.isConnected)
        {
            manager.StopHost();
            return;
        }

        if (NetworkClient.isConnected)
        {
            manager.StopClient();
            return;
        }

        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}