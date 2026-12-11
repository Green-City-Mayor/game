using TMPro;
using UnityEngine;

public class DialogBox : MonoBehaviour, IDialogBox
{
    public TextMeshProUGUI textBox; 
    
    public void SetDialogue(string text)
    {
        textBox.text = text;
        ShowDialog();
    }
    public void Clear()
    {
        textBox.text = string.Empty;
    }
    private void ShowDialog()
    {
        gameObject.SetActive(true);
    }
    public void HideBox()
    {
        gameObject.SetActive(false);
    }    
}
