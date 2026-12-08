using System;
using System.Globalization;
using System.Linq;
using CapitalBuilder.Economy;
using TMPro;
using UnityEngine;
using static CapitalBuilder.UI.CapitalTheme;

namespace CapitalBuilder.UI
{
    public sealed partial class EarningsScreen
    {
        static readonly string[] PeriodLabels={"Месяц","Полгода","Год","Всё время"};
        static readonly int[] PeriodDays={30,180,360,int.MaxValue};
        const int QuotesPerPage=4;
        int assetPage, chartPeriod, ticket, marketRevision, ledgerPage;
        bool marketHistory;
        bool candles,eventsView;
        int marketSort, eventPage;
        int shownTick=-1;
        string assetSearch="";
        string tradeMessage="";
        MarketAsset selectedAsset;
        RectTransform marketPanel;
        TMP_InputField quantityField;
        decimal ticketQuote;
        TextMeshProUGUI quoteInfo, positionInfo, gainInfo, tradeInfo, incomeInfo, rentInfo, allocationInfo, marketNote;
        MarketChart largeChart;
        MarketAsset[] visibleAssets;
        readonly MarketChart[] previews=new MarketChart[QuotesPerPage];
        readonly TextMeshProUGUI[] prices=new TextMeshProUGUI[QuotesPerPage];
        InvestmentPortfolio Market=>session.Investments;
        static string Rub(decimal amount)=>Payroll.Money(amount);
        static Color GainColor(decimal gain)=>gain<0?Expense:Forest;
        static string Signed(decimal n)=>(n<0?"− ":"+ ")+Rub(Math.Abs(n));

        void MarketContent()
        {
            marketRevision=-1;
            largeChart=null; visibleAssets=null;
            quoteInfo=positionInfo=gainInfo=tradeInfo=incomeInfo=rentInfo=allocationInfo=marketNote=null;
            marketPanel=CardPanel(content,"Инвестиционный рынок",0,103,920,395);
            if(eventsView) EventHistory();
            else if(investmentTab==3)
            {
                if(marketHistory) InvestmentLedger(); else PortfolioView();
            }
            else if(selectedAsset==null) MarketList();
            else if(ticket!=0) TradeView();
            else AssetView();
            RefreshMarket();
        }

