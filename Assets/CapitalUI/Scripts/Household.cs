using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace CapitalBuilder.Economy
{
    [Serializable]
    public sealed class Possession
    {
        public string id;
        public int month,pledge;
        public Product Item=>PropertyCatalog.Find(id);
        public decimal Value(int now)=>Item.Resale(now-month);
    }

    [Serializable]
    public sealed class Household : ISerializationCallbackReceiver
    {
        public List<Possession> items=new List<Possession>();
        public bool frugal;
        [SerializeField] string pendingLiving,pendingService,pendingTax;
        decimal living,service,tax,serviceRate,taxRate;
        decimal LivingRate=>(frugal?PropertyCatalog.EconomyFood:PropertyCatalog.Food)+PropertyCatalog.Utilities;
        public decimal Monthly=>LivingRate+serviceRate+taxRate;
        public decimal Worth(int month)=>items.Sum(x=>x.Value(month));
        public int Free(GoodsGroup storage)=>items.Where(x=>x.Item.Group==storage).Sum(x=>x.Item.Capacity)-
            items.Count(x=>x.Item.Storage==storage);
        public bool Fits(Product p)=>!p.Storage.HasValue || Free(p.Storage.Value)>0;
        internal Possession Add(Product p,int month)
        {
            var item=new Possession{id=p.Id,month=month};items.Add(item);
            serviceRate+=p.Monthly-p.Tax;taxRate+=p.Tax;return item;
        }
        internal bool Remove(Possession item)
        {
            var p=item.Item;
            if(p.Capacity>0 && Free(p.Group)<p.Capacity || !items.Remove(item))return false;
            serviceRate-=p.Monthly-p.Tax;taxRate-=p.Tax;return true;
        }
        internal void Accrue(decimal seconds)
        {living+=LivingRate*seconds;service+=serviceRate*seconds;tax+=taxRate*seconds;}
        internal void Close(PortfolioSession s,int month)
        {
            decimal bills=MarketPricing.Round(living/EconomyClock.MonthSeconds);
            bool support=!s.HasGoldCard && frugal && s.Employment.Current==null && items.Count==0 && s.FirmWorth==0 &&
                s.Bank.Deposits==0 && s.Investments.Value==0;
            if(support)bills=Math.Min(bills,Math.Max(0,s.Payroll.Balance));
            s.Book(OperationKind.Living,-bills,support?"Экономный бюджет · помощь с базовыми расходами":"Питание и коммунальные услуги",month);
            s.Book(OperationKind.Service,-MarketPricing.Round(service/EconomyClock.MonthSeconds),"Сервис, страховка и персонал",month);
            s.Book(OperationKind.TransportTax,-MarketPricing.Round(tax/EconomyClock.MonthSeconds),"Транспортный налог",month);
            living=service=tax=0;
        }
        public void OnBeforeSerialize()
        {
            pendingLiving=living.ToString(CultureInfo.InvariantCulture);pendingService=service.ToString(CultureInfo.InvariantCulture);
            pendingTax=tax.ToString(CultureInfo.InvariantCulture);
        }
        public void OnAfterDeserialize()
        {
            living=Parse(pendingLiving);service=Parse(pendingService);tax=Parse(pendingTax);
            if(items==null)items=new List<Possession>();
            serviceRate=items.Sum(x=>x.Item.Monthly-x.Item.Tax);taxRate=items.Sum(x=>x.Item.Tax);
        }
        static decimal Parse(string s)=>string.IsNullOrEmpty(s)?0:decimal.Parse(s,CultureInfo.InvariantCulture);
    }
}
