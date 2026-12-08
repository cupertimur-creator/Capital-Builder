using UnityEngine;
using UnityEngine.UI;
using static CapitalBuilder.UI.CapitalTheme;

namespace CapitalBuilder.UI
{
    public enum Motif { Market, Exchange, Monogram, Arrow, Back, Ledger, Bin, Plus, Seal, Play, Settings, Exit, Brand,
        Lock, Work, Parcel, Code, Broom, Register, Cup, Drop, Cutlery, Factory }

    // Resolution-independent linework. The exchange is drawn like an engraved banknote.
    public sealed class CapitalArt : MaskableGraphic
    {
        Motif motif;
        VertexHelper mesh;
        Vector2 origin, scale;
        float nextFrame;

        public static CapitalArt Place(Transform parent, Motif motif, float x, float y,
            float w, float h, Color tint)
        {
            var g = Box(parent, motif.ToString(), x, y, w, h).gameObject.AddComponent<CapitalArt>();
            g.motif = motif;
            g.color = tint;
            g.raycastTarget = false;
            return g;
        }

        void Update()
        {
            if (motif != Motif.Market || Time.unscaledTime < nextFrame) return;
            nextFrame = Time.unscaledTime + 1f / 24;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            mesh = vh;
            Rect r = rectTransform.rect;
            origin = new Vector2(r.xMin, r.yMax);
            float units = motif == Motif.Exchange ? 400 : 32;
            scale = new Vector2(r.width / units, -r.height / units);
            if (motif == Motif.Market)
            {
                scale = new Vector2(r.width / 1440, -r.height / 840);
                Market();
            }
            else if (motif == Motif.Exchange) Exchange();
            else Icon();
            mesh = null;
        }

        int Vertex(Vector2 p, Color c)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(origin + Vector2.Scale(p, scale), c, Vector2.zero);
            return i;
        }

        void Line(Vector2 a, Vector2 b, Color c, float width)
        {
            Vector2 d = (b - a).normalized;
            Vector2 n = new Vector2(-d.y, d.x);
            int start = mesh.currentVertCount;
            for (int i = 0; i < 4; i++)
            {
                float distance = (i < 2 ? -1 : 1) * (width * .5f + (i == 0 || i == 3 ? .55f : 0));
                Color ink = i == 0 || i == 3 ? Alpha(c, 0) : c;
                Vertex(a + n * distance, ink);
                Vertex(b + n * distance, ink);
            }
            for (int i = start; i < start + 6; i += 2)
            {
                mesh.AddTriangle(i, i + 1, i + 2);
                mesh.AddTriangle(i + 2, i + 1, i + 3);
            }
        }

        void Stroke(float x, float y, float u, float v, Color c, float w = 1)
            => Line(new Vector2(x, y), new Vector2(u, v), c, w);

