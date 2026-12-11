using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraControllerIsometric : MonoBehaviour
{
    [Tooltip("Min Size of Orthographic Camera")]
    [SerializeField] private float minCameraAreaSize = 20f;
    [Tooltip("Max Size of Orthographic Camera")]
    [SerializeField] private float maxCameraAreaSize = 100f;
    [SerializeField] private float zoomSpeed = 5;

    private float zoomInput = 0;


    private Controls inputs;
    private void Awake()
    {
        inputs = new Controls();
        inputs.Camera.Zoom.performed += ctx => zoomInput = ctx.ReadValue<float>();
        inputs.Camera.Zoom.canceled += ctx => zoomInput = 0;
        inputs.Camera.Zoom.Enable();
    }

    private void OnDestroy()
    {
        inputs.Disable();
        inputs.Dispose();
    }

    private void Update()
    {
        if (zoomInput != 0)
        {
            Camera.main.orthographicSize -= zoomInput * zoomSpeed * Time.deltaTime;
            Camera.main.orthographicSize = Mathf.Clamp(Camera.main.orthographicSize, minCameraAreaSize, maxCameraAreaSize);
        }

    }
}
