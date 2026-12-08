using UnityEngine;
using UnityEngine.UI;

namespace CapitalBuilder.UI
{
    // Three concentric contours: gradient fill, hairline border, antialiased edge.
    public sealed class Surface : MaskableGraphic
    {
        Color top, bottom, edge;
        float radius;
        public float Radius => radius;

        public void Set(Color a, Color b, Color border, float corner)
        {
            top = a; bottom = b; edge = border; radius = corner;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float r = Mathf.Min(radius, rect.width / 2, rect.height / 2);
            const int count = 36;
            // Feather the shadow over a band rather than drawing an offset hard copy.
            for (int i = 0; i < count; i++)
            {
                int corner = i / 9;
                float a = (corner * 90 + (i % 9) * 11.25f) * Mathf.Deg2Rad;
                var axis = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var center = new Vector2(corner == 0 || corner == 3 ? rect.xMax-r : rect.xMin+r,
                    corner < 2 ? rect.yMax-r : rect.yMin+r) + Vector2.down * 3;
                mesh.AddVert(center + axis*(r-1), new Color(0,0,0,.11f), Vector2.zero);
                mesh.AddVert(center + axis*(r+8), Color.clear, Vector2.zero);
            }
            for (int i=0; i<count; i++)
            {
                int a=i*2, b=((i+1)%count)*2;
                mesh.AddTriangle(a,b,a+1); mesh.AddTriangle(a+1,b,b+1);
            }
            int face = mesh.currentVertCount;
            mesh.AddVert(rect.center, Color.Lerp(bottom, top, .5f) * color, Vector2.zero);
            for (int i = 0; i < count; i++)
            {
                int corner = i / 9;
                float a = (corner * 90 + (i % 9) * 11.25f) * Mathf.Deg2Rad;
                var axis = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var center = new Vector2(corner == 0 || corner == 3 ? rect.xMax - r : rect.xMin + r,
                    corner < 2 ? rect.yMax - r : rect.yMin + r);
                var outer = center + axis * r;
                Color fill = Color.Lerp(bottom, top, Mathf.InverseLerp(rect.yMin, rect.yMax, outer.y));
                Color border = Color.Lerp(fill, new Color(edge.r, edge.g, edge.b), edge.a);
                mesh.AddVert(outer - axis * 1.1f, fill * color, Vector2.zero);
                mesh.AddVert(outer, border * color, Vector2.zero);
                mesh.AddVert(outer + axis * .8f, CapitalTheme.Alpha(border, 0), Vector2.zero);
            }
            for (int i = 0; i < count; i++)
            {
                int j = face + 1 + 3 * i, k = face + 1 + 3 * ((i + 1) % count);
                mesh.AddTriangle(face, j, k);
                for (int band = 0; band < 2; band++)
                {
                    mesh.AddTriangle(j + band, j + band + 1, k + band);
                    mesh.AddTriangle(k + band, j + band + 1, k + band + 1);
                }
            }
        }
    }
}
