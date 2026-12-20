using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerControlsUIToggle : MonoBehaviour
{
    private const string PrefKey = "ShowPlayerControlsUI";

    [Header("Target")]
    [SerializeField] private GameObject playerControlsUI;

    [Header("Optional UI References (Use Toggle, Button, or Both)")]
    [SerializeField] private Toggle controlsToggle;
    [SerializeField] private TMP_Text buttonStatusText;

    [Header("Default Behavior")]
    [Tooltip("On first launch: ON for Android/mobile, OFF for PC/WebGL.")]
    [SerializeField] private bool autoHideOnDesktop = true;

    private CanvasGroup controlsCanvasGroup;
    private bool isVisible = true;

    public bool IsControlsVisible => isVisible;

    private void Awake()
    {
        if (playerControlsUI != null)
        {
            controlsCanvasGroup = playerControlsUI.GetComponent<CanvasGroup>();
            if (controlsCanvasGroup == null)
            {
                controlsCanvasGroup = playerControlsUI.AddComponent<CanvasGroup>();
            }
        }
    }

    private void Start()
    {
        bool defaultState = autoHideOnDesktop ? Application.isMobilePlatform : true;
        bool savedState = PlayerPrefs.HasKey(PrefKey)
            ? PlayerPrefs.GetInt(PrefKey, 1) == 1
            : defaultState;

        ApplyVisibility(savedState, savePreference: false);
    }

    // Wire to a UI Toggle's OnValueChanged (Dynamic bool)
    public void SetControlsVisible(bool visible)
    {
        ApplyVisibility(visible, savePreference: true);
    }

    // Wire to a UI Button's OnClick()
    public void ToggleControls()
    {
        ApplyVisibility(!isVisible, savePreference: true);
    }

    // Optional: wire to your Customize Controls button OnClick() so buttons aren't invisible while editing
    public void ShowControls()
    {
        ApplyVisibility(true, savePreference: true);
    }

    private void ApplyVisibility(bool visible, bool savePreference)
    {
        isVisible = visible;

        if (controlsCanvasGroup != null)
        {
            controlsCanvasGroup.alpha = visible ? 1f : 0f;
            controlsCanvasGroup.interactable = visible;
            controlsCanvasGroup.blocksRaycasts = visible;
        }

        if (controlsToggle != null)
        {
            controlsToggle.SetIsOnWithoutNotify(visible);
        }

        if (buttonStatusText != null)
        {
            buttonStatusText.text = visible ? "Touch Controls: ON" : "Touch Controls: OFF";
        }

        if (savePreference)
        {
            PlayerPrefs.SetInt(PrefKey, visible ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
