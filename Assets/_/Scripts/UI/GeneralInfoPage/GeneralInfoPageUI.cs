using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GeneralInfoPageUI : MonoBehaviour
{
    [SerializeField] private Transform contentPanel;
    [SerializeField] private TextMeshProUGUI topicName;
    [SerializeField] private TextMeshProUGUI topicDescription;

    public void Init(string topicName, string topicDescription)
    {

        this.topicName.text = topicName;
        this.topicDescription.text = topicDescription;
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentPanel as RectTransform);
    }
}