        void MarketList()
        {
            var group=(MarketGroup)investmentTab;
            Label(content,"Поиск",315,5,60,38,15,Muted);
            var search=NameInput(content,assetSearch,374,3,155);
            Button(content,"Найти",538,5,80,38,()=>{assetSearch=search.text.Trim();assetPage=0;BuildContent();});
            Button(content,new[]{"Каталог","По цене ↑","По цене ↓","По имени"}[marketSort],626,5,145,38,()=>
            {marketSort=(marketSort+1)%4;assetPage=0;BuildContent();});
            Button(content,"События",780,5,140,38,()=>{eventsView=true;eventPage=0;BuildContent();});
            var filtered=MarketAsset.Catalog.Concat(MarketAsset.Legacy.Where(a=>a.Archived && Market.Get(a)!=null))
                .Where(a=>a.Group==group && (a.Name+" "+a.Symbol+" "+a.Sector).IndexOf(assetSearch,StringComparison.OrdinalIgnoreCase)>=0);
            if(marketSort==1) filtered=filtered.OrderBy(Market.Price);
            if(marketSort==2) filtered=filtered.OrderByDescending(Market.Price);
            if(marketSort==3) filtered=filtered.OrderBy(a=>a.Name);
            var assets=filtered.ToArray();
            visibleAssets=assets.Skip(assetPage*QuotesPerPage).Take(QuotesPerPage).ToArray();
            marketNote=Label(marketPanel,"",17,6,884,32,16,Forest);
            for(int i=0;i<visibleAssets.Length;i++)
            {
                var asset=visibleAssets[i];
                int y=46+i*71;
                var badge=Surface(marketPanel,asset.Symbol,16,y+7,51,43,
                    Ink,Color.Lerp(Forest,Ink,(uint)asset.Key%13/16f),Forest,11);
                if(asset.Group==MarketGroup.Coin && !asset.Archived)GoodsArt.Place(badge.transform,5,1,41,9,asset.Symbol);
                else if(asset.Group==MarketGroup.Stock && !asset.Archived)CatalogArt.Company(badge.transform,5,1,41,asset.Symbol);
                else Label(badge.transform,asset.Symbol,1,0,49,43,asset.Symbol.Length>4?12:15,Paper,true,TextAlignmentOptions.Midline);
                Label(marketPanel,asset.Name,83,y,323,32,19,Ink,true);
                Label(marketPanel,asset.Archived?"Архив · только продажа":asset.Sector,84,y+32,322,24,14,Muted);
                previews[i]=MarketChart.Create(marketPanel,408,y+9,122,36,null);
                prices[i]=Label(marketPanel,"",543,y,192,57,17,Ink,true,TextAlignmentOptions.MidlineRight);
                Button(marketPanel,"Обзор "+asset.Symbol,752,y+7,150,42,()=>
                {
                    selectedAsset=asset; ticket=0; tradeMessage="";BuildContent();
                });
                Rule(marketPanel,16,y+65,888,Border);
            }
            int pages=Math.Max(1,(assets.Length+QuotesPerPage-1)/QuotesPerPage);
            if(assets.Length==0) Label(marketPanel,"Совпадений нет. Измените поиск.",18,65,880,56,22,Muted);
            Label(marketPanel,$"Страница {assetPage+1} из {pages}",18,341,345,40,16,Muted);
            if(assetPage>0) Button(marketPanel,"Назад",589,341,146,40,()=>{assetPage--;BuildContent();});
            if(assetPage+1<pages) Button(marketPanel,"Далее",751,341,150,40,()=>{assetPage++;BuildContent();});
        }
        void EventHistory()
        {
            Label(marketPanel,"Хроника игрового рынка",18,10,700,45,24,Ink,true);
            Button(marketPanel,"Закрыть",760,10,140,36,()=>{eventsView=false;BuildContent();});
            int month=Market.Day/30;
            for(int i=0;i<5;i++)
            {
                int m=month-eventPage*5-i;if(m<0)break;
                Label(marketPanel,$"Год {1+m/12} · {1+m%12:00}     "+MarketPricing.EventText(Market.Seed,m*30),18,69+49*i,884,40,17,Ink);
            }
            if(eventPage>0)Button(marketPanel,"Новее",589,341,146,40,()=>{eventPage--;BuildContent();});
            if(month>=(eventPage+1)*5)Button(marketPanel,"Ранее",751,341,150,40,()=>{eventPage++;BuildContent();});
        }

        void PeriodChart(float y,float height)
        {
            for(int i=0;i<4;i++)
            {
                int period=i;
                Button(marketPanel,PeriodLabels[i],18+i*98,y,91,31,()=>{chartPeriod=period;BuildContent();},period==chartPeriod);
            }
            Button(marketPanel,candles?"Свечи":"Линия",410,y,98,31,()=>{candles=!candles;BuildContent();});
            var caption=Label(marketPanel,"",513,y,387,32,14,Muted,false,TextAlignmentOptions.MidlineRight);
            largeChart=MarketChart.Create(marketPanel,19,y+41,879,height,caption);
            largeChart.Candles=candles;
        }

        void AssetView()
        {
            var a=selectedAsset;
            Label(marketPanel,a.Name+"  ·  "+a.Symbol,18,8,710,43,25,Ink,true);
            Button(marketPanel,"К списку",760,10,140,36,()=>{selectedAsset=null;BuildContent();});
            quoteInfo=Label(marketPanel,"",18,53,877,34,19,Forest,true);
            PeriodChart(96,65);
            positionInfo=Label(marketPanel,"",18,213,879,31,17,Ink);
            gainInfo=Label(marketPanel,"",18,246,879,28,17,Forest,true);
            rentInfo=Label(marketPanel,"",18,277,879,28,15,Muted);
            incomeInfo=Label(marketPanel,string.IsNullOrEmpty(tradeMessage)?a.Description:tradeMessage,18,310,878,28,15,Forest);
            Button(marketPanel,"Купить",18,343,173,39,()=>{ticket=1;tradeMessage="";BuildContent();},true).interactable=!a.Archived;
            Button(marketPanel,"Продать",203,343,172,39,()=>{ticket=-1;tradeMessage="";BuildContent();});
            if(a.Group!=MarketGroup.Property)return;
            Button(marketPanel,"Сдавать +1",490,343,191,39,()=>ListUnit(1));
            Button(marketPanel,"Снять с аренды",693,343,207,39,()=>ListUnit(-1));
        }
        void ListUnit(int change)
        {
            tradeMessage=Market.ListForRent(selectedAsset,change) ? "Настройки аренды сохранены." : "Нет подходящего объекта.";
            incomeInfo.text=tradeMessage;
            RefreshMarket();
        }

