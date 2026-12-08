using System;
using System.Linq;
using CapitalBuilder.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static CapitalBuilder.UI.CapitalTheme;

namespace CapitalBuilder.UI
{
    public sealed partial class EarningsScreen
    {
        int goodsGroup,goodsSort;
        bool ownedGoods;
        string goodsQuery="",houseMessage="";
        Product offered;
        Possession selling;

        static RectTransform ScrollList(RectTransform parent,string name,float x,float y,float width,float height,float listHeight)
        {
            var viewport=Box(parent,name,x,y,width,height);
            viewport.gameObject.AddComponent<Image>().color=Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();
            var list=Box(viewport,"Список",0,0,width,Mathf.Max(height,listHeight));
            scroll.viewport=viewport;scroll.content=list;scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=32;
            return list;
        }
        void OpenCollection(bool owned)
        {
            ownedGoods=owned; offered=null; selling=null;houseMessage="";SelectSection(3);
        }
        void Shop()
        {
            Button(content,"Каталог",534,4,173,38,()=>OpenCollection(false),!ownedGoods);
            Button(content,"Моё имущество",718,4,202,38,()=>OpenCollection(true),ownedGoods);
            if(offered!=null){ProductDetail();return;}
            for(int i=0;i<PropertyCatalog.Groups.Length;i++)
            {
                int group=i;
                Button(content,PropertyCatalog.Groups[i],i*116,54,109,37,()=>
                {goodsGroup=group;goodsQuery="";houseMessage="";BuildContent();},goodsGroup==i);
            }
            Label(content,"Поиск",0,102,72,41,17,Muted);
            var query=NameInput(content,goodsQuery,77,102,211);
            Button(content,"Найти",298,104,96,39,()=>{goodsQuery=query.text.Trim();BuildContent();});
            Button(content,new[]{"По умолчанию","Дешевле","Дороже"}[goodsSort],406,104,139,39,()=>{goodsSort=(goodsSort+1)%3;BuildContent();});
            Label(content,"Свободно: гараж "+session.Home.Free(GoodsGroup.Garages)+" · ангар "+session.Home.Free(GoodsGroup.Hangars)+
                " · причал "+session.Home.Free(GoodsGroup.Berths),555,103,365,40,15,Muted);
            var rows=ownedGoods?session.Home.items.Select(x=>(product:x.Item,owned:x)):
                PropertyCatalog.Items.Select(x=>(product:x,owned:(Possession)null));
            rows=rows.Where(x=>(int)x.product.Group==goodsGroup && x.product.Name.IndexOf(goodsQuery,StringComparison.OrdinalIgnoreCase)>=0);
            if(goodsSort==1)rows=rows.OrderBy(x=>x.product.Price);
            if(goodsSort==2)rows=rows.OrderByDescending(x=>x.product.Price);
            var goods=rows.ToArray();
            var list=ScrollList(content,"Витрина",0,156,920,292,goods.Length*73);
            for(int i=0;i<goods.Length;i++)
            {
                var row=goods[i];var p=row.product;
                var card=CardPanel(list,p.Name,0,i*73,917,67);
                CatalogArt.Product(card,15,10,49,p);
                Label(card,p.Name,79,4,435,35,20,Ink,true);
                Label(card,p.Capacity>0?$"Хранение · {p.Capacity} мест":PropertyCatalog.Groups[goodsGroup],80,37,390,24,15,Muted);
                Label(card,Rub(row.owned?.Value(session.Clock.Month)??p.Price),489,4,245,30,18,Forest,true);
                Label(card,Rub(p.Monthly)+" / месяц",489,35,245,25,14,Muted);
                Button(card,ownedGoods?"Управлять":"Подробнее",742,13,157,39,()=>{offered=p;selling=row.owned;houseMessage="";BuildContent();});
            }
            if(goods.Length==0)Label(list,"В этой подборке пока нет имущества.",16,16,856,53,21,Muted);
            Label(content,houseMessage==""?"Питание и владение: "+Rub(session.Home.Monthly)+" в месяц":houseMessage,0,456,610,44,16,Muted);
            Button(content,session.Home.frugal?"Бюджет: экономный":"Бюджет: обычный",633,458,284,39,()=>
            {session.Home.frugal=!session.Home.frugal;session.SaveMarketChange();houseMessage="";BuildContent();});
        }
        void ProductDetail()
        {
            var p=offered;var panel=CardPanel(content,"Сделка с имуществом",0,63,920,426);
            CatalogArt.Product(panel,24,22,82,p);
            Label(panel,p.Name,131,18,758,57,29,Ink,true);
            Label(panel,PropertyCatalog.Groups[(int)p.Group],132,77,746,29,16,Muted);
            Label(panel,(selling==null?"Цена покупки: ":"Цена продажи: ")+Rub(selling?.Value(session.Clock.Month)??p.Price),24,125,867,42,23,Forest,true);
            Label(panel,$"Содержание: {Rub(p.Service)}     Страховка: {Rub(p.Insurance)}     Транспортный налог: {Rub(p.Tax)}\n"+
                $"Персонал: {Rub(p.Staff)}     Всего за полный месяц: {Rub(p.Monthly)}",24,180,867,72,18,Ink);
            string storage=p.Storage.HasValue?"Требуется место: "+PropertyCatalog.Groups[(int)p.Storage.Value]:
                p.Capacity>0?"Вместимость: "+p.Capacity+" мест":"Отдельное место хранения не требуется.";
            if(selling!=null && selling.pledge>0 && !session.Bank.contracts[selling.pledge-1].closed)
                storage="Залог: выручка сначала погасит ипотеку. Непокрытый остаток долга сохранится.";
            Label(panel,storage,24,265,866,34,17,Muted);
            Label(panel,houseMessage,24,304,866,35,17,Expense);
            Button(panel,"Назад",24,359,166,43,()=>{offered=null;selling=null;BuildContent();});
            Button(panel,selling==null?"Подтвердить покупку":"Подтвердить продажу",598,359,299,43,()=>
            {
                houseMessage=selling==null?session.Buy(p):session.Sell(selling);
                if(houseMessage=="Покупка оформлена."||houseMessage=="Имущество продано."){offered=null;selling=null;}
                BuildContent();
            },true);
        }
    }
}
