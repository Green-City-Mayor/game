using SceneManagment;
using UnityEngine;

public class SceneLoader : MonoBehaviour
{
    public void ExitGame() => Application.Quit();

    public void RestartGame() => SceneTransitionManager.instance.ReloadScene();
}
