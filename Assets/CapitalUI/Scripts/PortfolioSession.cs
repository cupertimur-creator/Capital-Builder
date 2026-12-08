using System;
using System.Collections.Generic;
using CapitalBuilder.UI;

namespace CapitalBuilder.Economy
{
    public sealed partial class PortfolioSession
    {
        readonly int slot;
        readonly CapitalSave save;
        bool dirty;
        decimal sinceSave;
        public readonly EconomyClock Clock;
        public readonly Employment Employment;
        public readonly Payroll Payroll;
        public readonly FinancialHistory History;
        public readonly InvestmentPortfolio Investments;
        public string Name => save.name;
        public string SavedAt => save.DateLabel;
        public event Action<decimal,decimal> Paid;
        public event Action<string> BusinessPaused;
        public IReadOnlyList<Business> Businesses => save.businesses;
        public Household Home=>save.household;
        public bool HasGoldCard=>save.goldCard;
        internal bool CanPay(decimal amount)=>HasGoldCard || Payroll.Balance>=amount;

        public PortfolioSession(int slot)
        {
            this.slot = slot;
            save = CapitalSave.Open(slot);
            Clock = new EconomyClock(save.month, save.elapsed, save.speed);
            Employment = new Employment(Clock, save.jobId, save.workedSeconds);
            Payroll = new Payroll(save.balance, save.rateSeconds);
            History = new FinancialHistory(save.operations);
            if(save.household==null)save.household=new Household();
            if(save.bank==null)save.bank=new BankBook();
            if(save.bank.contracts==null)save.bank.contracts=new List<Contract>();
            if(save.market==null) save.market=new MarketState();
            bool newMarket=save.market.seed==0;
            Investments=new InvestmentPortfolio(this,save.market);
            foreach(var firm in Businesses)firm.Conditions(Investments.Seed,Clock.Month);
            InitProgress();
            CheckProgress();
            Clock.DayEnded+=Investments.Snapshot;
            Clock.DayEnded+=CaptureWorth;
            Clock.WorkedInterval += Work;
            Clock.LimitToSettlement=LimitToBankDue;
            Clock.IntervalEnded+=AdvanceBank;
            Clock.MonthEnded += CloseMonth;
            if(newMarket || save.Version<6) SaveMarketChange();
        }

        void Work(decimal seconds)
        {
            dirty = true;
            Investments.Accrue(seconds);
            Home.Accrue(seconds);
            foreach(var firm in Businesses) firm.Advance(seconds);
            if (Employment.Current == null) return;
            Payroll.Accrue(Employment.Current.Salary, seconds);
        }

        void CloseMonth()
        {
            int month=Clock.Month-1;
            SettleSalary(OperationKind.Salary,month,EconomyClock.DaysPerMonth,out decimal gross,out decimal tax);
            List<string> paused=null;
            decimal workingCapital=Payroll.Balance;
            foreach(var firm in Businesses)
            {
                decimal revenue=firm.PendingRevenue, expenses=firm.PendingExpenses;
                // Operating costs require working capital before this month's receipts clear.
                if(firm.Running && !HasGoldCard && expenses>workingCapital)
                {
                    firm.SetPaused(true);
                    if(paused==null) paused=new List<string>();
                    paused.Add(firm.Name);
                }
                workingCapital=Math.Max(0,workingCapital-expenses);
                PostBusiness(firm,OperationKind.BusinessRevenue,revenue,month,EconomyClock.DaysPerMonth);
                PostBusiness(firm,OperationKind.BusinessExpenses,-expenses,month,EconomyClock.DaysPerMonth);
                PostBusiness(firm,OperationKind.BusinessTax,-IncomeTax.OnProfit(revenue-expenses),month,EconomyClock.DaysPerMonth);
                firm.Report(month);firm.ClearMonth();firm.Conditions(Investments.Seed,Clock.Month);
            }
            save.businesses.RemoveAll(f=>f.Sold);
            Investments.CloseMonth(month);
            Home.Close(this,month);
            AdvanceBank();
            MonthFlows(month,out _,out _,out decimal recurring);
            Progress.independentMonths=Investments.LastDividend+Investments.LastRent>=Math.Max(1,Math.Max(recurring,Home.Monthly+Bank.Payments))?
                Progress.independentMonths+1:0;
            Flush();
            if(gross>0) Paid?.Invoke(gross,tax);
            if(paused!=null) foreach(string name in paused) BusinessPaused?.Invoke(name);
        }

        void SettleSalary(OperationKind kind,int month,int day,out decimal gross,out decimal tax)
        {
            Payroll.Settle(out gross,out tax);
            if (gross > 0) History.RecordSalary(kind, month, day, gross, tax);
        }

        public void Advance(decimal realSeconds)
        {
            if (realSeconds <= 0 || Clock.Speed == 0) return;
            sinceSave += realSeconds;
            Clock.Advance(realSeconds);
            if (sinceSave >= 5) Flush();
        }

        public void ChangeSpeed(int speed)
        {
            if (Clock.Speed == speed) return;
            Clock.SetSpeed(speed);
            dirty = true;
            Flush();
        }

        public bool ChangeJob(Profession job)
        {
            bool leaving = Employment.Current != null;
            if (!Employment.Change(job)) return false;
            dirty = true;
            decimal gross=0,tax=0;
            if(leaving) SettleSalary(job==null ? OperationKind.Resignation : OperationKind.JobChange,
                Clock.Month,Clock.Day,out gross,out tax);
            Flush();
            if(gross>0) Paid?.Invoke(gross,tax);
            return true;
        }

