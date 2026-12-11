using UnityEngine;
using UnityEngine.EventSystems;

namespace TooltipSystem
{
    public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public string header = "";
        [TextArea(3, 10)]
        public string content = "";

        private void OnDisable()
        {
            if(TooltipManager.Instance != null)
            {
                TooltipManager.Instance.Hide();
            }
        }

        public virtual void OnPointerEnter(PointerEventData eventData)
        {
            if (TooltipManager.Instance != null)
                TooltipManager.Instance.Show(header, content);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (TooltipManager.Instance != null)
                TooltipManager.Instance.Hide();
        }

    }
}