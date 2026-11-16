using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif




public class MainGameHandlerScript : MonoBehaviour
{
    public GameObject menuPanel;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }
    void Awake()
    {
        menuPanel = GameObject.Find("Menu_Panel");
        menuPanel.SetActive(false);
    }
    // Update is called once per frame
    void Update()
    {
        
    }
    public void ReturnToMainMenu()
    {
        SceneManager.LoadScene(0);
    }
    public void RestartGame()
    {
        SceneManager.LoadScene(1);
    }
    public void QuitGame()
    {
    #if UNITY_EDITOR
        
        UnityEditor.EditorApplication.isPlaying = false;
    #else
        Application.Quit();
    #endif
        
    }
    public void MenuPanel()
    {
        
        menuPanel.SetActive(true);
    }
    public void BackButton()
    {
        menuPanel.SetActive(false );
    }
}
