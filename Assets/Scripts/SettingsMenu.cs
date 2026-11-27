using UnityEngine;
using UnityEngine.SceneManagement;

public class SettingsMenu : MonoBehaviour
{
    public GameObject settingsPanel;
    public string MainMenu = "MainMenu";

    public void OpenSettings()
    {
        settingsPanel.SetActive(true);
        Time.timeScale = 0f; 
    }

    public void ContinueGame()
    {
        settingsPanel.SetActive(false);
        Time.timeScale = 1f; 
    }

    public void QuitToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenu);
    }
}