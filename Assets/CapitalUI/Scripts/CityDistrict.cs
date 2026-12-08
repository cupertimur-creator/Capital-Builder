using UnityEngine;
using UnityEngine.UI;
using static CapitalBuilder.UI.CapitalTheme;

namespace CapitalBuilder.UI
{
    // An isometric board built from UI triangles: terraces, tram tracks, towers and pocket parks.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CityDistrict : MaskableGraphic
    {
        static readonly Color Slate = new Color32(45, 70, 89, 255);
        static readonly Color Glass = new Color32(54, 126, 128, 255);
        static readonly Color Copper = new Color32(187, 132, 79, 255);
        static readonly Color Stone = new Color32(145, 177, 174, 255);
        static readonly Color Pine = new Color32(50, 127, 105, 255);
        int district;
        Vector2 home;
        bool floating;
        VertexHelper mesh;
        float unit;
        Vector2 origin;

        public static void Place(Transform parent, float x, float y, float w, float h, int district, bool floating = false)
        {
            var rect = Box(parent, "Городской остров", x, y, w, h);
            var city = rect.gameObject.AddComponent<CityDistrict>();
            city.district = district;
            city.floating = floating;
            city.home = rect.anchoredPosition;
            city.raycastTarget = false;
        }

        void Update()
        {
            if (!floating) return;
            float lift = CapitalMenu.CityMotion ? Mathf.Sin(Time.unscaledTime * .68f) * 4 : 0;
            rectTransform.anchoredPosition = home + Vector2.up * lift;
        }

        Vector2 Iso(float x, float y, float z) =>
            origin + new Vector2(x - y, z - (x + y) * .46f) * unit;

        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color face)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(a, face, Vector2.zero); mesh.AddVert(b, face, Vector2.zero);
            mesh.AddVert(c, face, Vector2.zero); mesh.AddVert(d, face, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2); mesh.AddTriangle(i, i + 2, i + 3);
        }

        void Tile(float x, float y, float w, float d, float z, Color face)
            => Quad(Iso(x,y,z), Iso(x+w,y,z), Iso(x+w,y+d,z), Iso(x,y+d,z), face);

        void Block(float x, float y, float w, float d, float z, float h, Color roof, Color left, Color right)
        {
            float top = z + h;
            Quad(Iso(x,y+d,z), Iso(x+w,y+d,z), Iso(x+w,y+d,top), Iso(x,y+d,top), left);
            Quad(Iso(x+w,y,z), Iso(x+w,y+d,z), Iso(x+w,y+d,top), Iso(x+w,y,top), right);
            Tile(x,y,w,d,top,roof);
        }

        void Building(float x, float y, float w, float d, float height, Color paint, int seed)
        {
            Block(x-2,y-2,w+4,d+4,0,4,Stone,Slate,Panel);
            Block(x,y,w,d,4,height,Color.Lerp(paint,Paper,.36f),paint,Color.Lerp(paint,Ink,.45f));
            for (int floor = 0; floor < (int)((height-8)/9); floor++)
            {
                float z = 10 + floor*9;
                for (int col = 0; col < (int)((w-4)/8); col++)
                {
                    float wx = x+4+col*8;
                    Color light = (col + floor*3 + seed)%5 < 2 ? Gold : Color.Lerp(paint, Ink, .55f);
                    Quad(Iso(wx,y+d,z),Iso(wx+4,y+d,z),Iso(wx+4,y+d,z+4),Iso(wx,y+d,z+4),light);
                }
                for (int col = 0; col < (int)((d-4)/8); col++)
                {
                    float wy = y+4+col*8;
                    Color light = (col*2 + floor + seed)%6 == 0 ? Gold : Color.Lerp(paint,Jade,.28f);
                    Quad(Iso(x+w,wy,z),Iso(x+w,wy+4,z),Iso(x+w,wy+4,z+3),Iso(x+w,wy,z+3),light);
                }
            }
            Block(x-1,y-1,w+2,d+2,height+4,3,Stone,Color.Lerp(paint,Paper,.45f),paint);
            Block(x+4,y+4,w-8,d-8,height+7,5,paint,Slate,Panel);
        }

        void Spire(float x, float y, float h)
        {
            Building(x,y,38,38,h,Glass,2);
            Block(x+4,y+4,30,30,h+12,12,Gold,Stone,Glass);
            Block(x+9,y+9,20,20,h+24,10,Paper,Copper,Slate);
            Block(x+14,y+14,10,10,h+34,8,Gold,Copper,Glass);
            Block(x+18,y+18,2,2,h+42,19,Paper,Gold,Copper);
        }

        void Tree(float x, float y, float size)
        {
            Block(x-1,y-1,2,2,0,8,Copper,Copper,Slate);
            Vector2 tip = Iso(x,y,8+size*2);
            var a=Iso(x-size,y,8); var b=Iso(x,y+size,8); var c=Iso(x+size,y,8);
            Quad(a,b,tip,tip,Pine); Quad(b,c,tip,tip,Color.Lerp(Pine,Jade,.28f));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            mesh = vh;
            mesh.Clear();
            Rect r = rectTransform.rect;
            unit = Mathf.Min(r.width/484, r.height/405);
            origin = r.center + Vector2.down * (52 * unit);
            // Stacked stone bevels, illuminated transit loop and gold curb.
            Block(-105,-105,210,210,-28,8,Slate,Panel,Ink);
            Block(-112,-112,224,224,-20,4,Glass,Jade,Glass);
            Block(-116,-116,232,232,-16,11,Stone,Slate,Color.Lerp(Slate,Ink,.38f));
            Block(-116,-116,232,232,-5,5,Slate,Stone,Glass);
            Tile(-108,-108,216,216,.1f,Color.Lerp(Slate,Glass,.34f));
            Tile(-10,-107,17,214,.2f,Panel); Tile(-108,28,216,15,.3f,Panel);
            for (int p=-99;p<100;p+=16)
            {
                Tile(-2,p,1.3f,7,.4f,Gold); Tile(p,35,7,1.3f,.4f,Gold);
            }
            int v = district % 3;
            Building(-81,-84,38,36,55+v*13,Slate,1);
            Spire(-37,-67,103+v*17);
            Building(16,-89,46,32,55+v*10,Glass,3);
            Building(-93,-23,34,41,38+v*12,Copper,4);
            Building(-53,-17,34,33,76-v*12,Glass,0);
            Building(18,-30,37,43,66-v*18,Stone,6);
            Building(65,-35,31,34,32+v*9,Slate,5);
            Tile(67,7,27,17,1,Jade);
            Building(-85,51,46,29,25+v*6,Stone,3);
            Building(-31,49,21,32,23,Copper,3);
            for (int i=0;i<4;i++) Tree(20+i*20,54,6+i%2);
            for (int i=0;i<5;i++) Tree(-4+i*21,81,8-i%3);
            Block(-72,95,98,3,0,3,Gold,Copper,Slate);
            mesh = null;
        }
    }
}
