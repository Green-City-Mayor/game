using AYellowpaper.SerializedCollections;
using SceneManagment;
using System;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Events;

public class LevelSelector : MonoBehaviour
{
    [SerializeField] private LevelInfoUI levelInfoUI;
    [SerializeField] private SerializedDictionary<SceneIndex, LevelInfo> levels = new();
    private SceneIndex currentLevel = SceneIndex.MainMenu;
    private LevelPoint[] points;
    public UnityAction<SceneIndex> LoadLevelEvent;
    private void OnEnable()
    {
        levelInfoUI.playLevelEvent += LoadLevel;
        foreach (var point in points)
        {
            point.onPressEvent += LoadLevelInfo;
            point.gameObject.SetActive(true);
        }
    }

    private void OnDisable()
    {
        levelInfoUI.playLevelEvent -= LoadLevel;
        foreach (var point in points)
        {
            if (point == null) { continue; }
            point.onPressEvent -= LoadLevelInfo;
            point.gameObject.SetActive(false);
        }
    }
    private void Awake()
    {
        points = FindObjectsOfType<LevelPoint>();
        foreach (var point in points)
        {
            point.gameObject.SetActive(false);
        }
    }
    public void LoadLevelInfo(SceneIndex index)
    {
        if (levels.ContainsKey(index) && currentLevel != index)
        {
            currentLevel = index;
            levelInfoUI.gameObject.SetActive(true);
            levelInfoUI.LoadLevel(levels[currentLevel], index != SceneIndex.Level4);
        }
    }
    public void LoadLevel()
    {
        if (currentLevel == SceneIndex.Level4) return;
        if (currentLevel > 0)
        {
            LoadLevelEvent(currentLevel);
        }
    }
    public void ShowLevelPoints()
    {
        foreach (var point in points)
        {
            point.gameObject.SetActive(true);
        }
    }
    public void HideLevelPoints()
    {
        foreach (var point in points)
        {
            point.gameObject.SetActive(false);
        }
    }

}
[Serializable]
public class LevelInfo
{

    public Sprite levelSprite;
    public string levelName;
    [TextArea] public string levelDescription;
}
