using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static CapitalBuilder.UI.CapitalTheme;

namespace CapitalBuilder.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MarketChart : MaskableGraphic, IPointerEnterHandler, IPointerExitHandler
    {
        int first,last,cursor=-1;
        bool hovering;
        decimal[] samples=new decimal[0];
        decimal low,high;
        decimal[] opens,highs,lows;
        public bool Candles;
        public int SlotsPerDay=1;
        const int ChunkSize=32;
        readonly Dictionary<int,(decimal high,decimal low,decimal close)> chunks=new Dictionary<int,(decimal,decimal,decimal)>();
        public decimal Low=>low;
        public decimal High=>high;
        TextMeshProUGUI caption;
        public static MarketChart Create(Transform parent,float x,float y,float w,float h,TextMeshProUGUI caption)
        {
            var g=Box(parent,"График",x,y,w,h).gameObject.AddComponent<MarketChart>();
            g.caption=caption; g.raycastTarget=caption!=null;
            return g;
        }
        public void Plot(int start,int end,Func<int,decimal> read)
        {
            first=start; last=end;
            int days=end-start+1;
            int count=Candles?Math.Min(90,end/SlotsPerDay-start/SlotsPerDay+1):Math.Min(caption?720:96,days);
            if(samples.Length!=count || opens==null)
            {samples=new decimal[count];opens=new decimal[count];highs=new decimal[count];lows=new decimal[count];}
            low=decimal.MaxValue;high=decimal.MinValue;
            for(int i=0;i<count;i++)
            {
                int begin=i==0?start:Boundary(i,count);
                int finish=i+1==count?end:Boundary(i+1,count)-1;
                decimal open=read(Math.Max(start,begin-1)),close=open,top=open,bottom=open;
                int d=begin;
                while(d<=finish)
                {
                    if(d%ChunkSize==0 && d+ChunkSize-1<=finish && d+ChunkSize<=end)
                    {
                        if(!chunks.TryGetValue(d,out var chunk))
                        {
                            decimal hi=decimal.MinValue,lo=decimal.MaxValue,v=0;
                            for(int k=0;k<ChunkSize;k++){v=read(d+k);hi=Math.Max(hi,v);lo=Math.Min(lo,v);}
                            chunk=(hi,lo,v);chunks.Add(d,chunk);
                        }
                        top=Math.Max(top,chunk.high);bottom=Math.Min(bottom,chunk.low);close=chunk.close;d+=ChunkSize;
                    }
                    else {close=read(d++);top=Math.Max(top,close);bottom=Math.Min(bottom,close);}
                }
                opens[i]=open;highs[i]=top;lows[i]=bottom;samples[i]=close;
                low=Math.Min(low,bottom);high=Math.Max(high,top);
            }
            color=samples[count-1]>=samples[0]?Forest:new Color32(169,50,60,255);
            cursor=Math.Min(cursor,count-1); Caption(); SetVerticesDirty();
        }
        int Boundary(int i,int count)
        {
            if(Candles)return (first/SlotsPerDay+(int)((long)(last/SlotsPerDay-first/SlotsPerDay+1)*i/count))*SlotsPerDay;
            return first+(int)((long)(last-first+1)*i/count);
        }
        int TickAt(int i)=>i+1==samples.Length?last:Boundary(i+1,samples.Length)-1;
        Vector2 Point(int i)=>Point(i,samples[i]);
        Vector2 Point(int i,decimal value)
        {
            var r=rectTransform.rect;
            float y=high==low?.5f:(float)((value-low)/(high-low));
            return new Vector2(r.xMin+2+(r.width-4)*i/Math.Max(1,samples.Length-1),r.yMin+3+(r.height-6)*y);
        }
        static void Line(VertexHelper vh,Vector2 a,Vector2 b,Color tint,float width)
        {
            Vector2 d=(b-a).normalized;
            Vector2 n=new Vector2(-d.y,d.x)*width*.5f;
            int j=vh.currentVertCount;
            vh.AddVert(a-n,tint,Vector2.zero); vh.AddVert(a+n,tint,Vector2.zero);
            vh.AddVert(b+n,tint,Vector2.zero); vh.AddVert(b-n,tint,Vector2.zero);
            vh.AddTriangle(j,j+1,j+2); vh.AddTriangle(j,j+2,j+3);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var r=rectTransform.rect;
            for(int i=0;i<3;i++)
            {
                float y=r.yMin+3+(r.height-6)*i/2;
                Line(vh,new Vector2(r.xMin,y),new Vector2(r.xMax,y),Border,1);
            }
            if(Candles)
            {
                for(int i=0;i<samples.Length;i++)
                {
                    Color tint=samples[i]>=opens[i]?Forest:new Color32(169,50,60,255);
                    Line(vh,Point(i,lows[i]),Point(i,highs[i]),tint,1);
                    Line(vh,Point(i,opens[i]),Point(i)+Vector2.up*.5f,tint,Mathf.Clamp(r.width/samples.Length*.65f,2,12));
                }
            }
            else for(int i=1;i<samples.Length;i++)Line(vh,Point(i-1),Point(i),color,2);
            if(samples.Length==1)Line(vh,Point(0),Point(0)+Vector2.right*5,color,3);
            if(cursor>=0)Line(vh,new Vector2(Point(cursor).x,r.yMin),new Vector2(Point(cursor).x,r.yMax),Muted,1);
        }
        public void OnPointerEnter(PointerEventData e){hovering=true;}
        void Update()
        {
            if(!hovering || samples.Length==0)return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,Input.mousePosition,null,out var p);
            int idx=Mathf.RoundToInt(Mathf.InverseLerp(rectTransform.rect.xMin,rectTransform.rect.xMax,p.x)*(samples.Length-1));
            if(idx==cursor)return;
            cursor=idx;Caption();SetVerticesDirty();
        }
        public void OnPointerExit(PointerEventData e){hovering=false;cursor=-1;Caption();SetVerticesDirty();}
        void Caption()
        {
            if(!caption || samples.Length==0)return;
            int i=cursor<0?samples.Length-1:cursor, tick=TickAt(i),day=tick/SlotsPerDay;
            string hour=SlotsPerDay==1?"":$"  {tick%SlotsPerDay*24/SlotsPerDay:00}:00";
            caption.text=$"{day%30+1:00}.{day/30%12+1:00} · Год {day/360+1}{hour}     {Economy.Payroll.Money(samples[i])}";
            if(Candles && cursor>=0)caption.text=$"О {opens[i]:0.##}   В {highs[i]:0.##}   Н {lows[i]:0.##}   З {samples[i]:0.##}";
        }
    }
}
