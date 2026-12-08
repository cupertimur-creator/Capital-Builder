using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CapitalBuilder.Economy
{
    public enum OperationKind { Salary, Resignation, JobChange, IncomeTax, OpenBusiness, UpgradeBusiness,
        SellBusiness, BusinessRevenue, BusinessExpenses, BusinessTax,
        AssetBuy, AssetSale, GainTax, Dividend, Rent, PropertyUpkeep, PropertyRepair, PropertyTax,
        GoodsBuy, GoodsSale, Living, Service, TransportTax, BankIn, BankOut, Interest, Borrow, Principal, LoanInterest,
        CodeReward, GoldCardIssued, GoldCardPayment }

    [Serializable]
    public sealed class FinancialOperation
    {
        [SerializeField] OperationKind kind;
        [SerializeField] int month, day;
        [SerializeField] string amount;
        [SerializeField] string businessName;
        public string BusinessName => businessName;
        public OperationKind Kind => kind;
        public int Month => month;
        public string Date => $"{day:00}.{(month-1)%12+1:00} · Год {(month-1)/12+1}";
        public decimal Amount => decimal.Parse(amount, CultureInfo.InvariantCulture);

        public FinancialOperation(OperationKind kind, int month, int day, decimal value,string businessName=null)
        {
            this.kind = kind;
            this.month = month;
            this.day = day;
            amount = value.ToString(CultureInfo.InvariantCulture);
            this.businessName=businessName;
        }
    }

    public sealed class FinancialHistory
    {
        readonly List<FinancialOperation> entries;
        readonly Dictionary<int, decimal> monthly = new Dictionary<int, decimal>();
        readonly Dictionary<int, decimal> yearly = new Dictionary<int, decimal>();
        public IReadOnlyList<FinancialOperation> Entries => entries;
        public decimal TotalTax { get; private set; }

        public FinancialHistory(List<FinancialOperation> entries)
        {
            this.entries = entries;
            foreach (var entry in entries)
                if (IsTax(entry.Kind))
                    CountTax(entry.Month, -entry.Amount);
        }

        public decimal MonthTax(int month) => monthly.TryGetValue(month, out var value) ? value : 0;
        static bool IsTax(OperationKind kind)=>kind==OperationKind.IncomeTax || kind==OperationKind.BusinessTax ||
            kind==OperationKind.GainTax || kind==OperationKind.PropertyTax || kind==OperationKind.TransportTax;

        internal void RecordMarket(OperationKind kind,int month,int day,decimal amount,string asset)
        {
            entries.Add(new FinancialOperation(kind,month,day,amount,asset));
            if(IsTax(kind)) CountTax(month,-amount);
        }
        public decimal YearTax(int year) => yearly.TryGetValue(year, out var value) ? value : 0;

        void CountTax(int month, decimal tax)
        {
            int year = (month - 1) / 12 + 1;
            monthly[month] = MonthTax(month) + tax;
            yearly[year] = YearTax(year) + tax;
            TotalTax += tax;
        }

        public void RecordSalary(OperationKind kind, int month, int day, decimal gross, decimal tax)
        {
            entries.Add(new FinancialOperation(kind, month, day, gross));
            if (tax == 0) return;
            entries.Add(new FinancialOperation(OperationKind.IncomeTax, month, day, -tax));
            CountTax(month, tax);
        }

        internal void RecordBusiness(OperationKind kind,int month,int day,decimal amount,string name)
        {
            if(amount==0) return;
            entries.Add(new FinancialOperation(kind,month,day,amount,name));
            if(kind==OperationKind.BusinessTax) CountTax(month,-amount);
        }
    }
}
