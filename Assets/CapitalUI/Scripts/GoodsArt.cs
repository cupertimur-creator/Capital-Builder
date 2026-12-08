using UnityEngine;
using UnityEngine.UI;
using static CapitalBuilder.UI.CapitalTheme;

namespace CapitalBuilder.UI
{
    // Original vector pictograms, drawn directly in the Unity canvas.
    public sealed class GoodsArt : MaskableGraphic
    {
        int kind,variant;
        public static void Place(Transform parent,float x,float y,float size,int kind,string id)
        {
            var art=Box(parent,id,x,y,size,size).gameObject.AddComponent<GoodsArt>();
            art.kind=kind;foreach(char c in id)art.variant=unchecked(art.variant*31+c);
            art.raycastTarget=false;
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var r=rectTransform.rect;
            void Poly(Color tint,params Vector2[] pts)
            {
                int n=mesh.currentVertCount;
                foreach(var p in pts)mesh.AddVert(new Vector2(r.xMin+p.x*r.width/32,r.yMin+p.y*r.height/32),tint,Vector2.zero);
                for(int i=1;i<pts.Length-1;i++)mesh.AddTriangle(n,n+i,n+i+1);
            }
            Vector2 P(float x,float y)=>new Vector2(x,y);
            void Rect(float x,float y,float w,float h,Color c)=>Poly(c,P(x,y),P(x+w,y),P(x+w,y+h),P(x,y+h));
            Color body=Color.Lerp(Forest,Ink,(uint)variant%11/15f);
            Rect(0,0,32,32,Mint);
            switch(kind)
            {
                case 8:
                    int serial=int.Parse(gameObject.name.Substring(5));
                    int sides=3+serial%7;
                    var points=new Vector2[sides];
                    for(int i=0;i<sides;i++)
                    {
                        float angle=i*2*Mathf.PI/sides+.5f;
                        points[i]=P(16+12*Mathf.Cos(angle),17+12*Mathf.Sin(angle));
                    }
                    Poly(body,points);
                    for(int i=0;i<=serial/7;i++)Rect(8+i*2.7f,15,1.8f,5,Jade);
                    break;
                case 9:
                    var symbol=gameObject.name;
                    switch(symbol)
                    {
                        case "BTC":
                            Rect(9,7,3,18,body);Rect(13,24,2,4,body);Rect(17,24,2,4,body);
                            Rect(9,22,12,3,body);Rect(9,15,12,3,body);Rect(9,7,12,3,body);
                            Rect(20,17,3,6,body);Rect(21,9,3,7,body);Rect(13,4,2,4,body);Rect(17,4,2,4,body);break;
                        case "ETH":
                            Poly(body,P(7,15),P(16,30),P(25,15),P(16,10));Poly(Forest,P(7,12),P(16,3),P(25,12),P(16,8));break;
                        case "SOL":
                            for(int k=0;k<3;k++)Poly(k==1?body:Forest,P(4,6+8*k),P(24,6+8*k),P(29,11+8*k),P(9,11+8*k));break;
                        case "XRP":
                            Poly(body,P(2,27),P(7,27),P(16,19),P(25,27),P(30,27),P(19,15),P(13,15));
                            Poly(body,P(2,5),P(7,5),P(16,13),P(25,5),P(30,5),P(19,17),P(13,17));break;
                        case "BNB":
                            Poly(body,P(3,16),P(16,29),P(29,16),P(16,3));Poly(Mint,P(8,16),P(16,24),P(24,16),P(16,8));
                            Poly(body,P(12,16),P(16,20),P(20,16),P(16,12));break;
                        case "DOGE":
                            Rect(9,6,4,21,body);Rect(8,6,13,3,body);Rect(8,24,13,3,body);Rect(20,9,4,15,body);Rect(5,15,13,2,body);break;
                        case "ADA":
                            for(int k=0;k<12;k++){float a=k*Mathf.PI/6;float d=k%2==0?10:6;Rect(15+d*Mathf.Cos(a),15+d*Mathf.Sin(a),2.6f,2.6f,body);}break;
                        case "LTC":
                            Poly(body,P(7,6),P(13,27),P(18,27),P(13,11),P(25,11),P(23,6));Poly(Forest,P(5,13),P(22,20),P(21,17),P(4,10));break;
                        case "AVAX":
                            Poly(body,P(2,6),P(16,28),P(20,22),P(11,6));Poly(body,P(15,6),P(23,18),P(30,6));break;
                        case "TON":
                            Poly(body,P(2,25),P(30,25),P(16,3));Poly(Mint,P(7,22),P(14,22),P(14,11));Poly(Mint,P(18,11),P(18,22),P(25,22));break;
                    }
                    break;
                case 0:
                    Poly(body,P(2,11),P(4,17),P(10,18),P(14,23),P(22,22),P(26,17),P(30,15),P(30,11));
                    Rect(7,8,4,5,Ink);Rect(23,8,4,5,Ink);break;
                case 2:
                    Poly(body,P(2,14),P(13,17),P(11,28),P(15,27),P(21,18),P(29,17),P(30,15),P(20,14),P(12,5),P(9,5),P(13,14));break;
                case 4:
                    Poly(body,P(2,15),P(30,15),P(23,8),P(8,8));Rect(10,16,12,4,Forest);Rect(13,21,6,3,Ink);break;
                case 7:
                    Poly(body,P(4,19),P(9,24),P(23,24),P(28,19),P(16,6));Rect(9,18,14,2,Jade);break;
                default:
                    Poly(body,P(2,19),P(16,27),P(30,19));Rect(5,6,22,13,body);
                    Rect(9,6,14,10,Mint);Rect(10,9,12,2,Jade);break;
            }
        }
    }
}
