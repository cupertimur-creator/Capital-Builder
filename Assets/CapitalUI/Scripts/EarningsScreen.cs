using System;
using System.Collections.Generic;
using CapitalBuilder.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static CapitalBuilder.UI.CapitalTheme;

namespace CapitalBuilder.UI
{
    public sealed partial class EarningsScreen
    {
        static readonly string[] Sections = { "Заработок", "Бизнес", "Инвестиции", "Покупки", "Профиль", "Банк" };
        static readonly int[] Speeds = { 0, 1, 2, 5, 10, 20 };
        static readonly Color Expense = new Color32(169, 50, 60, 255);
        const int HistoryPageSize = 5;
        const int PerPage = 4;
        readonly PortfolioSession session;
        readonly RectTransform root;
        readonly Action click;
        readonly CapitalButton[] speedButtons = new CapitalButton[Speeds.Length], tabs = new CapitalButton[Sections.Length];
        readonly TextMeshProUGUI money, calendar, countdown, noticeText, taxText;
        readonly RectTransform progress, toast;
        readonly CanvasGroup toastGroup;
        readonly RectTransform taxNotice;
        readonly Queue<string> warnings = new Queue<string>();
        float noticeTime;
        RectTransform content;
        TextMeshProUGUI experience, pending, profileBalance;
        TextMeshProUGUI monthTax, yearTax, totalTax;
        int profileTab, historyPage, displayedEntries;
        int section, listPage, eligibility, shownSpeed = -1;
        float payTime = -10, nextRefresh;
        decimal previousBalance;
        public CapitalButton Back { get; }

        public EarningsScreen(RectTransform root, PortfolioSession session, Action click, Action leave)
        {
            this.root = root;
            this.session = session;
            this.click = click;
            var header = CardPanel(root, "Время и финансы", 30, 20, 1140, 109);
            if(session.HasGoldCard)GoldCardImage(header,5,28,80);
            else IconTile(header, Motif.Brand, 20, 30, 48, Ink, Jade);
            Label(header, session.HasGoldCard?"ЗОЛОТАЯ КАРТА":"БАЛАНС", 84, 16, 200, 23, 13, Muted);
            money = Label(header, "", 84, 39, 222, 52, 31, Ink, true);
            money.enableAutoSizing = true;
            money.fontSizeMin = 18; money.fontSizeMax = 31;
            Label(header, "КАЛЕНДАРЬ", 320, 16, 200, 23, 13, Muted);
            calendar = Label(header, "", 320, 44, 230, 41, 20, Ink, true);
            countdown = Label(header, "", 553, 23, 225, 36, 16, Forest, true);
            var track = Box(header, "До следующего месяца", 553, 69, 197, 6);
            track.gameObject.AddComponent<Image>().color = Border;
            progress = Box(track, "Прошло", 0, 0, 0, 6);
            progress.gameObject.AddComponent<Image>().color = Jade;
            Label(header, "СКОРОСТЬ ВРЕМЕНИ", 784, 14, 330, 25, 13, Muted);
            float bx = 784;
            for (int i=0; i<Speeds.Length; i++)
            {
                int speed = Speeds[i];
                float w = speed == 0 ? 65 : 48;
                speedButtons[i] = Button(header, speed == 0 ? "Пауза" : speed+"x", bx, 45, w, 39,
                    () => { session.ChangeSpeed(speed); Refresh(true); });
                bx += w+5;
            }
            Label(root, "Capital Builder", 32, 151, 151, 39, 20, Ink, true);
            Button(root,"?",184,154,37,35,()=>{profileTab=4;lesson=section==5?7:section==2?6:section==1?8:0;SelectSection(4);});
            Label(root, session.Name, 33, 190, 195, 25, 16, Muted);
            for (int i=0; i<Sections.Length; i++)
            {
                int index = i;
                tabs[i] = Button(root, Sections[i], 30, 222+i*42, 191, 37, () => SelectSection(index));
            }
            Back = Button(root, "К сохранениям", 30, 606, 191, 43, leave);
            toast = Surface(root,"Уведомления",30,480,191,53,Forest,Forest,Forest,12).rectTransform;
            toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            noticeText=Label(toast,"",10,2,171,49,15,Paper,true);
            noticeText.enableAutoSizing=true; noticeText.fontSizeMin=12; noticeText.fontSizeMax=15;
            taxNotice=Surface(toast,"Налог",0,60,191,48,Paper,Paper,Border,12).rectTransform;
            taxText=Label(taxNotice,"",10,0,171,48,15,Expense,true);
            toast.gameObject.SetActive(false);
            session.Paid += OnPaid;
            session.BusinessPaused+=OnPaused;
            session.MilestoneEarned+=OnAchievement;
            session.Clock.MonthEnded+=BudgetNotice;
            SelectSection(0);
        }

