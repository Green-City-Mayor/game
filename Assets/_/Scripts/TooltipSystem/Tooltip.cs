using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Loading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TooltipSystem
{
    public class Tooltip : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI headerText;
        [SerializeField] private TextMeshProUGUI contentText;
        [SerializeField] private LayoutElement layoutElement;
        [SerializeField] private int characterWrapLimit = 50;
        [SerializeField] private float pivotOffset = 0.2f;
        
        private RectTransform rectTransform;
        Vector2 pivotTopLeft;
        Vector2 pivotTopRight;
        Vector2 pivotBottomLeft;
        Vector2 pivotBottomRight;
        private void Start()
        {
            rectTransform = GetComponent<RectTransform>();
            pivotTopLeft = new Vector2(-pivotOffset, 1f + pivotOffset);
            pivotTopRight = new Vector2(1f + pivotOffset, 1f + pivotOffset);
            pivotBottomLeft = new Vector2(pivotOffset, -pivotOffset);
            pivotBottomRight = new Vector2(1f + pivotOffset, -pivotOffset);
        }
        private void Update()
        {
            if (Application.isEditor)
            {
                layoutElement.enabled = Mathf.Max(contentText.preferredWidth, contentText.preferredWidth) >= layoutElement.preferredWidth;
            }

            // No pointer device in headless/batch runs (and on some touch-less setups).
            if (Pointer.current == null) { return; }
            Vector2 position = Pointer.current.position.ReadValue();
            var normalizedPosition = new Vector2(position.x / Screen.width, position.y / Screen.height);
            var pivot = CalculatePivot(normalizedPosition);
            rectTransform.pivot = pivot;
            transform.position = position;
        }
        public void SetTooltip(string header = "", string content = "")
        {
            if (string.IsNullOrEmpty(header))
            {
                headerText.gameObject.SetActive(false);
            }
            else
            {
                headerText.gameObject.SetActive(true);
            }
            if (string.IsNullOrEmpty(content))
            {
                contentText.gameObject.SetActive(false);
            }
            else
            {
                contentText.gameObject.SetActive(true);
            }
            headerText.text = header;
            contentText.text = content;
            layoutElement.enabled = Mathf.Max(contentText.preferredWidth, contentText.preferredWidth) >= layoutElement.preferredWidth;
        }
        private Vector2 CalculatePivot(Vector2 normalizedPosition)
        {

            if (normalizedPosition.x < 0.5f && normalizedPosition.y >= 0.5f)
            {
                return pivotTopLeft;
            }
            else if (normalizedPosition.x > 0.5f && normalizedPosition.y >= 0.5f)
            {
                return pivotTopRight;
            }
            else if (normalizedPosition.x <= 0.5f && normalizedPosition.y < 0.5f)
            {
                return pivotBottomLeft;
            }
            else
            {
                return pivotBottomRight;
            }
        }
    }
}