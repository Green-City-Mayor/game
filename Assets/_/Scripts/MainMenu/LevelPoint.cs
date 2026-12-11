using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Events;
using UnityEngine.UI;

public class LevelPoint : MonoBehaviour
{
    [SerializeField] private SceneIndex level;
    private Button button;
    public UnityAction<SceneIndex> onPressEvent;
    private void Awake()
    {
        button = GetComponent<Button>();
        Assert.IsNotNull(button);
        transform.LookAt(transform.parent.position);

        button.onClick.AddListener(() => onPressEvent.Invoke(level));
    }
    private void OnDestroy()
    {
        button.onClick.RemoveAllListeners();
        onPressEvent = null;
    }


}
