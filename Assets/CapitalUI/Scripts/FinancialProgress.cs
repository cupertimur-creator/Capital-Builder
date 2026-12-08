using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CapitalBuilder.Economy
{
    [Serializable]
    public sealed class FinancialProgress
    {
        public List<int> medals=new List<int>();
        public List<string> worth=new List<string>();
        public int firstDay, independentMonths;
    }

    public sealed class Milestone
    {
        public readonly string Name,Goal;
        public readonly Func<PortfolioSession,bool> Met;
        Milestone(string name,string goal,Func<PortfolioSession,bool> met){Name=name;Goal=goal;Met=met;}
        public static readonly IReadOnlyList<Milestone> All=Build();
        static List<Milestone> Build()
        {
            var all=new List<Milestone>();
            void Add(string name,string goal,Func<PortfolioSession,bool> when)=>all.Add(new Milestone(name,goal,when));
            void Own(string name,GoodsGroup group,int n)=>Add(name,$"{PropertyCatalog.Groups[(int)group]}: {n} в коллекции",s=>s.Home.items.Count(x=>x.Item.Group==group)>=n);
            void Capital(string name,decimal n)=>Add(name,"Общий капитал от "+Payroll.Money(n),s=>s.NetWorth>=n);
            void Entry(string name,string goal,OperationKind k)=>Add(name,goal,s=>s.HasOperation(k));
            Add("Первая зарплата","Получить оплату за работу",s=>s.HasOperation(OperationKind.Salary)||s.HasOperation(OperationKind.Resignation)||s.HasOperation(OperationKind.JobChange));
            Capital("Первые 10 000",10000);Own("Первый автомобиль",GoodsGroup.Cars,1);
            Entry("Первый бизнес","Открыть предприятие",OperationKind.OpenBusiness);
            Capital("Первый миллион",1000000);Own("Первый самолёт",GoodsGroup.Aircraft,1);
            Capital("Сто миллионов",100000000);Capital("Первый миллиард",1000000000);
            Add("Финансовая независимость","Три месяца подряд: чистые дивиденды и аренда покрывают быт и платежи",s=>s.Progress.independentMonths>=3);
            Capital("Стартовый резерв",50000);Capital("Четверть миллиона",250000);
            Capital("Пять миллионов",5000000);Capital("Крупный капитал",25000000);
            Capital("Промышленник",5000000000);Capital("Десять миллиардов",10000000000);
            Own("Своя мастерская",GoodsGroup.Garages,1);Own("Автоколлекционер",GoodsGroup.Cars,5);
            Own("Автосалон",GoodsGroup.Cars,10);Own("Свой причал",GoodsGroup.Berths,1);Own("На воде",GoodsGroup.Boats,1);
            Own("Флотилия",GoodsGroup.Boats,3);Own("Свой аэродром",GoodsGroup.Hangars,1);Own("Авиапарк",GoodsGroup.Aircraft,3);
            Own("Новоселье",GoodsGroup.Homes,1);Own("Домовладелец",GoodsGroup.Homes,3);Own("Ценитель",GoodsGroup.Luxury,1);Own("Собрание редкостей",GoodsGroup.Luxury,10);
            Entry("Первая сделка","Купить инвестиционный актив",OperationKind.AssetBuy);
            Entry("Фиксация","Продать инвестиционный актив",OperationKind.AssetSale);
            Entry("Акционер","Получить дивиденды",OperationKind.Dividend);Entry("Арендодатель","Получить аренду",OperationKind.Rent);
            Add("Три корзины","Иметь акции, недвижимость и монеты",s=>Enum.GetValues(typeof(MarketGroup)).Cast<MarketGroup>().All(g=>s.Investments.CategoryValue(g)>0));
            Entry("Вкладчик","Открыть счёт в банке",OperationKind.BankIn);Entry("Процентный доход","Получить проценты по вкладу",OperationKind.Interest);
            Add("Чистая история","Закрыть кредит без просрочек",s=>s.Bank.contracts.Any(c=>c.Loan&&c.closed&&c.lateMonths==0));
            Add("Своя команда","Нанять четырёх сотрудников",s=>s.Businesses.Any(f=>!f.Sold&&f.Employees>=4));
            Add("Сеть филиалов","Управлять пятью площадками в одной компании",s=>s.Businesses.Any(f=>!f.Sold&&f.Sites>=5));
            Add("Холдинг","Владеть тремя предприятиями",s=>s.Businesses.Count(f=>!f.Sold)>=3);
            Add("Мастер производства","Достичь 10 уровня предприятия",s=>s.Businesses.Any(f=>f.Level==10));
            Add("Год в профессии","Наработать 12 месяцев стажа",s=>s.Employment.Months>=12);
            Add("Опытный специалист","Наработать 60 месяцев стажа",s=>s.Employment.Months>=60);
            Add("Вклад в общество","Заплатить 1 млн ₽ налогов",s=>s.History.TotalTax>=1000000);
            return all;
        }
    }
    public sealed partial class PortfolioSession
    {
        public FinancialProgress Progress=>save.progressBook;
        public decimal FirmWorth=>Businesses.Where(f=>!f.Sold).Sum(f=>f.Resale);
        public decimal NetWorth=>Payroll.Balance+Investments.Value+Home.Worth(Clock.Month)+FirmWorth+Bank.Deposits-Bank.Debt;
        readonly HashSet<OperationKind> seen=new HashSet<OperationKind>();
        int seenCount;
        public bool HasOperation(OperationKind k)=>seen.Contains(k);
        public event Action<string> MilestoneEarned;
        void InitProgress()
        {
            if(save.progressBook==null)save.progressBook=new FinancialProgress();
            if(Progress.medals==null)Progress.medals=new List<int>();
            if(Progress.worth==null)Progress.worth=new List<string>();
            if(Progress.worth.Count==0)Progress.firstDay=Investments.Day;
            CaptureWorth();
        }
        void CheckProgress()
        {
            while(seenCount<History.Entries.Count)seen.Add(History.Entries[seenCount++].Kind);
            for(int i=0;i<Milestone.All.Count;i++)
            {
                if(Progress.medals.Contains(i)||!Milestone.All[i].Met(this))continue;
                Progress.medals.Add(i);MilestoneEarned?.Invoke(Milestone.All[i].Name);
            }
        }
        void CaptureWorth()
        {
            int index=Investments.Day-Progress.firstDay;
            string value=NetWorth.ToString(CultureInfo.InvariantCulture);
            while(Progress.worth.Count<=index)Progress.worth.Add(value);
            Progress.worth[index]=value;
        }
        public decimal WorthOnDay(int day)=>decimal.Parse(Progress.worth[Math.Min(Progress.worth.Count-1,day-Progress.firstDay)],CultureInfo.InvariantCulture);
        public void MonthFlows(int month,out decimal income,out decimal expenses,out decimal recurringCosts)
            =>MonthFlows(month,out income,out expenses,out recurringCosts,out _);
        public void MonthFlows(int month,out decimal income,out decimal expenses,out decimal recurringCosts,out decimal cashFlow)
        {
            income=expenses=recurringCosts=cashFlow=0;
            for(int i=History.Entries.Count-1;i>=0;i--)
            {
                var e=History.Entries[i];if(e.Month<month)break;if(e.Month!=month)continue;
                decimal amount=e.Amount;
                cashFlow+=amount;
                switch(e.Kind)
                {
                    case OperationKind.Salary:case OperationKind.JobChange:case OperationKind.Resignation:
                    case OperationKind.BusinessRevenue:case OperationKind.Rent:case OperationKind.Dividend:case OperationKind.Interest:
                        income+=amount;break;
                    case OperationKind.BusinessExpenses:case OperationKind.IncomeTax:case OperationKind.BusinessTax:
                    case OperationKind.GainTax:case OperationKind.PropertyTax:case OperationKind.PropertyUpkeep:
                    case OperationKind.PropertyRepair:case OperationKind.Living:case OperationKind.Service:
                    case OperationKind.TransportTax:case OperationKind.LoanInterest:expenses-=amount;break;
                }
                if(e.Kind==OperationKind.PropertyRepair||e.Kind==OperationKind.PropertyTax||e.Kind==OperationKind.PropertyUpkeep||
                   e.Kind==OperationKind.Living||e.Kind==OperationKind.Service||e.Kind==OperationKind.TransportTax||
                   e.Kind==OperationKind.Principal||e.Kind==OperationKind.LoanInterest)recurringCosts-=amount;
            }
        }
    }
}