        static Vector2 Polar(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

        void Halo(Vector2 at, float rx, float ry, Color center)
        {
            int first = Vertex(at, center);
            for (int i = 0; i <= 80; i++)
            {
                Vector2 v = Polar(i * Mathf.PI / 40);
                int j = Vertex(at + new Vector2(v.x * rx, v.y * ry), Alpha(center, 0));
                if (i > 0) mesh.AddTriangle(first, j - 1, j);
            }
        }

        void Market()
        {
            for (int i = 0; i < 24; i++)
                Stroke(i * 64, 0, i * 64, 840, Alpha(Muted, .014f));
            for (int i = 0; i < 14; i++)
                Stroke(0, i * 64, 1440, i * 64, Alpha(Muted, .014f));
            float drift = Time.unscaledTime * .13f;
            for (int layer = 0; layer < 2; layer++)
            {
                Vector2 prev = Vector2.zero;
                for (int i = 0; i <= 96; i++)
                {
                    float x = i * 15;
                    float wave = Mathf.PerlinNoise(i * .15f + layer * 3, 1 + .4f * Mathf.Sin(drift));
                    var point = new Vector2(x, 790 - x * .26f + 36 * Mathf.Sin(i * .19f + drift)
                        - 135 * wave + layer * 80);
                    if (i > 0) Line(prev, point, Alpha(layer == 0 ? Jade : Gold, .041f), 1.1f);
                    prev = point;
                }
            }
        }

        void Exchange()
        {
            var at = new Vector2(200, 190);
            Halo(at, 178, 176, Alpha(Gold, .033f));
            Color fine = Alpha(Gold, .42f), bright = Alpha(Gold, .86f);
            // Interlocking lathe curves, like the security engraving on a certificate.
            for (int band = 0; band < 5; band++)
            {
                Vector2 prev = Vector2.zero;
                for (int i = 0; i <= 420; i++)
                {
                    float a = i * Mathf.PI / 210;
                    float r = band < 3 ? 147 + 4 * Mathf.Cos(36 * a + band * 2.094f) : 152 + (band - 3) * 5;
                    Vector2 p = at + Polar(a) * r;
                    if (i != 0) Line(prev, p, Alpha(Gold, band < 3 ? .24f : .45f), .64f);
                    prev = p;
                }
            }
            for (int i = 0; i < 72; i++)
            {
                Vector2 n = Polar(i * Mathf.PI / 36);
                Line(at + n * 162, at + n * (i % 6 == 0 ? 168 : 164), fine, .8f);
            }
            // Pediment, stepped cornice, fluted columns and stone courses.
            Stroke(96, 169, 200, 111, bright, 1.8f); Stroke(200, 111, 304, 169, bright, 1.8f);
            Stroke(109, 166, 200, 117, fine); Stroke(200, 117, 291, 166, fine);
            Stroke(128, 161, 200, 123, fine); Stroke(200, 123, 272, 161, fine);
            Stroke(128, 161, 272, 161, fine);
            for (int i = -10; i <= 10; i++)
            {
                float x = 200 + i * 6;
                Stroke(x, 157, x + 3, 130 + Mathf.Abs(i) * 2.5f, Alpha(Gold, .22f), .6f);
            }
            for (int i = 0; i < 4; i++)
                Stroke(96 + i * 2, 169 + i * 3, 304 - i * 2, 169 + i * 3, i == 0 ? bright : fine);
            for (int i = 0; i < 6; i++)
            {
                float x = 120 + 32 * i;
                Stroke(x - 9, 182, x + 9, 182, bright); Stroke(x - 7, 185, x + 7, 185, fine);
                for (int j = -2; j <= 2; j++)
                    Stroke(x + j * 2, 188, x + j * 2.8f, 238, j == -2 ? bright : fine, .85f);
                Stroke(x - 7, 240, x + 7, 240, bright); Stroke(x - 9, 243, x + 9, 243, fine);
            }
            for (int i = 0; i < 5; i++)
                Stroke(104 - 3 * i, 247 + i * 3, 296 + 3 * i, 247 + i * 3, i == 0 ? bright : fine);
            Stroke(167, 283, 188, 283, fine); Stroke(212, 283, 233, 283, fine);
            for (int i = 0; i < 4; i++)
                Line(new Vector2(200, 283) + Polar(i * Mathf.PI / 2) * 5,
                    new Vector2(200, 283) + Polar((i + 1) * Mathf.PI / 2) * 5, bright, 1);
        }

        void Icon()
        {
            switch (motif)
            {
                case Motif.Cup:
                    Stroke(5,11,22,11,color,2); Stroke(22,11,20,23,color,2); Stroke(20,23,8,23,color,2);
                    Stroke(8,23,5,11,color,2); Stroke(22,12,28,12,color,2); Stroke(28,12,26,18,color,2);
                    Stroke(26,18,22,18,color,2); Stroke(4,27,25,27,color,2); Stroke(12,4,14,8,color,2); break;
                case Motif.Drop:
                    Stroke(16,3,7,16,color,2); Stroke(7,16,7,22,color,2); Stroke(7,22,12,27,color,2);
                    Stroke(12,27,20,27,color,2); Stroke(20,27,25,22,color,2); Stroke(25,22,25,16,color,2);
                    Stroke(25,16,16,3,color,2); Stroke(12,21,15,23,color,2); break;
                case Motif.Cutlery:
                    Stroke(8,4,8,13,color,2); Stroke(12,4,12,27,color,2); Stroke(16,4,16,13,color,2);
                    Stroke(8,13,16,13,color,2); Stroke(24,4,24,27,color,2); Stroke(24,4,20,15,color,2);
                    Stroke(20,15,24,15,color,2); break;
                case Motif.Factory:
                    Stroke(4,27,28,27,color,2); Stroke(4,27,4,15,color,2); Stroke(4,15,13,10,color,2);
                    Stroke(13,10,13,15,color,2); Stroke(13,15,22,10,color,2); Stroke(22,10,22,5,color,2);
                    Stroke(22,5,26,5,color,2); Stroke(26,5,28,27,color,2); Stroke(9,21,19,21,color,2); break;
                case Motif.Lock:
                    Stroke(7,14,25,14,color,2); Stroke(25,14,25,27,color,2);
                    Stroke(25,27,7,27,color,2); Stroke(7,27,7,14,color,2);
                    Stroke(11,14,11,8,color,2); Stroke(11,8,14,5,color,2);
                    Stroke(14,5,19,5,color,2); Stroke(19,5,21,8,color,2);
                    Stroke(21,8,21,14,color,2); Stroke(16,18,16,23,color,2); break;
                case Motif.Work:
                    Stroke(4,11,28,11,color,2); Stroke(28,11,28,26,color,2);
                    Stroke(28,26,4,26,color,2); Stroke(4,26,4,11,color,2);
                    Stroke(11,11,11,6,color,2); Stroke(11,6,21,6,color,2); Stroke(21,6,21,11,color,2);
                    Stroke(4,16,16,19,color,1.6f); Stroke(16,19,28,16,color,1.6f); break;
                case Motif.Broom:
                    Stroke(23,3,14,17,color,2); Stroke(11,15,19,20,color,2);
                    Stroke(11,15,4,23,color,2); Stroke(4,23,16,29,color,2); Stroke(16,29,19,20,color,2);
                    Stroke(13,20,9,25,color,1.5f); break;
                case Motif.Parcel:
                    Stroke(4,10,16,4,color,2); Stroke(16,4,28,10,color,2); Stroke(28,10,16,16,color,2);
                    Stroke(16,16,4,10,color,2); Stroke(4,10,4,22,color,2); Stroke(4,22,16,28,color,2);
                    Stroke(16,28,28,22,color,2); Stroke(28,22,28,10,color,2); Stroke(16,28,16,16,color,2); break;
                case Motif.Code:
                    Stroke(11,9,4,16,color,2); Stroke(4,16,11,23,color,2); Stroke(21,9,28,16,color,2);
                    Stroke(28,16,21,23,color,2); Stroke(18,6,14,26,color,2); break;
                case Motif.Register:
                    Stroke(6,23,26,23,color,2); Stroke(5,27,27,27,color,2); Stroke(9,18,23,18,color,2);
                    Stroke(9,18,7,7,color,2); Stroke(7,7,23,7,color,2); Stroke(23,7,23,18,color,2); break;
                case Motif.Play:
                    Stroke(9,5,26,16,color,2); Stroke(26,16,9,27,color,2); Stroke(9,27,9,5,color,2); break;
                case Motif.Settings:
                    for (int i=0; i<3; i++)
                    {
                        float y=7+i*9, x=i==1 ? 20 : 10;
                        Stroke(4,y,x-3,y,color,1.8f); Stroke(x+3,y,28,y,color,1.8f);
                        for (int j=0; j<12; j++) Line(new Vector2(x,y)+Polar(j*Mathf.PI/6)*3,
                            new Vector2(x,y)+Polar((j+1)*Mathf.PI/6)*3,color,1.5f);
                    }
                    break;
                case Motif.Exit:
                    Stroke(17,5,6,5,color,1.8f); Stroke(6,5,6,27,color,1.8f); Stroke(6,27,17,27,color,1.8f);
                    Stroke(13,16,28,16,color,1.8f); Stroke(22,10,28,16,color,1.8f); Stroke(28,16,22,22,color,1.8f); break;
                case Motif.Monogram:
                    Stroke(3, 26, 3, 14, color, 1.7f); Stroke(3, 14, 11, 9, color, 1.7f);
                    Stroke(11, 9, 11, 24, color, 1.7f); Stroke(15, 23, 15, 9, color, 1.7f);
                    Stroke(15, 9, 26, 3, color, 1.7f); Stroke(26, 3, 26, 21, color, 1.7f);
                    Stroke(3, 28, 29, 22, color, 1.7f); break;
                case Motif.Brand:
                    // Two open links with a common rising diagonal.
                    Stroke(14,6,6,14,color,4); Stroke(6,14,13,21,color,4);
                    Stroke(13,21,21,13,color,4); Stroke(18,26,26,18,color,4);
                    Stroke(26,18,19,11,color,4); break;
                case Motif.Arrow: case Motif.Back:
                    bool back = motif == Motif.Back;
                    float tip = back ? 5 : 27, baseX = back ? 14 : 18;
                    Stroke(5, 16, 27, 16, color, 1.6f); Stroke(baseX, 7, tip, 16, color, 1.6f);
                    Stroke(tip, 16, baseX, 25, color, 1.6f); break;
                case Motif.Plus:
                    Stroke(16, 6, 16, 26, color, 1.6f); Stroke(6, 16, 26, 16, color, 1.6f); break;
                case Motif.Ledger:
                    Stroke(5, 5, 26, 5, color); Stroke(5, 5, 5, 27, color); Stroke(5, 27, 26, 27, color);
                    Stroke(26, 5, 26, 27, color); Stroke(10, 5, 10, 27, color);
                    Stroke(14, 12, 22, 12, color); Stroke(14, 16, 20, 16, color); break;
                case Motif.Bin:
                    Stroke(5, 9, 27, 9, color, 1.6f); Stroke(12, 5, 20, 5, color, 1.6f);
                    Stroke(8, 12, 10, 27, color, 1.6f); Stroke(10, 27, 22, 27, color, 1.6f);
                    Stroke(22, 27, 24, 12, color, 1.6f); Stroke(16, 13, 16, 23, color); break;
                case Motif.Seal:
                    for (int i = 0; i < 4; i++)
                        Line(Vector2.one * 16 + Polar(i * Mathf.PI / 2) * 12,
                            Vector2.one * 16 + Polar((i + 1) * Mathf.PI / 2) * 12, color, 1.6f);
                    Stroke(12, 16, 15, 19, color); Stroke(15, 19, 21, 12, color); break;
            }
        }
    }
}
