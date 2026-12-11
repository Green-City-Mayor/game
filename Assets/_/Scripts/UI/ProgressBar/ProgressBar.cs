using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProgressBar : MonoBehaviour
{
    // Progress bar for active policies

    [SerializeField] private Image progressImage;
    [SerializeField] private TextMeshProUGUI progressText;

    private void OnDisable()
    {
        StopAllCoroutines();
    }
    public void Init(float value = 0f, string text = null)
    {
        gameObject.SetActive(true);
        UpdateProgress(value, text);
    }
    public void UpdateProgress(float newProgress, string text = null)
    {
        if (progressText != null && text != null) { progressText.text = text; }
        StartCoroutine(AnimationProgress(newProgress));
    }
    public void ResetProgress()
    {
        if (progressText != null) { progressText.text = ""; }
        progressImage.fillAmount = 0;
        gameObject.SetActive(false);
    }

    //TODO add effects on completion
    IEnumerator AnimationProgress(float newProgress)
    {
        float a = progressImage.fillAmount;
        float b = newProgress;
        for (float f = 0f; f < 1f; f += Time.deltaTime * 2)
        {
            progressImage.fillAmount = Mathf.Lerp(a, b, f);
            yield return null;
        }
        progressImage.fillAmount = newProgress;
        if (newProgress >= 1f)
        {
            yield return new WaitForSeconds(0.1f);
            gameObject.SetActive(false);
        }
    }
}
