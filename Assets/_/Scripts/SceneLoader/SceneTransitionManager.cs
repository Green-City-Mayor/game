using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public enum SceneIndex { MainMenu = 0, Tutorial = 1, Level1 = 2, Level2 = 3, Level3 = 4, Level4 = 5, Quit = -1 };
namespace SceneManagment
{
    public class SceneTransitionManager : MonoBehaviour
    {
        public static SceneTransitionManager instance;
        public GameObject loadingScreen;
        private List<AsyncOperation> scenesLoading = new();
        private void Awake()
        {
            Application.targetFrameRate = 60;
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }
        public void LoadTitle()
        {
            loadingScreen.SetActive(true);
            scenesLoading.Add(SceneManager.LoadSceneAsync((int)SceneIndex.MainMenu));
            StartCoroutine(GetSceneLoadProgress());
        }
        public void LoadTutorial()
        {
            loadingScreen.SetActive(true);
            scenesLoading.Add(SceneManager.LoadSceneAsync((int)SceneIndex.Tutorial));
            StartCoroutine(GetSceneLoadProgress());
        }
        public void LoadGame()
        {
            loadingScreen.SetActive(true);
            scenesLoading.Add(SceneManager.LoadSceneAsync((int)SceneIndex.Level1));
            StartCoroutine(GetSceneLoadProgress());
        }
        public void LoadLevel(int level)
        {
            loadingScreen.SetActive(true);
            scenesLoading.Add(SceneManager.LoadSceneAsync(level));
            StartCoroutine(GetSceneLoadProgress());
        }
        public void ReloadScene()
        {
            loadingScreen.SetActive(true);
            scenesLoading.Add(SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex));
            StartCoroutine(GetSceneLoadProgress());
        }
        public void LoadSceneByName(string name)
        {
            try
            {

                loadingScreen.SetActive(true);
                scenesLoading.Add(SceneManager.LoadSceneAsync(name));
                StartCoroutine(GetSceneLoadProgress());
            }
            catch
            {
                Debug.LogError("Tried to load Scene that does not exists: " + name);
            }
        }
        public void QuitGame()
        {
            Application.Quit();
        }
        public IEnumerator GetSceneLoadProgress()
        {
            for (int i = 0; i < scenesLoading.Count; i++)
            {
                while (!scenesLoading[i].isDone)
                {
                    yield return null;
                }
            }
            loadingScreen.SetActive(false);
            scenesLoading.Clear();
        }

        public void LoadScene(SceneIndex scene)
        {
            switch (scene)
            {
                case SceneIndex.MainMenu:
                    LoadTitle();
                    break;
                case SceneIndex.Level1:
                    LoadLevel((int)scene);
                    break;
                case SceneIndex.Level2:
                    LoadLevel((int)scene);
                    break;
                case SceneIndex.Level3:
                    LoadLevel((int)scene);
                    break;
                case SceneIndex.Tutorial:
                    LoadTutorial();
                    break;
                case SceneIndex.Quit:
                    QuitGame();
                    break;
            }
        }

    }
}
