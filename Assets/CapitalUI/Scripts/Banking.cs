using System;
using System.Collections.Generic;
using System.Linq;

namespace CapitalBuilder.Economy
{
    public enum BankPlan { Savings, Fixed, Compound, Consumer, Mortgage }
    public static class BankTerms
    {
        public static readonly string[] Names={"Накопительный счёт","Срочный вклад","Вклад с капитализацией","Потребительский кредит","Ипотека"};
        public static readonly decimal[] Annual={.045m,.07m,.082m,.19m,.115m};
        public static readonly int[] Months={0,6,12,24,180};
        public const decimal MortgageShare=.75m, MaxBurden=.40m;
    }

    [Serializable]
    public sealed class Contract
    {
        public BankPlan plan;
        public int number,paidMonths,openedMonth,term,lateMonths;
        public long originalCents,balanceCents,interestCents,dueCents,principalDeltaCents;
        public int rateBps;
        public bool closed;
        // Basis: thousandths of a simulated second. The first due date is one full month after opening.
        public long openedMs,lastMs,interestRemainder;
        public decimal Original=>originalCents/100m;
        public decimal Balance=>balanceCents/100m;
        public decimal Interest=>interestCents/100m;
        public decimal Rate=>rateBps/10000m;
        public bool Loan=>plan==BankPlan.Consumer || plan==BankPlan.Mortgage;
        public decimal NextPrincipal=>Math.Min(Balance,MarketPricing.Round(Original/Math.Max(1,term)));
        public decimal Payment=>NextPrincipal+MarketPricing.Round(Balance*Rate/12);
        public decimal FullCost
        {
            get
            {
                decimal remaining=Original,interest=0,part=MarketPricing.Round(Original/Math.Max(1,term));
                for(int i=1;i<=term;i++)
                {interest+=MarketPricing.Round(remaining*Rate/12);remaining-=Math.Min(part,remaining);}
                return Original+interest;
            }
        }
    }
    [Serializable]
    public sealed class BankBook
    {
        public List<Contract> contracts=new List<Contract>();
        public decimal Deposits=>contracts.Where(c=>!c.closed&&!c.Loan).Sum(c=>c.Balance+c.Interest);
        public decimal Debt=>contracts.Where(c=>!c.closed&&c.Loan).Sum(c=>c.Balance+c.Interest);
        public decimal Payments=>contracts.Where(c=>!c.closed&&c.Loan).Sum(c=>c.Payment);
    }
    public sealed partial class PortfolioSession
    {
        public BankBook Bank=>save.bank;
        long NowMs=>(long)(Clock.TotalSeconds*1000);
        const long MonthMs=EconomyClock.MonthSeconds*1000;
        long nextBankDue;
        static long Cents(decimal value)=>checked((long)(MarketPricing.Round(value)*100));
        public decimal RecurringIncome=>IncomeTax.TakeHome(Employment.Current?.Salary??0)+
            Businesses.Where(f=>f.Running).Sum(f=>f.Revenue-f.Expenses-IncomeTax.OnProfit(f.Revenue-f.Expenses))+
            Investments.ProjectedIncome();
        public string StartContract(BankPlan plan,decimal amount,Product home=null)
        {
            if(plan!=BankPlan.Mortgage && home!=null)return "Жильё оформляется только по ипотеке.";
            if(plan==BankPlan.Mortgage)
            {
                if(home==null || home.Group!=GoodsGroup.Homes)return "Выберите жильё для ипотеки.";
                amount=MarketPricing.Round(home.Price*BankTerms.MortgageShare);
                if(!CanPay(home.Price-amount))return "Не хватает денег на первоначальный взнос.";
            }
            if(amount<100 || amount>10000000000000m || amount!=MarketPricing.Round(amount))return "Введите сумму от 100 ₽, до копеек.";
            var c=new Contract{plan=plan,number=Bank.contracts.Count+1,openedMonth=Clock.Month,openedMs=NowMs,lastMs=NowMs,
                originalCents=Cents(amount),balanceCents=Cents(amount),term=BankTerms.Months[(int)plan],rateBps=(int)(BankTerms.Annual[(int)plan]*10000)};
            if(c.Loan)
            {
                if(Bank.contracts.Any(x=>!x.closed && x.Loan && (x.dueCents>0 || x.interestCents>0)) || Bank.Payments+c.Payment>RecurringIncome*BankTerms.MaxBurden ||
                    Bank.Payments+c.Payment+Home.Monthly+(home?.Monthly??0)>RecurringIncome)return "Платёж слишком велик для текущего дохода.";
                Book(OperationKind.Borrow,amount,BankTerms.Names[(int)plan]);
                if(home!=null){Home.Add(home,Clock.Month).pledge=c.number;Book(OperationKind.GoodsBuy,-home.Price,home.Name);}
            }
            else
            {
                if(!CanPay(amount))return "Недостаточно денег.";
                Book(OperationKind.BankIn,-amount,BankTerms.Names[(int)plan]);
            }
            Bank.contracts.Add(c);nextBankDue=0;SaveMarketChange();return "Договор оформлен.";
        }
        static decimal Earned(Contract c,long until)=>c.Balance*c.Rate*(until-c.lastMs)/(12m*MonthMs);
        static long AccrualCents(Contract c,long until,out long remainder)
        {
            const long denominator=12*MonthMs*10000;
            decimal weighted=(decimal)c.balanceCents*c.rateBps*(until-c.lastMs)+c.interestRemainder;
            long cents=(long)decimal.Floor(weighted/denominator+.5m);
            remainder=(long)(weighted-(decimal)cents*denominator);
            return cents;
        }
        static void AccrueInterest(Contract c,long until)
        {
            c.interestCents+=AccrualCents(c,until,out c.interestRemainder);c.lastMs=until;
        }
        decimal LimitToBankDue(decimal step)
        {
            if(nextBankDue==0)AdvanceBank();
            if(nextBankDue==long.MaxValue)return step;
            return Math.Min(step,nextBankDue/1000m-Clock.TotalSeconds);
        }
        internal void AdvanceBank()
        {
            // Due dates follow the opening day, independently of the calendar page being viewed.
            if(NowMs<nextBankDue)return;
            nextBankDue=long.MaxValue;
            foreach(var c in Bank.contracts)
            {
                if(c.closed)continue;
                long due=c.openedMs+(c.paidMonths+1L)*MonthMs;
                while(!c.closed && NowMs>=due)
                {
                    c.paidMonths++;dirty=true;
                    if(c.Loan)
                    {
                        AccrueInterest(c,due);
                        long principal=c.paidMonths>=c.term?c.balanceCents:Math.Min(c.balanceCents,Cents(c.Original/c.term)+c.dueCents);
                        c.dueCents=principal;
                        decimal payment=principal/100m+c.Interest;
                        Pay(c,CanPay(payment)?payment:Math.Max(0,Payroll.Balance));
                        if(c.dueCents>0 || c.interestCents>0)c.lateMonths++;
                    }
                    else
                    {
                        if(c.plan==BankPlan.Savings)
                        {
                            AccrueInterest(c,due);c.balanceCents+=c.interestCents;c.interestCents=0;
                        }
                        else
                        {
                            decimal interest=MarketPricing.Round(Earned(c,due));c.lastMs=due;
                            if(c.plan==BankPlan.Fixed)c.interestCents+=Cents(interest);
                            else c.balanceCents+=Cents(interest);
                        }
                        if(c.term>0 && c.paidMonths>=c.term)CloseDeposit(c);
                    }
                    due+=MonthMs;
                }
                if(!c.closed)nextBankDue=Math.Min(nextBankDue,due);
            }
        }
        void CloseDeposit(Contract c)
        {
            decimal principal=c.Original+c.principalDeltaCents/100m;
            Book(OperationKind.BankOut,principal,BankTerms.Names[(int)c.plan]);
            Book(OperationKind.Interest,c.Balance+c.Interest-principal,"Проценты по счёту");
            c.balanceCents=c.interestCents=0;c.closed=true;
        }
        public string TransferSavings(Contract c,decimal amount,bool deposit)
        {
            if(c==null || c.closed || c.plan!=BankPlan.Savings || !Bank.contracts.Contains(c))return "Счёт недоступен.";
            if(amount<=0 || amount>10000000000000m || amount!=MarketPricing.Round(amount))return "Введите сумму до копеек.";
            if(deposit?!CanPay(amount):amount>c.Balance)return "Недостаточно денег.";
            long cents=Cents(amount);
            AccrueInterest(c,NowMs);
            if(deposit)
            {
                c.balanceCents+=cents;c.principalDeltaCents+=cents;
                Book(OperationKind.BankIn,-amount,"Пополнение · №"+c.number);
            }
            else
            {
                long principal=Math.Min(cents,c.originalCents+c.principalDeltaCents);
                c.balanceCents-=cents;c.principalDeltaCents-=principal;
                Book(OperationKind.BankOut,principal/100m,"Снятие · №"+c.number);
                Book(OperationKind.Interest,(cents-principal)/100m,"Проценты · №"+c.number);
            }
            SaveMarketChange();return "Перевод выполнен.";
        }
        void Pay(Contract c,decimal money)
        {
            long available=Cents(money),interest=Math.Min(available,c.interestCents);
            long principal=Math.Min(available-interest,c.balanceCents);
            c.interestCents-=interest;c.balanceCents-=principal;c.dueCents=Math.Max(0,c.dueCents-principal);
            Book(OperationKind.LoanInterest,-interest/100m,"Проценты · №"+c.number);
            Book(OperationKind.Principal,-principal/100m,"Основной долг · №"+c.number);
            c.closed=c.balanceCents==0 && c.interestCents==0;
        }
        public string EndContract(Contract c,decimal amount)
        {
            if(c==null || c.closed || !Bank.contracts.Contains(c))return "Договор уже закрыт.";
            if(c.Loan)
            {
                if(amount<=0 || amount!=MarketPricing.Round(amount))return "Введите сумму платежа.";
                decimal accrued=AccrualCents(c,NowMs,out _)/100m;
                amount=Math.Min(amount,c.Balance+c.Interest+accrued);
                if(!CanPay(amount))return "Недостаточно средств для платежа.";
                AccrueInterest(c,NowMs);Pay(c,amount);
            }
            else
            {
                // Early closure of term deposits returns principal only.
                if(c.term>0){c.balanceCents=c.originalCents;c.interestCents=0;}
                else AccrueInterest(c,NowMs);
                CloseDeposit(c);
            }
            SaveMarketChange();return c.closed?"Договор закрыт.":"Платёж принят.";
        }
    }
}
