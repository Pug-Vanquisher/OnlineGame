using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class UIAudioManager : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip clickClip;
    [SerializeField][Range(0f, 1f)] private float volume = 1f;

    [Header("Optional")]
    [SerializeField] private bool includeInactiveButtons = true;

    private readonly Dictionary<Button, UnityAction> handlers = new();

    private void Reset()
    {
        audioSource = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        BindAllButtonsInScene();
    }

    private void OnDisable()
    {
        UnbindButtons();
    }

    private void BindAllButtonsInScene()
    {
        UnbindButtons();

        Button[] buttons = FindObjectsByType<Button>(
            includeInactiveButtons ? FindObjectsInactive.Include : FindObjectsInactive.Exclude,
            FindObjectsSortMode.None
        );

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null)
                continue;

            UnityAction action = PlayClick;
            button.onClick.AddListener(action);
            handlers[button] = action;
        }
    }

    private void UnbindButtons()
    {
        foreach (var pair in handlers)
        {
            if (pair.Key != null)
                pair.Key.onClick.RemoveListener(pair.Value);
        }

        handlers.Clear();
    }

    private void PlayClick()
    {
        if (audioSource == null || clickClip == null)
            return;

        audioSource.PlayOneShot(clickClip, volume);
    }
}