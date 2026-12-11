using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DaylightController : MonoBehaviour
{
    private LightingManager lightingManager;
    [SerializeField] private float time;
    [SerializeField] private float secPerDay;
    private void Start()
    {
        lightingManager = GetComponent<LightingManager>();
    }
    private void Update()
    {
        time += Time.deltaTime / secPerDay;
        time = time % 1f;
        lightingManager.UpdateLighting(time);
    }
}
