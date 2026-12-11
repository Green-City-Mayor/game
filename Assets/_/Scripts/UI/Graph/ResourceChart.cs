using UnityEngine;

public abstract class ResourceChart : MonoBehaviour
{
    public abstract void Show();
    public abstract void Hide();
    public abstract void Init();
    public abstract void UpdateChart();
    protected float Round2DP(float value)
    {
        return Mathf.Round(value * 100f) / 100f;
    }
}