        public void Detach()
        {
            session.Paid-=OnPaid;
            session.BusinessPaused-=OnPaused;
            session.MilestoneEarned-=OnAchievement;
            session.Clock.MonthEnded-=BudgetNotice;
        }

        CapitalButton Button(Transform parent,string title,float x,float y,float w,float h,Action action,bool active=false)
        {
            var face = Surface(parent,title,x,y,w,h,Paper,Paper,Border,10);
            var button = face.gameObject.AddComponent<CapitalButton>();
            Label(face.transform,title,4,0,w-8,h,16,Ink,false,TextAlignmentOptions.Midline);
            Style(button,active);
            button.onClick.AddListener(() => { click(); action(); });
            return button;
        }

        static void Style(CapitalButton button,bool active)
        {
            Color fill = active ? Forest : Paper, edge = active ? Forest : Border;
            var surface = button.GetComponent<Surface>();
            surface.Set(fill,fill,edge,10);
            button.Configure(surface,fill,fill,edge,active ? Ink : Forest);
            button.GetComponentInChildren<TextMeshProUGUI>().color = active ? Paper : Ink;
        }

        void SelectSection(int index)
        {
            if(section!=index) saleConfirmation=false;
            section = index;
            for (int i=0; i<tabs.Length; i++) Style(tabs[i],i==index);
            BuildContent();
            Refresh(true);
        }

        void BuildContent()
        {
            if (content)
            {
                content.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(content.gameObject);
            }
            content = Box(root,Sections[section],250,149,920,510);
            experience = pending = profileBalance = null;
            monthTax = yearTax = totalTax = null;
            Label(content, Sections[section], 0, 0, 490, 48, 33, Ink, true);
            if (section == 0) Earnings();
            else if (section == 1) Businesses();
            else if (section == 2) Investments();
            else if (section == 3) Shop();
            else if (section == 4) Profile();
            else if(section==5) BankView();
        }

        void Earnings()
        {
            var job = session.Employment.Current;
            var card = Surface(content,"Текущее место работы",0,58,920,94,Forest,
                Color.Lerp(Forest,Ink,.28f),Forest,16).rectTransform;
            Label(card,"ТЕКУЩЕЕ МЕСТО РАБОТЫ",20,10,380,23,12,Mint);
            Label(card,job?.Title ?? "Вы пока без работы",20,39,351,42,25,Paper,true);
            Label(card,"Стаж · мес. и мин:сек",390,14,181,26,15,Mint);
            experience = Label(card,"",390,45,177,34,19,Paper,true);
            Label(card,"Начислено",574,14,158,26,15,Mint);
            pending = Label(card,"",574,45,190,34,19,Paper,true);
            if (job != null) Button(card,"Уволиться",768,27,134,42,() => JobAction(null));
            Label(content,"Профессии",0,159,330,38,21,Ink,true);
            eligibility = EligibleCount();
            for (int k=0; k<PerPage && listPage*PerPage+k<Profession.Catalog.Count; k++)
            {
                var role = Profession.Catalog[listPage*PerPage+k];
                JobCard(role,(k%2)*468,202+(k/2)*126);
            }
            int pages = (Profession.Catalog.Count+PerPage-1)/PerPage;
            Label(content,$"Страница {listPage+1} из {pages}",0,461,260,39,16,Muted);
            var prev = Button(content,"Назад",655,461,120,39,() => Page(-1));
            var next = Button(content,"Далее",788,461,132,39,() => Page(1));
            prev.interactable = listPage>0;
            next.interactable = listPage+1<pages;
            prev.GetComponentInChildren<TextMeshProUGUI>().color = prev.interactable ? Ink : Muted;
            next.GetComponentInChildren<TextMeshProUGUI>().color = next.interactable ? Ink : Muted;
        }

