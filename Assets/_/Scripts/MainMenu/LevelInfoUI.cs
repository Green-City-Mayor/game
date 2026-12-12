using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class LevelInfoUI : MonoBehaviour
{
    [SerializeField] Image levelImage;
    [SerializeField] TextMeshProUGUI levelName;
    [SerializeField] TextMeshProUGUI levelDescription;

    private Button playButton;

    public UnityAction playLevelEvent;
    private void Awake()
    {
        playButton = GetComponentInChildren<Button>();
        gameObject.SetActive(false);
    }
    private void OnEnable()
    {
        playButton.onClick.AddListener(() => playLevelEvent.Invoke());
    }
    private void OnDisable()
    {
        playButton.onClick.RemoveAllListeners();
    }
    public void LoadLevel(LevelInfo info, bool canPlay = true)
    {
        levelImage.sprite = info.levelSprite;
        levelName.text = info.levelName;
        levelDescription.text = info.levelDescription;
        if (playButton != null) playButton.gameObject.SetActive(canPlay);
    }
    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
