using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TooltipSystem
{
    public class TooltipManager : MonoBehaviour
    {
        [SerializeField] private Tooltip tooltip;
        
        private CanvasGroup canvasGroup;
        
        private static TooltipManager _instance = null;
        public static TooltipManager Instance { get { return _instance; } }
        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this.gameObject);
            }
            else
            {
                _instance = this;
            }
        }
        private void Start()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            Hide();
        }
        public void Show(string header = "", string content = "")
        {
            _instance.tooltip.SetTooltip(header, content);
            StartCoroutine(ShowTooltip());
        }

        private IEnumerator ShowTooltip()
        {
            yield return new WaitForSeconds(0.5f);
            while (canvasGroup.alpha < 1)
            {
                canvasGroup.alpha += Time.deltaTime * 2f;
                yield return null;
            }
            canvasGroup.alpha = 1;
        }

        public void Hide()
        {
            StopAllCoroutines();
            canvasGroup.alpha = 0;
        }
    }

}