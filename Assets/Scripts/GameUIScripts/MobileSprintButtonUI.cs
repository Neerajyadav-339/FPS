using UnityEngine;
using UnityEngine.UI;

public class MobileSprintButtonUI : MonoBehaviour
{
    [SerializeField] private Image buttonImage;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color activeSprintColor = new Color(1f, 0.78f, 0.2f, 1f);

    private void Awake()
    {
        if (buttonImage == null)
        {
            buttonImage = GetComponent<Image>();
        }
    }

    private void OnEnable()
    {
        PlayerMovementScript.OnAutoRunChanged += HandleAutoRunChanged;

        bool currentState = PlayerMovementScript.LocalInstance != null &&
                            PlayerMovementScript.LocalInstance.IsAutoRunning;
        HandleAutoRunChanged(currentState);
    }

    private void OnDisable()
    {
        PlayerMovementScript.OnAutoRunChanged -= HandleAutoRunChanged;
    }

    // Wire this to the Sprint UI Button's OnClick()
    public void OnSprintButtonClicked()
    {
        PlayerMovementScript.LocalInstance?.ToggleAutoRun();
    }

    private void HandleAutoRunChanged(bool isRunning)
    {
        if (buttonImage != null)
        {
            buttonImage.color = isRunning ? activeSprintColor : normalColor;
        }
    }
}
