using UnityEngine;
using UnityEngine.SceneManagement;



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
        if (Application.isEditor)
        {
            UnityEditor.EditorApplication.isPlaying = false;
        }
        else { 
            Application.Quit();
        }
        
    }
    public void MenuPanel()
    {
        
        menuPanel.SetActive(true);
    }
}
