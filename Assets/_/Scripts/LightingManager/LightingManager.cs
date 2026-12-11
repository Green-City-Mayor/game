using UnityEngine;


[ExecuteAlways]
public class LightingManager : MonoBehaviour
{
    [SerializeField] private Light directionalLight;
    [SerializeField] private LightingPreset preset;

    [SerializeField, Range(0, 24)] private float timeOfDay;

    private void Update()
    {
        if (preset == null)
        {
            return;
        }

        if (!Application.isPlaying)
        {
            UpdateLighting(timeOfDay / 24f);
        }
    }

    public void UpdateLighting(float timePercent)
    {
        RenderSettings.ambientLight = preset.ambientColor.Evaluate(timePercent);
        RenderSettings.fogColor = preset.fogColor.Evaluate(timePercent);

        if (directionalLight != null)
        {
            directionalLight.color = preset.directionalLigtColor.Evaluate(timePercent);
            directionalLight.transform.localRotation = Quaternion.Euler(120f, timePercent * 360f, 0);
        }
    }
}
