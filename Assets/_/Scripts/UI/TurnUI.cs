using TMPro;
using UnityEngine;

public class TurnUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI turnText;

    private void Start()
    {
        UpdateTurnText();
    }

    private void UpdateTurnText()
    {
        turnText.text = $"{GameManager.Instance.Turn}/{GameManager.Instance.MaxTurns}";
    }

    public void OnTurnStart()
    {
        UpdateTurnText();
    }
}
