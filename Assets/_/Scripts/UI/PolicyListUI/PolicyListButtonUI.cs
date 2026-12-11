using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PolicyListButtonUI : MonoBehaviour //, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TextMeshProUGUI policyNameText;
    [SerializeField] private TextMeshProUGUI policyTurnText;
    [SerializeField] private Color highlightNameColor = Color.white;
    [SerializeField] private Color highlightTurnColor = Color.white;
    private Color defaultNameColor;
    private Color defaultTurnColor;

    private PolicyInfoUI policyInfoUI;
    private void Start()
    {
        defaultNameColor = policyNameText.color;
        defaultTurnColor = policyTurnText.color;
    }
    public void Init(string name, int turns)
    {
        policyNameText.text = name;
        policyTurnText.text = $"{turns}";
    }
    //public void OnPointerExit(PointerEventData eventData)
    //{
    //    policyNameText.color = defaultNameColor;
    //    policyTurnText.color = defaultTurnColor;
    //}

    //public void OnPointerEnter(PointerEventData eventData)
    //{
    //    policyNameText.color = highlightNameColor;
    //    policyTurnText.color = highlightTurnColor;
    //}
}
