using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using UnityEngine;

namespace CapitalBuilder.Economy
{
    [Serializable]
    public sealed class Holding
    {
        public string symbol;
        public long units, costCents, listedUnits;
        public MarketAsset Asset => MarketAsset.Find(symbol);
        public decimal Quantity => units/(Asset.Group==MarketGroup.Coin ? 10000m : 1m);
        public decimal Cost => costCents/100m;
        public decimal Average => units==0 ? 0 : Cost/Quantity;
    }

    [Serializable]
    public sealed class MarketState : ISerializationCallbackReceiver
    {
        public int seed, firstDay;
        public List<Holding> holdings=new List<Holding>();
        public List<long> dailyValues=new List<long>();
        // Currency-cent * simulated millisecond; round cash only on settlement.
        [NonSerialized] public decimal dividendTime,rentTime,upkeepTime,repairTime,taxTime;
        [SerializeField] string[] pending;
        public long lastDividend,lastRent;
        public void OnBeforeSerialize()
        {
            pending=new[]{dividendTime,rentTime,upkeepTime,repairTime,taxTime}
                .Select(x=>x.ToString(CultureInfo.InvariantCulture)).ToArray();
        }
        public void OnAfterDeserialize()
        {
            if(pending==null || pending.Length!=5)return;
            dividendTime=Parse(0); rentTime=Parse(1); upkeepTime=Parse(2); repairTime=Parse(3); taxTime=Parse(4);
        }
        decimal Parse(int i)=>decimal.Parse(pending[i],CultureInfo.InvariantCulture);
    }

    public sealed class InvestmentPortfolio
    {
        readonly MarketState data;
        readonly PortfolioSession owner;
        public int Day => (owner.Clock.Month-1)*30+owner.Clock.Day-1;
        public int Tick=>(int)(owner.Clock.TotalSeconds*MarketPricing.SessionsPerDay*EconomyClock.DaysPerMonth/EconomyClock.MonthSeconds);
        public int Seed => data.seed;
        public int FirstDay => data.firstDay;
        public int Revision { get; private set; }
        public decimal LastDividend => data.lastDividend/100m;
        public decimal LastRent => data.lastRent/100m;
        public decimal TotalPurchases { get; private set; }
        public decimal NetCashFlow { get; private set; }
        public decimal Cost => data.holdings.Sum(h=>h.Cost);
        public decimal Value => data.holdings.Sum(ValueOf);
        public decimal CategoryValue(MarketGroup group)=>data.holdings.Where(h=>h.Asset.Group==group).Sum(ValueOf);
        public decimal ValueOf(Holding h)=>MarketPricing.Round(h.Quantity*Price(h.Asset));
        readonly Dictionary<MarketAsset,decimal> quotes=new Dictionary<MarketAsset,decimal>();
        int quoteTick=-1;
        public decimal Price(MarketAsset a)
        {
            int tick=Tick;if(tick!=quoteTick){quotes.Clear();quoteTick=tick;}
            if(!quotes.TryGetValue(a,out var quote)){quote=MarketPricing.Quote(a,Seed,tick);quotes.Add(a,quote);}
            return quote;
        }
        public Holding Get(MarketAsset a)=>data.holdings.Find(h=>h.symbol==a.Symbol);
        const long MonthMillis=EconomyClock.MonthSeconds*1000;

        internal InvestmentPortfolio(PortfolioSession owner,MarketState state)
        {
            this.owner=owner; data=state;
            if(data.seed==0)
            {
                data.seed=Guid.NewGuid().GetHashCode()|1;
                data.firstDay=Day;
            }
            if(data.holdings==null) data.holdings=new List<Holding>();
            if(data.dailyValues==null) data.dailyValues=new List<long>();
            foreach(var entry in owner.History.Entries)
                if(entry.Kind>=OperationKind.AssetBuy && entry.Kind<=OperationKind.PropertyTax) CountFlow(entry.Kind,entry.Amount);
            Snapshot();
        }

        static long Cents(decimal value)=>(long)(MarketPricing.Round(value)*100);
        public decimal HistoricalValue(int day)
        {
            if(day<data.firstDay || data.dailyValues.Count==0) return 0;
            return data.dailyValues[Math.Min(day-data.firstDay,data.dailyValues.Count-1)]/100m;
        }
        internal void Snapshot()
        {
            // Never omit intermediate days, even if a single frame crosses a month.
            int idx=Day-data.firstDay;
            long value=Cents(Value);
            while(data.dailyValues.Count<=idx) data.dailyValues.Add(value);
            data.dailyValues[idx]=value;
            Revision++;
        }

