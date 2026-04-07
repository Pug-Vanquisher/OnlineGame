using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuCustomizationController : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private PlayerAppearance previewAppearance;
    [SerializeField] private TMP_InputField nicknameInput;

    [Header("Optional")]
    [SerializeField] private string playSceneName = "";

    private CustomizationData currentData;
    private bool initialized;

    private void Awake()
    {
        BindInput();
        LoadAndApply();
        initialized = true;
    }

    private void OnDestroy()
    {
        UnbindInput();
    }

    private void BindInput()
    {
        if (nicknameInput == null)
            return;

        nicknameInput.onValueChanged.AddListener(OnNicknameInputValueChanged);
        nicknameInput.onEndEdit.AddListener(OnNicknameInputEndEdit);
    }

    private void UnbindInput()
    {
        if (nicknameInput == null)
            return;

        nicknameInput.onValueChanged.RemoveListener(OnNicknameInputValueChanged);
        nicknameInput.onEndEdit.RemoveListener(OnNicknameInputEndEdit);
    }

    private void LoadAndApply()
    {
        currentData = LocalCustomizationStorage.Load();

        if (previewAppearance != null)
            currentData = previewAppearance.Normalize(currentData);

        LocalCustomizationStorage.Save(currentData);
        ApplyToUIAndPreview();
    }

    private void ApplyToUIAndPreview()
    {
        if (nicknameInput != null)
            nicknameInput.SetTextWithoutNotify(currentData.Nickname);

        if (previewAppearance != null)
            previewAppearance.ApplyAppearance(currentData);
    }

    private void SaveAndRefresh()
    {
        if (previewAppearance != null)
            currentData = previewAppearance.Normalize(currentData);
        else if (string.IsNullOrWhiteSpace(currentData.Nickname))
            currentData.Nickname = LocalCustomizationStorage.DefaultNickname;
        else
            currentData.Nickname = currentData.Nickname.Trim();

        LocalCustomizationStorage.Save(currentData);
        ApplyToUIAndPreview();
    }

    private void SaveNicknameOnly()
    {
        if (string.IsNullOrWhiteSpace(currentData.Nickname))
            currentData.Nickname = LocalCustomizationStorage.DefaultNickname;
        else
            currentData.Nickname = currentData.Nickname.Trim();

        LocalCustomizationStorage.Save(currentData);

        if (nicknameInput != null)
            nicknameInput.SetTextWithoutNotify(currentData.Nickname);
    }

    private void OnNicknameInputValueChanged(string value)
    {
        if (!initialized)
            return;

        currentData.Nickname = value;
        SaveNicknameOnly();
    }

    private void OnNicknameInputEndEdit(string value)
    {
        if (!initialized)
            return;

        currentData.Nickname = value;
        SaveNicknameOnly();
    }

    public void SelectPrimary(int index)
    {
        currentData.PrimaryIndex = index;
        SaveAndRefresh();
    }

    public void SelectSecondary(int index)
    {
        currentData.SecondaryIndex = index;
        SaveAndRefresh();
    }

    public void SelectFace(int index)
    {
        currentData.FaceIndex = index;
        SaveAndRefresh();
    }

    public void LoadPlayScene()
    {
        if (!string.IsNullOrWhiteSpace(playSceneName))
            SceneManager.LoadScene(playSceneName);
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}