        void TradeView()
        {
            bool buy=ticket==1;
            Label(marketPanel,(buy?"Покупка · ":"Продажа · ")+selectedAsset.Name,23,16,873,47,26,Ink,true);
            quoteInfo=Label(marketPanel,"",24,72,870,35,18,Ink);
            Label(marketPanel,selectedAsset.Group==MarketGroup.Coin?"Количество · до 4 знаков после запятой":"Количество · целые единицы",
                24,119,855,30,17,Muted);
            quantityField=NameInput(marketPanel,"1",24,157,369);
            quantityField.characterLimit=16;
            tradeInfo=Label(marketPanel,"",24,216,870,39,19,Ink,true);
            incomeInfo=Label(marketPanel,tradeMessage,24,266,870,49,16,Forest);
            quantityField.onValueChanged.AddListener(_=>QuoteTicket());
            Button(marketPanel,"Отмена",24,338,190,41,()=>{ticket=0;tradeMessage="";BuildContent();});
            Button(marketPanel,"Подтвердить",649,338,249,41,()=>
            {
                if(!Amount(out var n)){incomeInfo.text="Проверьте количество.";return;}
                if(Market.Price(selectedAsset)!=ticketQuote)
                {
                    QuoteTicket();incomeInfo.text="Котировка изменилась. Проверьте сумму или включите паузу.";return;
                }
                if(!Market.Trade(selectedAsset,n,buy,out tradeMessage)){incomeInfo.text=tradeMessage;return;}
                ticket=0;BuildContent();
            },true);
        }
        bool Amount(out decimal quantity)=>decimal.TryParse(quantityField.text.Trim().Replace(',','.'),
            NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out quantity) && quantity>0 && quantity<=1000000000m;
        void QuoteTicket()
        {
            if(!Amount(out var n)){tradeInfo.text="Введите количество";return;}
            ticketQuote=Market.Price(selectedAsset);
            decimal sum=MarketPricing.TradeAmount(ticketQuote,n,ticket==1);
            var h=Market.Get(selectedAsset);
            decimal tax=ticket<0 && h!=null ? IncomeTax.OnInvestmentGain(sum-MarketPricing.Round(n*h.Average)):0;
            tradeInfo.text=ticket==1 ? "Стоимость: "+Rub(sum) : "К получению: "+Rub(sum-tax)+"   ·   Налог: "+Rub(tax);
        }

