using System;
using System.Globalization;
using System.Collections.Generic;
using UnityEngine;

namespace CapitalBuilder.Economy
{
    [Serializable]
    public sealed class Business : ISerializationCallbackReceiver
    {
        [Serializable]
        public sealed class Statement
        {
            public int month;
            public long sales,expenses;
        }
        public List<Statement> statements=new List<Statement>();
        [SerializeField] int hires,branches,marketing;
        public int Sites=>1+branches;
        public int Employees=>hires;
        public int Marketing=>marketing;
        public decimal Demand {get;private set;}=1;
        public decimal Seasonal {get;private set;}=1;
        public decimal Competition {get;private set;}=1;
        public decimal BranchPrice=>Kind.Price*(1+.12m*branches);
        public decimal Wages=>Round(hires*Kind.Expenses*.095m);
        public decimal AdBudget=>Round(marketing*.08m*Kind.Expenses*Sites);
        [SerializeField] string type, title, capital, salesTime, costTime;
        [SerializeField] int level;
        [SerializeField] bool paused, sold;
        decimal invested, revenueSeconds, expenseSeconds;
        [NonSerialized] BusinessKind kind;
        public BusinessKind Kind => kind ?? (kind=BusinessKind.Find(type));
        public string Name => title;
        public int Level => level;
        public bool Sold => sold;
        public bool Running => !paused && !sold;
        public decimal Invested => invested;
        public decimal Resale => Round(invested*.70m);
        public decimal Revenue => Round(Kind.RevenueAt(level)*(Sites+Math.Min(hires,Sites*4)*.085m)*
            Demand*Seasonal*Competition*(1+marketing*.065m));
        public decimal Expenses => Kind.ExpensesAt(level)*Sites+Wages+AdBudget;
        public decimal PendingRevenue => Round(revenueSeconds/EconomyClock.MonthSeconds);
        public decimal PendingExpenses => Round(expenseSeconds/EconomyClock.MonthSeconds);
        static decimal Round(decimal value) => decimal.Round(value,2,MidpointRounding.AwayFromZero);

        internal Business(BusinessKind kind,string name)
        {
            this.kind=kind; type=kind.Id; level=1; invested=kind.Price;
            Rename(name);
        }

        internal void Rename(string text)
        {
            string clean=(text??"").Trim().Replace('\n',' ').Replace('\r',' ');
            title=clean.Length==0 ? Kind.Title : clean.Substring(0,Math.Min(24,clean.Length));
        }

        internal void Advance(decimal seconds)
        {
            if (!Running) return;
            revenueSeconds+=Revenue*seconds;
            expenseSeconds+=Expenses*seconds;
        }

        internal void Upgrade() { invested+=Kind.UpgradePrice(level); level++; }
        internal void Conditions(int seed,int month)
        {
            int key=0;foreach(char c in type)key=unchecked(key*31+c);
            Demand=1+MarketPricing.Demand(seed,month-1)+((int)(MarketPricing.Draw(seed,key,month)%43)-21)/100m;
            Seasonal=1+(decimal)Math.Sin(2*Math.PI*((month+(uint)key%12)%12)/12)*.12m;
            Competition=.84m+MarketPricing.Draw(seed+31,key,month/2)%21/100m;
        }
        internal void Staff(int delta)=>hires+=delta;
        internal void Advertise()=>marketing=(marketing+1)%4;
        internal void Expand(){invested+=BranchPrice;branches++;}
        internal void Report(int month)
        {
            if(statements==null)statements=new List<Statement>();
            statements.Add(new Statement{month=month,sales=(long)(PendingRevenue*100),expenses=(long)(PendingExpenses*100)});
        }
        internal void SetPaused(bool value) => paused=value;
        internal void Sell() => sold=true;
        internal void ClearMonth() { revenueSeconds=0; expenseSeconds=0; }
        public void OnBeforeSerialize()
        {
            capital=invested.ToString(CultureInfo.InvariantCulture);
            salesTime=revenueSeconds.ToString(CultureInfo.InvariantCulture);
            costTime=expenseSeconds.ToString(CultureInfo.InvariantCulture);
        }

        public void OnAfterDeserialize()
        {
            invested=decimal.Parse(capital,CultureInfo.InvariantCulture);
            revenueSeconds=decimal.Parse(salesTime,CultureInfo.InvariantCulture);
            expenseSeconds=decimal.Parse(costTime,CultureInfo.InvariantCulture);
        }
    }
}
