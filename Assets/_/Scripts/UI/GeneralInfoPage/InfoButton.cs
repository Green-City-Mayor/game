using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InfoButton : MonoBehaviour
{
    [SerializeField] private string topicName;
    [SerializeField, TextArea(3, 10)] private string topicDescription;
    private GeneralInfoPageUI generalInfoPage;
    private Button button;
    void Start()
    {
        generalInfoPage = GetComponentInParent<GeneralInfoPageUI>();
        button = GetComponent<Button>();
        button.onClick.AddListener(OnClick);
    }

    void OnClick() => generalInfoPage.Init(topicName, topicDescription);
}
