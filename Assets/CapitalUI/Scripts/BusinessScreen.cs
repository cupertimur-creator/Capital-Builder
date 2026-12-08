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
        enum BusinessPage { Catalog, Owned, Opening, Detail }
        BusinessPage businessPage;
        int businessListPage, investmentTab;
        Business selectedFirm;
        BusinessKind openingKind;
        bool saleConfirmation;
        bool management,confirmBranch;
        int businessMonth;
        TMP_InputField nameField;
        TextMeshProUGUI summary, periodInfo, status, feedback;
        string message;

        void ShowBusiness(BusinessPage page)
        {
            businessPage=page;
            management=confirmBranch=false;
            saleConfirmation=false;
            businessListPage=0;
            message="";
            BuildContent();
            Refresh(true);
        }

        void Businesses()
        {
            periodInfo=status=null;
            businessMonth=session.Clock.Month;
            Button(content,"Открыть бизнес",510,5,190,39,()=>ShowBusiness(BusinessPage.Catalog),
                businessPage==BusinessPage.Catalog || businessPage==BusinessPage.Opening);
            Button(content,"Мои предприятия",712,5,208,39,()=>ShowBusiness(BusinessPage.Owned),
                businessPage==BusinessPage.Owned || businessPage==BusinessPage.Detail);
            var band=CardPanel(content,"Сводка бизнеса",0,57,920,70,true);
            Label(band,"В месяц при текущей активности",18,4,870,24,14,Mint);
            summary=Label(band,"",18,29,885,34,17,Paper,true);
            summary.enableAutoSizing=true; summary.fontSizeMin=12; summary.fontSizeMax=17;
            if(businessPage==BusinessPage.Opening) Opening();
            else if(businessPage==BusinessPage.Detail && selectedFirm!=null && !selectedFirm.Sold) Detail();
            else ListBusinesses();
            feedback=Label(content,message,0,478,920,29,16,Forest);
        }

        static Motif BusinessIcon(BusinessKind kind)
        {
            switch(kind.Id)
            {
                case "shop": return Motif.Parcel;
                case "coffee": return Motif.Cup;
                case "wash": return Motif.Drop;
                case "market": return Motif.Register;
                case "restaurant": return Motif.Cutlery;
                case "it": return Motif.Code;
                default: return Motif.Factory;
            }
        }

        static decimal Net(decimal revenue,decimal expenses)
        {
            decimal profit=revenue-expenses;
            return profit-IncomeTax.OnProfit(profit);
        }

        void ListBusinesses()
        {
            bool catalog=businessPage==BusinessPage.Catalog;
            var owned=session.Businesses.Where(f=>!f.Sold).ToList();
            int count=catalog ? BusinessKind.Catalog.Count : owned.Count;
            if(count==0)
            {
                var panel=CardPanel(content,"Пустой список",0,143,920,190);
                IconTile(panel,Motif.Work,24,29,57,Mint,Forest);
                Label(panel,"Пока нет предприятий",101,27,750,47,26,Ink,true);
                Label(panel,"Начните с интернет-магазина: для открытия нужно 50 000 ₽.",102,85,790,38,18,Muted);
                return;
            }
            int pages=(count+3)/4;
            businessListPage=Math.Min(businessListPage,pages-1);
            for(int cell=0;cell<4;cell++)
            {
                int idx=businessListPage*4+cell;
                if(idx>=count) break;
                var firm=catalog ? null : owned[idx];
                var kind=catalog ? BusinessKind.Catalog[idx] : firm.Kind;
                decimal revenue=firm?.Revenue??kind.Revenue, expenses=firm?.Expenses??kind.Expenses;
                var panel=CardPanel(content,firm?.Name??kind.Title,cell%2*466,140+cell/2*144,454,134);
                IconTile(panel,BusinessIcon(kind),12,12,39,Mint,Forest);
                var title=Label(panel,firm?.Name??kind.Title,62,7,378,35,21,Ink,true);
                title.overflowMode=TextOverflowModes.Ellipsis;
                string subtitle=catalog ? "Открытие: "+Payroll.Money(kind.Price) :
                    "Уровень "+firm.Level+" · "+(firm.Running ? "Работает" : "На паузе");
                Label(panel,subtitle,62,42,376,25,15,Forest);
                Label(panel,"Выручка "+Payroll.Money(revenue)+"  ·  Расходы "+Payroll.Money(expenses),
                    14,68,424,23,14,Muted);
                Label(panel,"Чистыми "+Payroll.Money(Net(revenue,expenses)),14,98,258,26,16,Ink,true);
                Button(panel,catalog ? "Открыть" : "Управлять",290,94,148,31,()=>
                {
                    if(catalog){openingKind=kind; ShowBusiness(BusinessPage.Opening);}
                    else {selectedFirm=firm; ShowBusiness(BusinessPage.Detail);}
                },true);
            }
            Label(content,$"Страница {businessListPage+1} из {pages}",0,432,300,37,16,Muted);
            if(businessListPage>0) Button(content,"Назад",650,432,124,37,()=>BusinessListStep(-1));
            if(businessListPage+1<pages) Button(content,"Далее",788,432,132,37,()=>BusinessListStep(1));
        }

        void BusinessListStep(int direction)
        {
            businessListPage+=direction;
            BuildContent(); Refresh(true);
        }

        TMP_InputField NameInput(RectTransform parent,string value,float x,float y,float width)
            =>TextInput(parent,"Название предприятия",value,x,y,width);

        void Opening()
        {
            var k=openingKind;
            var panel=CardPanel(content,k.Title,0,143,920,291);
            IconTile(panel,BusinessIcon(k),22,20,47,Mint,Forest);
            Label(panel,k.Title,85,19,810,48,28,Ink,true);
            Label(panel,"Название вашего предприятия",24,86,530,28,17,Muted);
            nameField=NameInput(panel,k.Title,24,121,468);
            Label(panel,"Стоимость открытия",554,87,338,28,17,Muted);
            Label(panel,Payroll.Money(k.Price),554,118,338,43,26,Ink,true);
            Label(panel,"Для работы оставьте на балансе деньги на расходы. Расчёт — в конце месяца.",
                24,178,875,33,16,Muted);
            Button(panel,"Отмена",24,229,169,40,()=>ShowBusiness(BusinessPage.Catalog));
            Button(panel,"Подтвердить открытие",554,226,338,44,()=>
            {
                var firm=session.OpenBusiness(k,nameField.text);
                if(firm==null){Inform("Недостаточно денег. Нужно "+Payroll.Money(k.Price)+".");return;}
                selectedFirm=firm; ShowBusiness(BusinessPage.Detail); Inform("Предприятие открыто.");
            },true);
        }

        void Detail()
        {
            var f=selectedFirm;
            var panel=CardPanel(content,"Управление предприятием",0,140,920,324);
            if(management)
            {
                Label(panel,f.Name+" · Операционное управление",18,6,673,40,22,Ink,true);
                Button(panel,"Назад",750,8,149,35,()=>ShowBusiness(BusinessPage.Detail));
                Label(panel,$"Площадок: {f.Sites}   ·   Сотрудников: {f.Employees}   ·   Зарплаты: {Rub(f.Wages)}   ·   Реклама: {Rub(f.AdBudget)}",18,55,880,33,17,Ink);
                Label(panel,$"Спрос {f.Demand:P0}     Сезон {f.Seasonal:P0}     Конкурентная позиция {f.Competition:P0}",18,91,880,33,16,Forest);
                string[] choices={"Нанять","Сократить","Реклама · "+f.Marketing,confirmBranch?"Подтвердить филиал":"Новый филиал"};
                for(int i=0;i<4;i++)
                {
                    int action=i;
                    Button(panel,choices[i],18+i*223,134,212,37,()=>
                    {
                        if(action==3 && !confirmBranch){confirmBranch=true;BuildContent();Inform("Открытие филиала: "+Rub(f.BranchPrice));return;}
                        string result=session.Manage(f,action);confirmBranch=false;BuildContent();Inform(result);
                    });
                }
                Label(panel,"Отчёты: месяц  /  выручка  /  расходы  /  прибыль до налога",18,182,880,32,16,Muted);
                var reports=f.statements;
                var list=ScrollList(panel,"Отчётность",18,219,881,89,(reports?.Count??0)*30);
                if(reports==null || reports.Count==0)Label(list,"Первый отчёт появится в конце месяца.",0,0,860,34,16,Muted);
                else for(int i=0;i<reports.Count;i++)
                {
                    var r=reports[reports.Count-1-i];
                    Label(list,$"{r.month}    /    {Rub(r.sales/100m)}    /    {Rub(r.expenses/100m)}    /    {Rub((r.sales-r.expenses)/100m)}",0,i*30,860,30,16,Ink);
                }
                return;
            }
            if(saleConfirmation)
            {
                Label(panel,"Продать предприятие?",24,23,870,54,30,Ink,true);
                Label(panel,f.Name+" · К получению "+Payroll.Money(f.Resale),24,90,870,47,22,Forest,true);
                Label(panel,"Вы получите 70% вложенных средств. Доход и расходы до момента продажи\nбудут учтены в конце месяца. Отменить продажу не получится.",24,151,870,72,17,Ink);
                Button(panel,"Оставить",24,246,220,46,()=>ShowBusiness(BusinessPage.Detail),true);
                Button(panel,"Подтвердить продажу",550,246,344,46,()=>
                {
                    if(!session.SellBusiness(f)) return;
                    selectedFirm=null; ShowBusiness(BusinessPage.Owned); Inform("Предприятие продано.");
                });
                return;
            }
            Label(panel,f.Kind.Title+" · Уровень "+f.Level+" из 10",20,10,600,39,24,Ink,true);
            status=Label(panel,"",630,10,267,39,17,Forest,true,TextAlignmentOptions.MidlineRight);
            nameField=NameInput(panel,f.Name,20,60,390);
            Button(panel,"Команда и филиалы",610,60,285,42,()=>{management=true;BuildContent();});
            Button(panel,"Сохранить имя",424,60,172,42,()=>
            {
                session.Rename(f,nameField.text); nameField.text=f.Name; Inform("Название сохранено.");
            });
            Label(panel,"Выручка "+Payroll.Money(f.Revenue)+"   ·   Расходы "+Payroll.Money(f.Expenses)+
                "   ·   Чистыми "+Payroll.Money(Net(f.Revenue,f.Expenses))+" / мес.",20,116,881,32,17,Ink,true);
            periodInfo=Label(panel,"",20,153,880,29,16,Muted);
            Label(panel,"Вложено: "+Payroll.Money(f.Invested)+"   ·   Цена продажи: "+Payroll.Money(f.Resale),
                20,190,880,30,17,Ink);
            Rule(panel,20,235,880,Border);
            var upgrade=Button(panel,f.Level==BusinessKind.MaxLevel ? "Максимальный уровень" :
                "Улучшить · "+Payroll.Money(f.Kind.UpgradePrice(f.Level)),20,258,322,42,()=>
            {
                if(!session.Upgrade(f)){Inform("На улучшение не хватает денег.");return;}
                ShowBusiness(BusinessPage.Detail); Inform("Уровень предприятия повышен.");
            },true);
            upgrade.interactable=f.Level<BusinessKind.MaxLevel;
            activityButton=Button(panel,f.Running ? "Приостановить" : "Возобновить",357,258,261,42,()=>
            {
                if(!session.ToggleBusiness(f)){Inform("Для запуска нужно на расходы: "+Payroll.Money(f.Expenses)+".");return;}
                ShowBusiness(BusinessPage.Detail);
            }).GetComponentInChildren<TextMeshProUGUI>();
            Button(panel,"Продать",642,258,254,42,()=>{saleConfirmation=true;BuildContent();Refresh(true);});
        }

        TextMeshProUGUI activityButton;
        void Inform(string value) { message=value; feedback.text=value; }

        void RefreshBusiness()
        {
            if(businessMonth!=session.Clock.Month && (nameField==null || !nameField.isFocused)){BuildContent();}
            decimal sales=0,costs=0,net=0; int count=0;
            foreach(var firm in session.Businesses)
            {
                if(firm.Sold) continue;
                count++;
                if(!firm.Running) continue;
                sales+=firm.Revenue; costs+=firm.Expenses; net+=Net(firm.Revenue,firm.Expenses);
            }
            summary.text=$"Выручка {Payroll.Money(sales)}     Расходы {Payroll.Money(costs)}     Чистыми {Payroll.Money(net)}     Предприятий: {count}";
            if(!periodInfo) return;
            var f=selectedFirm;
            periodInfo.text="С начала месяца: выручка "+Payroll.Money(f.PendingRevenue)+" · расходы "+Payroll.Money(f.PendingExpenses);
            status.text=f.Running ? "Работает" : "На паузе";
            activityButton.text=f.Running ? "Приостановить" : "Возобновить";
        }

        void Investments()
        {
            string[] names={"Акции","Недвижимость","Криптовалюта","Портфель"};
            for(int i=0;i<names.Length;i++)
            {
                int tab=i;
                Button(content,names[i],i*231,53,215,38,()=>{investmentTab=tab;assetSearch="";eventsView=false;assetPage=0;selectedAsset=null;ticket=0;marketHistory=false;tradeMessage="";BuildContent();},tab==investmentTab);
            }
            MarketContent();
        }
    }
}
