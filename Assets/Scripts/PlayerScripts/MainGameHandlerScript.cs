using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class MainGameHandlerScript : MonoBehaviour
{
    public GameObject menuPanel;
    public GameObject settingsPanel;

    private void Start()
    {
        CloseAllPanels();
    }

    public void ReturnToMainMenu()
    {
        if (UnityServicesManager.Instance != null)
        {
            UnityServicesManager.Instance.LeaveSessionAndReturnToMenu();
        }
        else
        {
            SceneManager.LoadScene(0);
        }
    }

    public void RestartGame()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost)
        {
            NetworkManager.Singleton.SceneManager.LoadScene("FPS-Main", LoadSceneMode.Single);
        }
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void MenuPanel()
    {
        if (HUDLayoutManager.IsCustomizing)
            HUDLayoutManager.Instance?.CancelAndClose();

        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(true);
    }

    public void CloseMenuPanel()
    {
        CloseAllPanels();
    }

    public void OpenSettingsPanel()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    public void CloseSettingsPanel()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(true);
    }

    // Wire your "Customize Controls" button inside Settings_Panel to this
    public void OpenHUDCustomizePanel()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        HUDLayoutManager.Instance?.OpenCustomizeMode();
    }

    private void CloseAllPanels()
    {
        if (HUDLayoutManager.IsCustomizing)
            HUDLayoutManager.Instance?.CancelAndClose();

        if (menuPanel != null) menuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }
}