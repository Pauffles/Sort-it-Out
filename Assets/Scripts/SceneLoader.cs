using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    public void LoadGameScene(string SampleScene)
    {
        SceneManager.LoadScene(SampleScene);
    }
}