        void PostBusiness(Business firm,OperationKind kind,decimal amount,int month,int day)
        {
            Book(kind,amount,firm.Name,month,day);
        }

        bool Owns(Business firm) => firm!=null && !firm.Sold && save.businesses.Contains(firm);

        public Business OpenBusiness(BusinessKind kind,string name)
        {
            if(kind==null || !CanPay(kind.Price)) return null;
            var firm=new Business(kind,name);
            firm.Conditions(Investments.Seed,Clock.Month);
            save.businesses.Add(firm);
            PostBusiness(firm,OperationKind.OpenBusiness,-kind.Price,Clock.Month,Clock.Day);
            dirty=true; Flush();
            return firm;
        }

        public bool Upgrade(Business firm)
        {
            if(!Owns(firm) || firm.Level>=BusinessKind.MaxLevel) return false;
            decimal cost=firm.Kind.UpgradePrice(firm.Level);
            if(!CanPay(cost)) return false;
            PostBusiness(firm,OperationKind.UpgradeBusiness,-cost,Clock.Month,Clock.Day);
            firm.Upgrade();
            dirty=true; Flush();
            return true;
        }
        public string Manage(Business firm,int action)
        {
            if(!Owns(firm))return "Предприятие недоступно.";
            switch(action)
            {
                case 0:
                    if(firm.Employees>=firm.Sites*4)return "Команда укомплектована.";
                    firm.Staff(1);break;
                case 1:
                    if(firm.Employees==0)return "Наёмных сотрудников нет.";
                    firm.Staff(-1);break;
                case 2:firm.Advertise();break;
                case 3:
                    if(!CanPay(firm.BranchPrice))return "Не хватает средств на филиал.";
                    PostBusiness(firm,OperationKind.UpgradeBusiness,-firm.BranchPrice,Clock.Month,Clock.Day);
                    firm.Expand();break;
                default:return "Неизвестная операция.";
            }
            SaveMarketChange();return "Изменения сохранены.";
        }

        public void Rename(Business firm,string name)
        {
            if(!Owns(firm)) return;
            firm.Rename(name);
            dirty=true; Flush();
        }

        public bool ToggleBusiness(Business firm)
        {
            if(!Owns(firm) || (!firm.Running && !CanPay(firm.Expenses))) return false;
            firm.SetPaused(firm.Running);
            dirty=true; Flush();
            return true;
        }

        public bool SellBusiness(Business firm)
        {
            if(!Owns(firm)) return false;
            PostBusiness(firm,OperationKind.SellBusiness,firm.Resale,Clock.Month,Clock.Day);
            firm.Sell(); // Final operating revenue and expenses are still settled at month-end.
            dirty=true; Flush();
            return true;
        }

        public void Flush()
        {
            if (!dirty) return;
            CheckProgress();CaptureWorth();
            save.month = Clock.Month;
            save.elapsed = Clock.Elapsed;
            save.speed = Clock.Speed;
            save.jobId = Employment.Current?.Id;
            save.workedSeconds = Employment.WorkedSeconds;
            save.balance = Payroll.Balance;
            save.rateSeconds = Payroll.RateSeconds;
            save.Write(slot);
            sinceSave = 0;
            dirty = false;
        }

        internal void SaveMarketChange(){dirty=true; Flush();}
        public static bool RedeemCode(int slot,string code,out string message)
        {
            if(!string.Equals(code?.Trim(),"ADMIN",StringComparison.Ordinal))
            {
                message="Код не распознан.";
                return false;
            }
            var portfolio=new PortfolioSession(slot);
            if(portfolio.HasGoldCard)
            {
                message=$"Слот {slot+1:00}: карта уже активна.";
                return false;
            }
            portfolio.save.goldCard=true;
            portfolio.History.RecordMarket(OperationKind.GoldCardIssued,portfolio.Clock.Month,portfolio.Clock.Day,0,"ADMIN");
            portfolio.SaveMarketChange();
            message=$"Слот {slot+1:00}: золотая карта активна.";
            return true;
        }
        internal void Book(OperationKind kind,decimal value,string title,int month=0,int day=0)
        {
            if(value==0)return;
            if(day==0)day=month==0?Clock.Day:30;
            if(month==0)month=Clock.Month;
            if(HasGoldCard && value<0)
            {
                decimal coverage=-value-Math.Max(0,Payroll.Balance);
                if(coverage>0)
                {
                    Payroll.Post(coverage);
                    History.RecordMarket(OperationKind.GoldCardPayment,month,day,coverage,title);
                }
            }
            Payroll.Post(value);
            History.RecordMarket(kind,month,day,value,title);
        }
        public string Buy(Product p)
        {
            if(!Home.Fits(p))return "Сначала приобретите место хранения.";
            if(!CanPay(p.Price))return "Недостаточно денег.";
            Home.Add(p,Clock.Month);Book(OperationKind.GoodsBuy,-p.Price,p.Name);SaveMarketChange();return "Покупка оформлена.";
        }
        public string Sell(Possession item)
        {
            if(!Home.Remove(item))return "Сначала освободите места хранения.";
            decimal price=item.Value(Clock.Month);
            Book(OperationKind.GoodsSale,price,item.Item.Name);
            if(item.pledge>0)
            {
                var c=Bank.contracts[item.pledge-1];
                if(!c.closed)
                {
                    AccrueInterest(c,NowMs);
                    Pay(c,Math.Min(price,c.Balance+c.Interest));
                }
            }
            SaveMarketChange();return "Имущество продано.";
        }
    }
}
