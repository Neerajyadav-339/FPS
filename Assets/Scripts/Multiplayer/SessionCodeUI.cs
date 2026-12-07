using UnityEngine;
using TMPro;

public class SessionCodeUI : MonoBehaviour
{
    [SerializeField] private GameObject codePanel;
    [SerializeField] private TMP_Text codeText;
    [SerializeField] private string prefix = "Code: ";
    [SerializeField] private bool hideWhenEmpty = true;

    private void OnEnable()
    {
        if (UnityServicesManager.Instance != null)
        {
            UnityServicesManager.Instance.OnJoinCodeUpdated += UpdateDisplay;
            UpdateDisplay(UnityServicesManager.Instance.CurrentJoinCode);
        }
        else
        {
            UpdateDisplay(string.Empty);
        }
    }

    private void OnDisable()
    {
        if (UnityServicesManager.Instance != null)
        {
            UnityServicesManager.Instance.OnJoinCodeUpdated -= UpdateDisplay;
        }
    }

    private void UpdateDisplay(string joinCode)
    {
        bool hasCode = !string.IsNullOrWhiteSpace(joinCode);

        if (codePanel != null && hideWhenEmpty)
        {
            codePanel.SetActive(hasCode);
        }

        if (codeText != null)
        {
            codeText.text = hasCode ? prefix + joinCode : prefix + "---";
        }
    }

    // Optional: Wire a UI Button to this so Android users can copy the code with one tap
    public void CopyCodeToClipboard()
    {
        if (UnityServicesManager.Instance != null &&
            !string.IsNullOrWhiteSpace(UnityServicesManager.Instance.CurrentJoinCode))
        {
            GUIUtility.systemCopyBuffer = UnityServicesManager.Instance.CurrentJoinCode;
            Debug.Log("COPIED JOIN CODE: " + UnityServicesManager.Instance.CurrentJoinCode);
        }
    }
}