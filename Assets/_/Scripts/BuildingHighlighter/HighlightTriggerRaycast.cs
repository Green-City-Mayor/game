using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class HighlightTriggerRaycast : MonoBehaviour
{
    [SerializeField] LayerMask layerMask;
    private Camera mainCamera;
    private HighlightOnHover currentHighlight;
    private Vector2 screenXBounds;
    private Vector2 screenYBounds;
    private void Start()
    {
        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("Main camera not found. Please ensure there is a camera tagged as 'MainCamera'.");
        }
    }
    void Update()
    {
        if (mainCamera == null) { return; }
        // Check if mouse is within screen bounds
        screenXBounds = new Vector2(0, Screen.width);
        screenYBounds = new Vector2(0, Screen.height);
        if (Input.mousePosition.x < screenXBounds.x || Input.mousePosition.x > screenXBounds.y ||
            Input.mousePosition.y < screenYBounds.x || Input.mousePosition.y > screenYBounds.y)
        {
            // Disable current highlight if mouse is out of bounds
            if (currentHighlight != null)
            {
                currentHighlight.DisableHighlight();
                currentHighlight = null;
            }
            return;
        }
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        if (!EventSystem.current.IsPointerOverGameObject() && Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, layerMask))
        {
            if (hit.collider.TryGetComponent<HighlightOnHover>(out var highlight))
            {
                if (currentHighlight != highlight)
                {
                    // Disable previous highlight if it exists
                    if (currentHighlight != null)
                    {
                        currentHighlight.DisableHighlight();
                    }
                    // Enable new highlight
                    currentHighlight = highlight;
                    currentHighlight.EnableHighlight();
                }
            }
        }
        else
        {
            // Disable current highlight if no object is hit
            if (currentHighlight != null)
            {
                currentHighlight.DisableHighlight();
                currentHighlight = null;
            }
        }

    }
}
