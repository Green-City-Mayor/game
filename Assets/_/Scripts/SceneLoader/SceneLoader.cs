using UnityEngine;

namespace SceneManagment
{
    public class SceneLoader : MonoBehaviour
    {
        public SceneIndex scene;
        public void LoadScene()
        {
            SceneTransitionManager.instance.LoadScene(scene);
        }
        public void ReloadScene()
        {
            SceneTransitionManager.instance.ReloadScene();
        }
    }
}