        int EligibleCount()
        {
            int count=0;
            foreach (var role in Profession.Catalog) if (session.Employment.Eligible(role)) count++;
            return count;
        }

        void Page(int direction)
        {
            listPage += direction;
            BuildContent();
            Refresh(true);
        }

        void JobAction(Profession job)
        {
            if (!session.ChangeJob(job)) return;
            BuildContent();
            Refresh(true);
        }

        static Motif JobIcon(string id)
        {
            switch (id)
            {
                case "cleaner": return Motif.Broom;
                case "courier": case "seller": return Motif.Parcel;
                case "cashier": return Motif.Register;
                case "programmer": case "operator": return Motif.Code;
                case "accountant": return Motif.Ledger;
                default: return Motif.Work;
            }
        }

        void JobCard(Profession job,float x,float y)
        {
            bool available=session.Employment.Eligible(job), current=session.Employment.Current==job;
            var card = CardPanel(content,job.Title,x,y,452,115);
            IconTile(card,JobIcon(job.Id),15,14,40,available ? Mint : Panel,available ? Forest : Muted);
            Label(card,job.Title,68,5,365,31,20,Ink,true);
            Label(card,Payroll.Money(job.Salary)+" / месяц",68,39,369,29,18,Forest,true);
            Label(card,job.RequiredMonths==0 ? "Без опыта" : "Стаж от "+job.RequiredMonths+" мес.",
                16,77,215,29,15,Muted);
            if (!available)
            {
                CapitalArt.Place(card,Motif.Lock,294,82,20,20,Muted);
                Label(card,"Закрыто",320,76,108,32,15,Muted);
            }
            else if (current)
                Label(card,"Вы работаете",277,77,162,28,16,Forest,true);
            else
                Button(card,session.Employment.Current==null ? "Устроиться" : "Сменить работу",
                    279,71,157,34,() => JobAction(job),true);
        }

        void Profile()
        {
            string[] names = { "Обзор", "Налоги", "История операций","Достижения","Справочник","Моё имущество" };
            for (int i = 0; i < names.Length; i++)
            {
                int tab = i;
                Button(content,names[i],i*154,54,149,38,() =>
                {
                    if(tab==5){OpenCollection(true);return;}
                    profileTab=tab;
                    historyPage=0;
                    BuildContent();
                    Refresh(true);
                },i==profileTab);
            }
            if (profileTab==1) { Taxes(); return; }
            if (profileTab==2) { History(); return; }
            if(profileTab==3){Awards();return;}
            if(profileTab==4){Learning();return;}
            Overview();
        }

        void Taxes()
        {
            var panel=CardPanel(content,"Налоги",0,108,920,245);
            Label(panel,"Зарплата · 13%     Бизнес · 6%     Прибыль от продажи · 13%",24,18,870,47,22,Ink,true);
            Label(panel,"Рост котировок не облагается налогом до продажи. Налог на недвижимость начисляется\nза время владения. Налоги помогают оплачивать школы, больницы и дороги.",24,75,875,60,17,Ink);
            Rule(panel,24,148,872,Border);
            monthTax=TaxValue(panel,"За текущий месяц",24);
            yearTax=TaxValue(panel,"За текущий год",325);
            totalTax=TaxValue(panel,"За всё время",623);
        }

        static TextMeshProUGUI TaxValue(Transform panel,string title,float x)
        {
            Label(panel,title,x,163,269,25,16,Muted);
            return Label(panel,"",x,191,269,43,24,Ink,true);
        }

