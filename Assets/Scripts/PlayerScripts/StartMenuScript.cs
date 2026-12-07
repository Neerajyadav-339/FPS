using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class StartMenuScript : MonoBehaviour
{
    public void StartGame()
    {
        if (UnityServicesManager.Instance != null)
        {
            UnityServicesManager.Instance.StartHostSession();
        }
        else
        {
            Debug.LogError("UnityServicesManager is missing from Scene 0 (Start-Menu)!");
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
}