        void PortfolioView()
        {
            quoteInfo=Label(marketPanel,"",18,8,690,40,23,Ink,true);
            Button(marketPanel,"Операции",748,10,151,35,()=>{marketHistory=true;ledgerPage=0;BuildContent();});
            positionInfo=Label(marketPanel,"",18,55,890,30,18,Ink);
            gainInfo=Label(marketPanel,"",18,90,884,32,19,Forest,true);
            PeriodChart(136,82);
            allocationInfo=Label(marketPanel,"",18,275,884,44,16,Ink);
            incomeInfo=Label(marketPanel,"",18,328,885,44,17,Forest);
        }
        void InvestmentLedger()
        {
            var entries=session.History.Entries.Where(e=>e.Kind>=OperationKind.AssetBuy && e.Kind<=OperationKind.PropertyTax).Reverse().ToArray();
            Label(marketPanel,"История инвестиций",18,8,660,43,25,Ink,true);
            Button(marketPanel,"К портфелю",743,10,157,35,()=>{marketHistory=false;BuildContent();});
            int pages=Math.Max(1,(entries.Length+4)/5);
            for(int i=0;i<5 && ledgerPage*5+i<entries.Length;i++)
            {
                var e=entries[ledgerPage*5+i]; float y=61+i*52;
                Label(marketPanel,e.Date,19,y,161,39,15,Muted);
                Label(marketPanel,OperationTitle(e.Kind)+"  "+e.BusinessName,191,y,460,39,16,Ink);
                Label(marketPanel,Signed(e.Amount),660,y,237,39,18,GainColor(e.Amount),true,TextAlignmentOptions.MidlineRight);
            }
            if(entries.Length==0) Label(marketPanel,"Здесь появятся сделки и выплаты по вашим активам.",18,86,880,52,19,Muted);
            Label(marketPanel,$"Страница {ledgerPage+1} из {pages}",18,339,250,42,16,Muted);
            if(ledgerPage>0)Button(marketPanel,"Новее",589,339,146,39,()=>{ledgerPage--;BuildContent();});
            if(ledgerPage+1<pages)Button(marketPanel,"Ранее",749,339,151,39,()=>{ledgerPage++;BuildContent();});
            displayedEntries=session.History.Entries.Count;
        }
        void RefreshMarket()
        {
            if(eventsView)return;
            if(investmentTab==3 && marketHistory)
            {
                if(displayedEntries!=session.History.Entries.Count)BuildContent();
                return;
            }
            if(marketRevision==Market.Revision && shownTick==Market.Tick)return;
            shownTick=Market.Tick;
            marketRevision=Market.Revision;
            int day=Market.Day, seed=Market.Seed;
            if(visibleAssets!=null)
            {
                marketNote.text=investmentTab==0 ? MarketPricing.EventText(seed,day) :
                    investmentTab==1 ? "Объекты можно сдавать. Содержание и налог начисляются даже без арендаторов." :
                    "Дробные монеты · высокая волатильность";
                marketNote.text="Игровые котировки   /   "+marketNote.text;
                for(int i=0;i<visibleAssets.Length;i++)
                {
                    var a=visibleAssets[i]; decimal price=Market.Price(a);
                    prices[i].text=Rub(price); prices[i].color=GainColor(price-MarketPricing.Price(a,seed,day-1));
                    previews[i].Plot(Math.Max(0,day-30),day,d=>MarketPricing.Price(a,seed,d));
                }
                return;
            }
            int start=Math.Max(0,day-PeriodDays[chartPeriod]+1);
            if(investmentTab==3)
            {
                decimal value=Market.Value,cost=Market.TotalPurchases,gain=value+Market.NetCashFlow;
                quoteInfo.text="Стоимость портфеля: "+Rub(value);
                positionInfo.text="Всего покупок: "+Rub(cost)+"    ·    В текущих позициях: "+Rub(Market.Cost);
                gainInfo.text="Результат с учётом выплат, затрат и налогов: "+Signed(gain)+"  ("+(cost==0?0:100*gain/cost).ToString("0.##")+"%)";
                gainInfo.color=GainColor(gain);
                allocationInfo.text="Распределение:  "+string.Join("     ",new[]{"Акции","Недвижимость","Монеты"}.Select((name,i)=>
                    name+" "+(value==0?0:100*Market.CategoryValue((MarketGroup)i)/value).ToString("0.#")+"%"));
                incomeInfo.text="За прошлый месяц:  дивиденды "+Rub(Market.LastDividend)+"   ·   аренда "+Rub(Market.LastRent);
                largeChart.Plot(Math.Max(start,Market.FirstDay),day,d=>d==day?value:Market.HistoricalValue(d));
                return;
            }
            var asset=selectedAsset; var holding=Market.Get(asset); decimal qty=holding?.Quantity??0;
            quoteInfo.text="Цена: "+Rub(Market.Price(asset))+"     ·     В наличии: "+qty;
            if(ticket!=0){QuoteTicket();return;}
            decimal worth=holding==null?0:Market.ValueOf(holding), profit=worth-(holding?.Cost??0);
            positionInfo.text="Средняя цена: "+Rub(holding?.Average??0)+"     ·     Стоимость позиции: "+Rub(worth);
            gainInfo.text="Прибыль / убыток: "+Signed(profit);gainInfo.color=GainColor(profit);
            if(asset.Group==MarketGroup.Property)
                rentInfo.text="Аренда: "+Rub(asset.MonthlyIncome)+"/мес.   ·   Выставлено: "+(holding?.listedUnits??0)+"   ·   С арендатором: "+(holding==null?0:Market.Occupied(holding));
            else rentInfo.text=asset.MonthlyIncome>0 ? "Дивиденды: "+Rub(asset.MonthlyIncome)+" за акцию за полный месяц владения." :
                "Доход зависит от изменения цены.";
            largeChart.SlotsPerDay=MarketPricing.SessionsPerDay;
            largeChart.Plot(start*MarketPricing.SessionsPerDay,Market.Tick,t=>MarketPricing.Quote(asset,seed,t));
            decimal first=MarketPricing.Price(asset,seed,start);
            quoteInfo.text+=$"   ·   {(Market.Price(asset)/first-1)*100:+0.##;-0.##;0}%   ·   Мин. {largeChart.Low:N2}   Макс. {largeChart.High:N2}";
        }
    }
}
