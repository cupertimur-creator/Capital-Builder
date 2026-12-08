using System;
using System.Linq;
using CapitalBuilder.Economy;
using TMPro;
using UnityEngine;
using static CapitalBuilder.UI.CapitalTheme;

namespace CapitalBuilder.UI
{
    public sealed partial class EarningsScreen
    {
        static readonly string[,] Lessons={
            {"Капитал и деньги","Баланс можно потратить сейчас. Капитал включает имущество, бизнес, инвестиции и вклады за вычетом долга. Продажа может занять время и принести меньше цены покупки."},
            {"Инфляция","Когда средний уровень цен растёт, на одну сумму можно купить меньше. Сравнивая доходность, учитывайте потерю покупательной способности."},
            {"Налоги","Зарплатный налог удерживается при выплате. Для продажи актива важна реализованная прибыль, а расходы на владение могут возникнуть даже без дохода."},
            {"Дивиденды","Это часть прибыли компании, выплачиваемая владельцам акций. В игре сумма зависит от количества акций и времени владения за месяц."},
            {"Сложные проценты","После капитализации проценты становятся частью вклада. В следующем месяце доход считается уже с увеличенной суммы."},
            {"Диверсификация","Разные активы по-разному реагируют на события. Распределение вложений снижает зависимость от одной компании, но не исключает убыток."},
            {"Инвестиционный риск","Вчерашний рост не гарантирует завтрашнюю прибыль. Волатильность показывает, насколько сильно может меняться цена."},
            {"Кредиты","Кредит увеличивает баланс и долг одновременно. Сравнивайте полную сумму возврата и платёж с устойчивым свободным доходом."},
            {"Рентабельность","Отношение прибыли к выручке показывает, какая доля продаж остаётся после расходов. Рост продаж не всегда улучшает этот показатель."},
            {"Выручка и прибыль","Выручка — деньги от покупателей. Прибыль — то, что остаётся после зарплат, рекламы, производства и других расходов."}
        };
        int lesson,profileRevision=-1,profileTick=-1;
        TextMeshProUGUI assetTotals,flowTotals,budgetWarning;
        MarketChart worthChart;
        void Learning()
        {
            var panel=CardPanel(content,"Финансовая грамотность",0,108,920,387);
            var list=ScrollList(panel,"Темы",12,12,298,361,Lessons.GetLength(0)*45);
            for(int i=0;i<Lessons.GetLength(0);i++)
            {
                int idx=i;Button(list,Lessons[i,0],0,i*45,288,39,()=>{lesson=idx;BuildContent();},lesson==i);
            }
            Label(panel,Lessons[lesson,0],335,20,563,65,26,Ink,true);
            var text=Label(panel,Lessons[lesson,1],335,94,550,220,21,Ink);
            text.enableWordWrapping=true;text.alignment=TextAlignmentOptions.TopLeft;
        }
        void Awards()
        {
            var list=ScrollList(content,"Награды",0,108,920,389,Milestone.All.Count*66);
            for(int i=0;i<Milestone.All.Count;i++)
            {
                var m=Milestone.All[i];bool earned=session.Progress.medals.Contains(i);
                var card=CardPanel(list,m.Name,0,i*66,917,61);
                GoodsArt.Place(card,12,8,45,8,"medal"+i);
                Label(card,m.Name,70,0,600,33,19,earned?Forest:Ink,true);
                Label(card,m.Goal,70,32,755,24,14,Muted);
                Label(card,earned?"Получено":"Цель",779,7,125,43,15,earned?Forest:Muted);
            }
        }
        void Overview()
        {
            var panel=CardPanel(content,"Состояние портфеля",0,108,920,390);
            profileBalance=Label(panel,"",18,7,884,44,26,Ink,true);
            assetTotals=Label(panel,"",18,60,882,62,17,Ink);
            flowTotals=Label(panel,"",18,129,883,64,17,Ink);
            budgetWarning=Label(panel,"",18,191,883,34,16,Expense);
            Label(panel,"КАПИТАЛ ПО ИГРОВЫМ ДНЯМ",18,239,480,29,14,Muted);
            var caption=Label(panel,"",488,237,411,32,15,Forest,false,TextAlignmentOptions.MidlineRight);
            worthChart=MarketChart.Create(panel,19,280,880,88,caption);
            profileRevision=-1;
            RefreshOverview();
        }
        void RefreshOverview()
        {
            if(profileRevision==session.Investments.Revision && profileTick==session.Investments.Tick)return;
            profileRevision=session.Investments.Revision;
            profileTick=session.Investments.Tick;
            int month=session.Clock.Month;
            profileBalance.text="Общий капитал   "+Rub(session.NetWorth);
            assetTotals.text=$"Баланс {Rub(session.Payroll.Balance)}     Имущество {Rub(session.Home.Worth(month))}     Бизнес {Rub(session.FirmWorth)}\n"+
                $"Инвестиции {Rub(session.Investments.Value)}     Счета {Rub(session.Bank.Deposits)}     Задолженность {Rub(session.Bank.Debt)}";
            session.MonthFlows(Math.Max(1,month-1),out var income,out var expenses,out _,out var cashFlow);
            flowTotals.text=$"Месяц {Math.Max(1,month-1)}:   доходы {Rub(income)}   текущие расходы {Rub(expenses)}   денежный поток {Rub(cashFlow)}\n"+
                $"Уплачено налогов {Rub(session.History.TotalTax)}     Стаж {session.Employment.Months:0.##} мес.";
            bool deficit=session.Home.Monthly+session.Bank.Payments>session.RecurringIncome;
            budgetWarning.color=deficit?Expense:Forest;
            budgetWarning.text=deficit?
                "Расходы выше доходов: экономный бюджет, продажа имущества или работа помогут сократить дефицит.":
                $"Регулярные доходы {Rub(session.RecurringIncome)}   ·   Быт и платежи {Rub(session.Home.Monthly+session.Bank.Payments)} / мес.";
            worthChart.Plot(session.Progress.firstDay,session.Investments.Day,d=>d==session.Investments.Day?session.NetWorth:session.WorthOnDay(d));
        }
        void OnAchievement(string title)=>warnings.Enqueue("Достижение:\n"+title);
    }
}
