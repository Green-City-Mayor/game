using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CityProject;

public class ActivePolicyUI : MonoBehaviour
{
    [SerializeField] private PolicyListManager policyList;
    [SerializeField] private TextMeshProUGUI policyNameText;
    [SerializeField] private TextMeshProUGUI policyTurnText;
    [SerializeField] private Image policyProgressImage;
    [SerializeField] private Button button;
    public void Init(CityProjectInstance policy, float progressRate)
    {
        policyNameText.text = policy.CityProjectSO.Name;
        policyTurnText.text = $"{policy.TurnsRemaining(progressRate)}";
        policyProgressImage.fillAmount = policy.TimeActive / policy.CityProjectSO.TurnsRequired;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(delegate { policyList.OnPolicySelect(policy.CityProjectSO, false); });
    }
}
