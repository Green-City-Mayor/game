using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class CityEventFileOpener : MonoBehaviour
{
    void Start()
    {
        var button = GetComponent<Button>();
        button.onClick.AddListener(OnClick);
    }

    private void OnClick()
    {
#if UNITY_EDITOR
        var path = EditorUtility.OpenFilePanel("Title", "", "csv");
        if (path.Length > 0)
        {
            StartCoroutine(OutputRoutine(path));
        }
#endif
    }

    [SerializeField] private CityEventManager manager;

    private IEnumerator OutputRoutine(string url)
    {
        Debug.Log("Selected File: " + url);
        manager.UploadEvents(url);
        yield return null;
    }
}
