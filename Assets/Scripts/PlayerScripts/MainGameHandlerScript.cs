using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class MainGameHandlerScript : MonoBehaviour
{
    public GameObject menuPanel;

    private void Start()
    {
        if (menuPanel != null)
        {
            CloseMenuPanel();
        }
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
        if (menuPanel != null) menuPanel.SetActive(true);
    }

    public void CloseMenuPanel()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
    }
}