using Cinemachine;
using SceneManagment;
using System.Collections;
using UnityEngine;
using UnityEngine.Assertions;

public class MainMenuManager : MonoBehaviour
{
    [Header("Canvas")]
    [SerializeField] private Canvas mainMenuCanvas;
    [SerializeField] private Canvas playMenuCanvas;

    [Header("Cameras")]
    [SerializeField] private CinemachineVirtualCamera mainMenuCamera;
    [SerializeField] private CinemachineVirtualCamera playMenuCamera;

    [Header("Play Menu")]

    [SerializeField] private LevelSelector levelSelector;

    [SerializeField] private GlobeControler globeControler;

    private RectTransform mainCanvasRectTransform;
    private RectTransform MainCanvasRectTransform
    {
        get
        {
            if (mainCanvasRectTransform == null)
            {
                mainCanvasRectTransform = mainMenuCanvas.transform.GetChild(0).GetComponent<RectTransform>();
            }

            return mainCanvasRectTransform;
        }
    }
    private void OnEnable()
    {
        levelSelector.LoadLevelEvent += PlayLevel;
    }
    private void OnDisable()
    {
        levelSelector.LoadLevelEvent -= PlayLevel;
    }
    private void Awake()
    {
        Assert.IsNotNull(mainMenuCanvas);
        Assert.IsNotNull(playMenuCanvas);
    }
    private void Start()
    {
        ShowAllCanvases();
        OpenMainMenu(true);
    }

    public void OpenMainMenu(bool skipDelay = false)
    {
        if (mainMenuCanvas == null)
        {
            Debug.LogError("Main Menu Canvas Gameobject Missing");
        }
        playMenuCanvas.gameObject.SetActive(false);
        MainCanvasRectTransform.gameObject.SetActive(true);
        SlideMain(0f, false);
        StartCoroutine(EnableMenu(mainMenuCanvas.gameObject, skipDelay ? 0f : 1f));
        mainMenuCamera.MoveToTopOfPrioritySubqueue();
        globeControler.StopRotation();
        globeControler.StartRotation();
    }
    public void OpenPlayMenu()
    {
        if (playMenuCanvas == null)
        {
            Debug.LogError("Main Menu Canvas Gameobject Missing");
        }
        //HideAllCanvases();
        SlideMain(-Screen.width * 0.70f, true);
        StartCoroutine(EnableMenu(playMenuCanvas.gameObject));
        playMenuCamera.MoveToTopOfPrioritySubqueue();
        globeControler.StopRotation();
        globeControler.SetRotation(0, 0.5f);
    }

    private Coroutine slide;
    private void SlideMain(float x, bool hideAfter)
    {
        if (slide != null) StopCoroutine(slide);
        slide = StartCoroutine(Slide(MainCanvasRectTransform, x, hideAfter));
    }
    private static IEnumerator Slide(RectTransform rect, float x, bool hideAfter)
    {
        var from = rect.anchoredPosition;
        for (float t = 0; t < 1f; t += Time.deltaTime)
        {
            rect.anchoredPosition = new Vector2(Mathf.Lerp(from.x, x, 1 - (1 - t) * (1 - t)), from.y);
            yield return null;
        }
        rect.anchoredPosition = new Vector2(x, from.y);
        if (hideAfter) rect.gameObject.SetActive(false);
    }
    private IEnumerator EnableMenu(GameObject menu, float delay = 1f)
    {
        yield return new WaitForSeconds(delay);
        menu.SetActive(true);

    }
    public void PlayLevel(SceneIndex index)
    {
        HideAllCanvases();
        SceneTransitionManager.instance.LoadScene(index);
    }
    private void ShowAllCanvases()
    {
        mainMenuCanvas.gameObject.SetActive(true);
        playMenuCanvas.gameObject.SetActive(true);
    }
    private void HideAllCanvases()
    {
        mainMenuCanvas.gameObject.SetActive(false);
        playMenuCanvas.gameObject.SetActive(false);
    }
}