        void History()
        {
            var entries=session.History.Entries;
            displayedEntries=entries.Count;
            var panel=CardPanel(content,"История операций",0,100,920,350);
            Label(panel,"Дата в игре",22,13,170,32,15,Muted);
            Label(panel,"Операция",209,13,460,32,15,Muted);
            Label(panel,"Сумма",675,13,221,32,15,Muted,false,TextAlignmentOptions.MidlineRight);
            Rule(panel,22,50,876,Border);
            if(entries.Count==0)
            {
                Label(panel,"Операций пока нет",22,88,850,42,24,Ink,true);
                Label(panel,"Здесь появятся доходы, расходы и налоги.",22,149,860,36,17,Muted);
                return;
            }
            for(int row=0; row<HistoryPageSize; row++)
            {
                int index=entries.Count-1-historyPage*HistoryPageSize-row;
                if(index<0) break;
                var entry=entries[index];
                bool expense=entry.Amount<0;
                float y=61+row*58;
                Label(panel,entry.Date,22,y,181,41,16,Ink);
                bool business=!string.IsNullOrEmpty(entry.BusinessName);
                Label(panel,OperationTitle(entry.Kind),209,y,445,business ? 27 : 41,19,Ink);
                if(business) Label(panel,entry.BusinessName,209,y+27,445,23,14,Muted);
                Label(panel,(expense ? "− " : "+ ")+Payroll.Money(Math.Abs(entry.Amount)),655,y,241,41,19,
                    expense ? Expense : Forest,true,TextAlignmentOptions.MidlineRight);
            }
            int pages=(entries.Count+HistoryPageSize-1)/HistoryPageSize;
            Label(content,$"Страница {historyPage+1} из {pages}",0,452,270,39,16,Muted);
            if(historyPage>0) Button(content,"Новее",650,452,122,39,() => TurnHistory(-1));
            if(historyPage+1<pages) Button(content,"Ранее",788,452,132,39,() => TurnHistory(1));
        }

        static string OperationTitle(OperationKind kind)
        {
            switch(kind)
            {
                case OperationKind.IncomeTax: return "Подоходный налог";
                case OperationKind.Resignation: return "Выплата при увольнении";
                case OperationKind.JobChange: return "Выплата при смене работы";
                case OperationKind.OpenBusiness: return "Открытие предприятия";
                case OperationKind.UpgradeBusiness: return "Улучшение предприятия";
                case OperationKind.SellBusiness: return "Продажа предприятия";
                case OperationKind.BusinessRevenue: return "Выручка предприятия";
                case OperationKind.BusinessExpenses: return "Расходы предприятия";
                case OperationKind.BusinessTax: return "Налог на прибыль";
                case OperationKind.AssetBuy: return "Покупка актива";
                case OperationKind.AssetSale: return "Продажа актива";
                case OperationKind.GainTax: return "Налог с продажи";
                case OperationKind.Dividend: return "Дивиденды";
                case OperationKind.Rent: return "Аренда";
                case OperationKind.PropertyUpkeep: return "Содержание недвижимости";
                case OperationKind.PropertyRepair: return "Ремонт";
                case OperationKind.PropertyTax: return "Налог на недвижимость";
                case OperationKind.GoodsBuy:return "Покупка имущества";
                case OperationKind.GoodsSale:return "Продажа имущества";
                case OperationKind.Living:return "Бытовые расходы";
                case OperationKind.Service:return "Содержание имущества";
                case OperationKind.TransportTax:return "Транспортный налог";
                case OperationKind.BankIn:return "Пополнение счёта";
                case OperationKind.BankOut:return "Возврат вклада";
                case OperationKind.Interest:return "Банковские проценты";
                case OperationKind.Borrow:return "Получен кредит";
                case OperationKind.Principal:return "Погашение долга";
                case OperationKind.LoanInterest:return "Проценты по кредиту";
                case OperationKind.CodeReward:return "Бонус за игровой код";
                case OperationKind.GoldCardIssued:return "Выдана золотая карта";
                case OperationKind.GoldCardPayment:return "Покрытие золотой картой";
                default: return "Зарплата за месяц";
            }
        }

