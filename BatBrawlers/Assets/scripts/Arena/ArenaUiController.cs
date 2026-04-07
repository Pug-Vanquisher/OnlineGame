using System.Collections;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ArenaUiController : MonoBehaviour
{
    public static ArenaUiController Instance { get; private set; }

    [Header("Round Winner UI")]
    [SerializeField] private GameObject roundWinnerRoot;
    [SerializeField] private TMP_Text roundWinnerText;

    [Header("Match Winner UI")]
    [SerializeField] private GameObject matchWinnerRoot;
    [SerializeField] private TMP_Text matchWinnerText;

    [Header("Arena HUD")]
    [SerializeField] private TMP_Text roundCounterText;
    [SerializeField] private TMP_Text scoreBoardText;
    [SerializeField] private string roundPrefix = "Раунд ";

    [Header("Pause UI")]
    [SerializeField] private GameObject pauseMenuRoot;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Timing")]
    [SerializeField] private float roundMessageShowTime = 3f;

    private Coroutine roundRoutine;
    private bool pauseOpened;

    private CharacterMover localMover;
    private CameraController localCameraController;
    private PlayerCombatController localCombatController;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (roundWinnerRoot != null)
            roundWinnerRoot.SetActive(false);

        if (matchWinnerRoot != null)
            matchWinnerRoot.SetActive(false);

        if (pauseMenuRoot != null)
            pauseMenuRoot.SetActive(false);

        CacheLocalPlayerRefs();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            TogglePauseMenu();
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
            localCombatController = players[i].GetComponent<PlayerCombatController>();
            return;
        }
    }

    public void UpdateHud(int round, string scoreboard)
    {
        if (roundCounterText != null)
            roundCounterText.text = $"{roundPrefix}{round}";

        if (scoreBoardText != null)
            scoreBoardText.text = scoreboard;
    }

    public void ShowRoundWinner(string nickname)
    {
        if (roundRoutine != null)
            StopCoroutine(roundRoutine);

        roundRoutine = StartCoroutine(ShowRoundWinnerRoutine(nickname));
    }

    public void ShowMatchWinner(string nickname)
    {
        if (matchWinnerRoot != null)
            matchWinnerRoot.SetActive(true);

        if (matchWinnerText != null)
            matchWinnerText.text = $"Матч выиграл: {nickname}";
    }

    private IEnumerator ShowRoundWinnerRoutine(string nickname)
    {
        if (roundWinnerRoot != null)
            roundWinnerRoot.SetActive(true);

        if (roundWinnerText != null)
            roundWinnerText.text = $"Раунд выиграл: {nickname}";

        yield return new WaitForSeconds(roundMessageShowTime);

        if (roundWinnerRoot != null)
            roundWinnerRoot.SetActive(false);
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
        if (localMover == null || localCameraController == null || localCombatController == null)
            CacheLocalPlayerRefs();

        if (localMover != null)
            localMover.SetUiInputBlocked(paused);

        if (localCameraController != null)
            localCameraController.SetUiInputBlocked(paused);

        if (localCombatController != null)
            localCombatController.enabled = !paused;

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