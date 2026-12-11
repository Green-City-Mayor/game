using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace GreenCityMayor.UI
{
    /// <summary>
    /// A 9-sliced image that can also be partially filled along one axis (progress bars with
    /// rounded ends). Unity's Image only supports filling Simple images, which stretches the corners.
    /// </summary>
    [AddComponentMenu("UI/Sliced Fill")]
    public class SlicedFill : MaskableGraphic, ISerializationCallbackReceiver, ILayoutElement, ICanvasRaycastFilter
    {
        public enum FillDirection { Right = 0, Left = 1, Up = 2, Down = 3 }

        [SerializeField] private Sprite m_Sprite;
        [SerializeField] private FillDirection m_FillDirection;
        [Range(0, 1)]
        [SerializeField] private float m_FillAmount = 1f;
        [SerializeField] private bool m_FillCenter = true;
        [SerializeField] private float m_PixelsPerUnitMultiplier = 1f;

        public Sprite sprite
        {
            get => m_Sprite;
            set { if (m_Sprite != value) { m_Sprite = value; SetAllDirty(); } }
        }

        public FillDirection fillDirection
        {
            get => m_FillDirection;
            set { if (m_FillDirection != value) { m_FillDirection = value; SetVerticesDirty(); } }
        }

        public float fillAmount
        {
            get => m_FillAmount;
            set
            {
                value = Mathf.Clamp01(value);
                if (!Mathf.Approximately(m_FillAmount, value)) { m_FillAmount = value; SetVerticesDirty(); }
            }
        }

        public bool fillCenter
        {
            get => m_FillCenter;
            set { if (m_FillCenter != value) { m_FillCenter = value; SetVerticesDirty(); } }
        }

        public float pixelsPerUnitMultiplier
        {
            get => m_PixelsPerUnitMultiplier;
            set { m_PixelsPerUnitMultiplier = Mathf.Max(0.01f, value); SetVerticesDirty(); }
        }

        public float alphaHitTestMinimumThreshold { get; set; }

        public override Texture mainTexture
        {
            get
            {
                if (m_Sprite != null) return m_Sprite.texture;
                return material != null && material.mainTexture != null ? material.mainTexture : s_WhiteTexture;
            }
        }

        public float pixelsPerUnit
        {
            get
            {
                float spritePpu = m_Sprite != null ? m_Sprite.pixelsPerUnit : 100f;
                float referencePpu = canvas != null ? canvas.referencePixelsPerUnit : 100f;
                return spritePpu / referencePpu * m_PixelsPerUnitMultiplier;
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (m_FillAmount <= 0f) return;

            Rect rect = GetPixelAdjustedRect();
            Vector4 outerUv = m_Sprite != null ? DataUtility.GetOuterUV(m_Sprite) : new Vector4(0, 0, 1, 1);
            Vector4 innerUv = m_Sprite != null ? DataUtility.GetInnerUV(m_Sprite) : outerUv;
            Vector4 border = m_Sprite != null ? m_Sprite.border / pixelsPerUnit : Vector4.zero;
            Vector4 padding = m_Sprite != null ? DataUtility.GetPadding(m_Sprite) / pixelsPerUnit : Vector4.zero;

            border = FitBorders(border, rect.size);

            float[] xs =
            {
                rect.xMin + padding.x, rect.xMin + padding.x + border.x,
                rect.xMax - padding.z - border.z, rect.xMax - padding.z,
            };
            float[] ys =
            {
                rect.yMin + padding.y, rect.yMin + padding.y + border.y,
                rect.yMax - padding.w - border.w, rect.yMax - padding.w,
            };
            float[] us = { outerUv.x, innerUv.x, innerUv.z, outerUv.z };
            float[] vs = { outerUv.y, innerUv.y, innerUv.w, outerUv.w };

            bool horizontal = m_FillDirection == FillDirection.Right || m_FillDirection == FillDirection.Left;
            float[] axis = horizontal ? xs : ys;
            float length = axis[3] - axis[0];
            float clipMin = axis[0], clipMax = axis[3];
            if (m_FillDirection == FillDirection.Right || m_FillDirection == FillDirection.Up)
                clipMax = axis[0] + length * m_FillAmount;
            else
                clipMin = axis[3] - length * m_FillAmount;

            Color32 c = color;
            for (int x = 0; x < 3; x++)
            {
                for (int y = 0; y < 3; y++)
                {
                    if (!m_FillCenter && x == 1 && y == 1) continue;
                    AddClippedQuad(vh, c, horizontal, clipMin, clipMax,
                        new Vector2(xs[x], ys[y]), new Vector2(xs[x + 1], ys[y + 1]),
                        new Vector2(us[x], vs[y]), new Vector2(us[x + 1], vs[y + 1]));
                }
            }
        }

        private static Vector4 FitBorders(Vector4 border, Vector2 size)
        {
            float sx = border.x + border.z;
            if (sx > size.x && sx > 0) { border.x *= size.x / sx; border.z *= size.x / sx; }
            float sy = border.y + border.w;
            if (sy > size.y && sy > 0) { border.y *= size.y / sy; border.w *= size.y / sy; }
            return border;
        }

        private static void AddClippedQuad(VertexHelper vh, Color32 color, bool horizontal, float clipMin, float clipMax,
            Vector2 posMin, Vector2 posMax, Vector2 uvMin, Vector2 uvMax)
        {
            int a = horizontal ? 0 : 1;
            float lo = posMin[a], hi = posMax[a];
            if (hi - lo <= 0f) return;
            float newLo = Mathf.Max(lo, clipMin), newHi = Mathf.Min(hi, clipMax);
            if (newHi <= newLo) return;

            float uvLo = Mathf.Lerp(uvMin[a], uvMax[a], (newLo - lo) / (hi - lo));
            float uvHi = Mathf.Lerp(uvMin[a], uvMax[a], (newHi - lo) / (hi - lo));
            posMin[a] = newLo; posMax[a] = newHi;
            uvMin[a] = uvLo; uvMax[a] = uvHi;
            if (posMax.x - posMin.x <= 0f || posMax.y - posMin.y <= 0f) return;

            int start = vh.currentVertCount;
            vh.AddVert(new Vector3(posMin.x, posMin.y), color, new Vector2(uvMin.x, uvMin.y));
            vh.AddVert(new Vector3(posMin.x, posMax.y), color, new Vector2(uvMin.x, uvMax.y));
            vh.AddVert(new Vector3(posMax.x, posMax.y), color, new Vector2(uvMax.x, uvMax.y));
            vh.AddVert(new Vector3(posMax.x, posMin.y), color, new Vector2(uvMax.x, uvMin.y));
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (alphaHitTestMinimumThreshold <= 0f || m_Sprite == null) return true;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out var local))
                return false;
            Rect r = GetPixelAdjustedRect();
            Rect tr = m_Sprite.textureRect;
            float u = tr.x + (local.x - r.x) / r.width * tr.width;
            float v = tr.y + (local.y - r.y) / r.height * tr.height;
            try
            {
                return m_Sprite.texture.GetPixelBilinear(u / m_Sprite.texture.width, v / m_Sprite.texture.height).a
                       >= alphaHitTestMinimumThreshold;
            }
            catch (UnityException)
            {
                return true;
            }
        }

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            m_FillAmount = Mathf.Clamp01(m_FillAmount);
            m_PixelsPerUnitMultiplier = Mathf.Max(0.01f, m_PixelsPerUnitMultiplier);
        }

        public override void SetNativeSize()
        {
            if (m_Sprite == null) return;
            rectTransform.sizeDelta = m_Sprite.rect.size / pixelsPerUnit;
            SetAllDirty();
        }

        public virtual void CalculateLayoutInputHorizontal() { }
        public virtual void CalculateLayoutInputVertical() { }
        public virtual float minWidth => 0;
        public virtual float preferredWidth => m_Sprite != null ? m_Sprite.rect.size.x / pixelsPerUnit : 0;
        public virtual float flexibleWidth => -1;
        public virtual float minHeight => 0;
        public virtual float preferredHeight => m_Sprite != null ? m_Sprite.rect.size.y / pixelsPerUnit : 0;
        public virtual float flexibleHeight => -1;
        public virtual int layoutPriority => 0;
    }
}