        void TurnHistory(int direction)
        {
            historyPage+=direction;
            BuildContent();
        }

        void OnPaid(decimal gross,decimal tax)
        {
            previousBalance=session.Payroll.Balance-(gross-tax);
            payTime=Time.unscaledTime;
            noticeTime=payTime;
            noticeText.text="Зарплата:\n+ "+Payroll.Money(gross);
            taxText.text="Налог:\n− "+Payroll.Money(tax);
            taxNotice.gameObject.SetActive(true);
            toast.gameObject.SetActive(true);
            nextRefresh=0;
        }

        void OnPaused(string name)
        {
            warnings.Enqueue(name+"\nПауза: мало средств");
            if(section==1 && businessPage==BusinessPage.Owned) BuildContent();
        }
        void BudgetNotice()
        {
            if(session.Bank.Payments+session.Home.Monthly>session.RecurringIncome)
                warnings.Enqueue("Расходы выше доходов.\nПроверьте бюджет в профиле.");
        }

        public void Refresh(bool force=false)
        {
            float now=Time.unscaledTime;
            float age=now-payTime;
            if (toast.gameObject.activeSelf)
            {
                float remaining=noticeTime+4-now;
                toastGroup.alpha=CapitalMenu.MotionEnabled ? Mathf.Clamp01(remaining*3) : 1;
                if (remaining<=0) toast.gameObject.SetActive(false);
            }
            if(!toast.gameObject.activeSelf && warnings.Count>0)
            {
                noticeText.text=warnings.Dequeue();
                noticeTime=now; toastGroup.alpha=1;
                taxNotice.gameObject.SetActive(false);
                toast.gameObject.SetActive(true);
            }
            bool tween=CapitalMenu.MotionEnabled && age>=0 && age<.65f;
            if (!force && !tween && now<nextRefresh) return;
            nextRefresh=now+.10f;
            var clock=session.Clock;
            if(section==5 && bankMonth!=clock.Month && (bankAmountField==null || !bankAmountField.isFocused))BuildContent();
            if(section==1) RefreshBusiness();
            if(section==2) RefreshMarket();
            if(section==0 && eligibility!=EligibleCount()) BuildContent();
            if(section==4 && profileTab==2 && displayedEntries!=session.History.Entries.Count) BuildContent();
            decimal shown=session.Payroll.Balance;
            if(tween) shown=decimal.Round(previousBalance+(shown-previousBalance)*(decimal)Mathf.SmoothStep(0,1,age/.65f),2);
            money.text=session.HasGoldCard?"Без лимита":Payroll.Money(shown);
            calendar.text="Месяц "+clock.CalendarMonth+" · Год "+clock.Year;
            int seconds=(int)decimal.Ceiling((EconomyClock.MonthSeconds-clock.Elapsed)/Math.Max(1,clock.Speed));
            countdown.text=(clock.Speed==0 ? "Пауза · " : "До месяца · ")+(seconds/60)+":"+(seconds%60).ToString("00");
            progress.sizeDelta=new Vector2(197*(float)(clock.Elapsed/EconomyClock.MonthSeconds),6);
            if(shownSpeed!=clock.Speed)
            {
                for(int i=0;i<Speeds.Length;i++) Style(speedButtons[i],Speeds[i]==clock.Speed);
                shownSpeed=clock.Speed;
            }
            if(experience)
            {
                decimal worked=session.Employment.WorkedSeconds;
                int remainder=(int)(worked%EconomyClock.MonthSeconds);
                experience.text=$"{decimal.Floor(worked/EconomyClock.MonthSeconds)} мес. · {remainder/60}:{remainder%60:00}";
            }
            if(pending) pending.text=Payroll.Money(session.Payroll.Pending);
            if(monthTax)
            {
                monthTax.text=Payroll.Money(session.History.MonthTax(clock.Month));
                yearTax.text=Payroll.Money(session.History.YearTax(clock.Year));
                totalTax.text=Payroll.Money(session.History.TotalTax);
            }
            if(profileBalance)RefreshOverview();
        }
    }
}
