using UnityEngine;
using UnityEngine.UI;

namespace GreenCityMayor.UI
{
    /// <summary>
    /// Tints a UI graphic with a two-colour linear gradient. Angle is in degrees; the default -90
    /// puts Color1 at the top and Color2 at the bottom.
    /// </summary>
    [AddComponentMenu("UI/Effects/UI Gradient")]
    public class UIGradient : BaseMeshEffect
    {
        public Color Color1 = Color.white;
        public Color Color2 = Color.white;
        [Range(-180f, 180f)] public float Angle = -90.0f;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;

            Rect rect = graphic.rectTransform.rect;
            if (rect.width <= 0f || rect.height <= 0f) return;

            float rad = Angle * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            var vertex = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                var p = new Vector2((vertex.position.x - rect.xMin) / rect.width - 0.5f,
                                    (vertex.position.y - rect.yMin) / rect.height - 0.5f);
                // t = 0 at the end the direction points to, 1 at the opposite end.
                float t = 0.5f - Vector2.Dot(p, dir);
                vertex.color *= Color.Lerp(Color2, Color1, t);
                vh.SetUIVertex(vertex, i);
            }
        }
    }
}
