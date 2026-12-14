using SceneManagment;
using UnityEngine;

public class SceneLoader : MonoBehaviour
{
    public void ExitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void RestartGame() => SceneTransitionManager.instance.ReloadScene();
}
