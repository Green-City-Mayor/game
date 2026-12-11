using UnityEngine;
using UnityEngine.Assertions;

public class HighlightOnHover : MonoBehaviour
{
    [SerializeField] GameObject highlightGO;
    private void Awake()
    {
        Assert.IsNotNull(highlightGO, "Highlight GameObject is not assigned in the inspector.");
    }
    public void EnableHighlight()
    {
        highlightGO.SetActive(true);
    }
    public void DisableHighlight()
    {
        highlightGO.SetActive(false);
    }
}
