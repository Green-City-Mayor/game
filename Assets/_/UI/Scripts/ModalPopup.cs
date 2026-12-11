using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GreenCityMayor.UI
{
    /// <summary>
    /// Modal popup: Open() puts a dimming, input-blocking backdrop behind it; Close() plays the
    /// animator's "Close" state, fades the backdrop and destroys both after destroyTime seconds.
    /// </summary>
    public class ModalPopup : MonoBehaviour
    {
        public Color backgroundColor = new Color(10f / 255f, 10f / 255f, 10f / 255f, 0.6f);
        public float destroyTime = 0.5f;

        private GameObject backdrop;

        public void Open()
        {
            if (backdrop == null) CreateBackdrop();
        }

        public void Close()
        {
            var animator = GetComponent<Animator>();
            if (animator != null && animator.GetCurrentAnimatorStateInfo(0).IsName("Open"))
                animator.Play("Close");

            if (backdrop != null)
                backdrop.GetComponent<Image>().CrossFadeAlpha(0f, 0.2f, true);
            StartCoroutine(DestroyAfterDelay());
        }

        private IEnumerator DestroyAfterDelay()
        {
            yield return new WaitForSecondsRealtime(destroyTime);
            if (backdrop != null) Destroy(backdrop);
            Destroy(gameObject);
        }

        private void CreateBackdrop()
        {
            var parent = transform.parent != null ? transform.parent : transform;
            backdrop = new GameObject("ModalBackdrop", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)backdrop.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.SetSiblingIndex(transform.GetSiblingIndex());

            var image = backdrop.GetComponent<Image>();
            image.color = backgroundColor;
            image.raycastTarget = true;
            image.canvasRenderer.SetAlpha(0f);
            image.CrossFadeAlpha(1f, 0.4f, true);
        }
    }
}