        public bool Trade(MarketAsset asset,decimal quantity,bool buy,out string result)
        {
            if(buy && asset.Archived){result="Архивная позиция доступна только для продажи.";return false;}
            int scale=asset.Group==MarketGroup.Coin ? 10000 : 1;
            if(quantity<=0 || quantity>1000000000m || quantity*scale!=decimal.Truncate(quantity*scale))
            {
                result=scale==1 ? "Введите целое положительное количество." : "Допустимо до четырёх знаков после запятой.";
                return false;
            }
            long units=(long)(quantity*scale);
            decimal amount=MarketPricing.TradeAmount(Price(asset),quantity,buy);
            var h=Get(asset);
            if(Price(asset)*quantity<.01m){result="Стоимость сделки меньше копейки.";return false;}
            if(buy && (!owner.CanPay(amount) || quantity+(h?.Quantity??0)>1000000000m))
            { result="Недостаточно средств или превышен лимит позиции."; return false; }
            if(!buy && (h==null || units>h.units)){result="Недостаточно активов для продажи.";return false;}
            if(h==null){h=new Holding{symbol=asset.Symbol};data.holdings.Add(h);}
            decimal tax=0;
            if(buy)
            {
                h.costCents+=Cents(amount); h.units+=units;
            }
            else
            {
                long basis=units==h.units ? h.costCents : (long)decimal.Round((decimal)h.costCents*units/h.units,0,MidpointRounding.AwayFromZero);
                tax=IncomeTax.OnInvestmentGain(amount-basis/100m);
                h.costCents-=basis; h.units-=units;
                h.listedUnits=Math.Min(h.units,h.listedUnits);
                if(h.units==0) data.holdings.Remove(h);
            }
            Post(buy ? OperationKind.AssetBuy : OperationKind.AssetSale,buy ? -amount : amount,asset.Name);
            Post(OperationKind.GainTax,-tax,asset.Name);
            Snapshot();
            owner.SaveMarketChange();
            result=(buy?"Куплено: ":"Продано: ")+quantity+" · "+Payroll.Money(amount);
            if(tax>0) result+=" · Налог "+Payroll.Money(tax);
            return true;
        }

        public bool ListForRent(MarketAsset a,int change)
        {
            var h=Get(a);
            if(a.Group!=MarketGroup.Property || h==null || Math.Abs((long)change)!=1 ||
                h.listedUnits+change<0 || h.listedUnits+change>h.units) return false;
            h.listedUnits+=change;
            Revision++; owner.SaveMarketChange();
            return true;
        }

        // Each group of 100 units has the same vacancy distribution, without iterating huge positions.
        static long Affected(long count,int percent,uint offset)
        {
            long n=count%100, start=offset%100;
            return count/100*percent+Math.Max(0,Math.Min(start+n,percent)-start)
                +Math.Min(percent,Math.Max(0,start+n-100));
        }
        public long Occupied(Holding h)
        {
            int month=owner.Clock.Month;
            return h.listedUnits-Affected(h.listedUnits,MarketPricing.VacancyPercent,MarketPricing.Draw(Seed,h.Asset.Key,month));
        }
        public decimal ProjectedIncome()
        {
            decimal net=0;
            foreach(var h in data.holdings)
            {
                var asset=h.Asset;
                if(asset.Group==MarketGroup.Stock){net+=asset.MonthlyIncome*h.Quantity;continue;}
                if(asset.Group!=MarketGroup.Property)continue;
                net+=Occupied(h)*asset.MonthlyIncome;
                net-=asset.BasePrice*MarketPricing.MaintenanceRate*h.Quantity;
                net-=Price(asset)*MarketPricing.MonthlyPropertyTax*h.Quantity;
                long repairs=Affected(h.units,MarketPricing.RepairPercent,MarketPricing.Draw(Seed+1,asset.Key,owner.Clock.Month));
                net-=repairs*asset.BasePrice*MarketPricing.RepairRate;
            }
            return MarketPricing.Round(net);
        }

        internal void Accrue(decimal seconds)
        {
            // Difference of absolute timestamps avoids frame-rate dependent rounding.
            decimal start=owner.Clock.Elapsed;
            decimal ms=decimal.Truncate((start+seconds)*1000)-decimal.Truncate(start*1000);
            if(ms==0) return;
            foreach(var h in data.holdings)
            {
                var a=h.Asset;
                if(a.Group==MarketGroup.Stock) data.dividendTime+=Cents(a.MonthlyIncome*h.Quantity)*ms;
                if(a.Group!=MarketGroup.Property) continue;
                data.rentTime+=Cents(Occupied(h)*a.MonthlyIncome)*ms;
                data.upkeepTime+=Cents(a.BasePrice*MarketPricing.MaintenanceRate*h.Quantity)*ms;
                data.taxTime+=Cents(Price(a)*MarketPricing.MonthlyPropertyTax*h.Quantity)*ms;
                long repairs=Affected(h.units,MarketPricing.RepairPercent,MarketPricing.Draw(Seed+1,a.Key,owner.Clock.Month));
                data.repairTime+=Cents(repairs*a.BasePrice*MarketPricing.RepairRate)*ms;
            }
        }

        void Post(OperationKind kind,decimal amount,string asset,int month=0)
        {
            if(amount==0) return;
            owner.Book(kind,amount,asset,month);
            CountFlow(kind,amount);
        }
        void CountFlow(OperationKind kind,decimal amount)
        {
            NetCashFlow+=amount;
            if(kind==OperationKind.AssetBuy)TotalPurchases-=amount;
        }
        long CloseLine(OperationKind kind,ref decimal sum,bool expense,int month)
        {
            long cents=(long)decimal.Round(sum/(decimal)MonthMillis,0,MidpointRounding.AwayFromZero);
            Post(kind,(expense?-cents:cents)/100m,"",month);
            sum=0;
            return cents;
        }
        internal void CloseMonth(int month)
        {
            data.lastDividend=CloseLine(OperationKind.Dividend,ref data.dividendTime,false,month);
            data.lastRent=CloseLine(OperationKind.Rent,ref data.rentTime,false,month);
            CloseLine(OperationKind.PropertyUpkeep,ref data.upkeepTime,true,month);
            CloseLine(OperationKind.PropertyRepair,ref data.repairTime,true,month);
            CloseLine(OperationKind.PropertyTax,ref data.taxTime,true,month);
        }
    }
}
