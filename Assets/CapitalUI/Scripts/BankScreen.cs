using System;
using System.Linq;
using System.Globalization;
using CapitalBuilder.Economy;
using TMPro;
using static CapitalBuilder.UI.CapitalTheme;

namespace CapitalBuilder.UI
{
    public sealed partial class EarningsScreen
    {
        int bankPage,planIndex,mortgageIndex;
        Contract agreement;
        string bankMessage="",bankInput="1000";
        int bankMonth;
        TMP_InputField bankAmountField;
        void BankView()
        {
            bankMonth=session.Clock.Month;
            bankAmountField=null;
            Button(content,"Продукты",480,5,183,37,()=>{bankPage=0;agreement=null;bankMessage="";BuildContent();},bankPage==0);
            Button(content,"Договоры и история",675,5,245,37,()=>{bankPage=1;agreement=null;bankMessage="";BuildContent();},bankPage==1);
            var bank=session.Bank;
            Label(content,$"Игровой банк    /    На счетах: {Rub(bank.Deposits)}      Долг: {Rub(bank.Debt)}      Платежи: {Rub(bank.Payments)} / мес.",0,52,920,37,18,Forest,true);
            if(bank.Payments>0 && bank.Payments>session.RecurringIncome*.3m)
                Label(content,"Высокая долговая нагрузка",170,5,305,37,16,Expense,true);
            if(bankPage==1)
            {
                if(agreement==null) BankHistory();else Agreement();
                return;
            }
            for(int i=0;i<5;i++)
            {
                int idx=i;
                Button(content,new[]{"Счёт","Вклад · 6 мес.","Вклад · 12 мес.","Кредит","Ипотека"}[i],i*184,99,176,39,()=>
                {planIndex=idx;bankMessage="";BuildContent();},i==planIndex);
            }
            var panel=CardPanel(content,"Условия продукта",0,153,920,346);
            var plan=(BankPlan)planIndex;bool loan=planIndex>=3;
            Label(panel,BankTerms.Names[planIndex],21,12,870,42,26,Ink,true);
            string basis=plan==BankPlan.Fixed?"простые проценты":loan?"равные доли основного долга":"ежемесячная капитализация";
            Label(panel,$"{BankTerms.Annual[planIndex]*100:0.##}% годовых   ·   {basis}   ·   "+(planIndex==0?"без срока":BankTerms.Months[planIndex]+" мес."),22,64,874,34,18,Ink);
            var homes=PropertyCatalog.Items.Where(p=>p.Group==GoodsGroup.Homes).ToArray();
            var home=plan==BankPlan.Mortgage?homes[mortgageIndex]:null;
            decimal amount=0;
            var preview=Label(panel,"",22,173,874,60,17,Ink);
            void Preview(string input)
            {
                decimal.TryParse(input.Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out amount);
                if(home!=null)amount=MarketPricing.Round(home.Price*BankTerms.MortgageShare);
                if(amount<100 || amount>10000000000000m){preview.text="Введите сумму от 100 ₽.";return;}
                var test=new Contract{plan=plan,originalCents=(long)(amount*100),balanceCents=(long)(amount*100),
                    rateBps=(int)(BankTerms.Annual[planIndex]*10000),term=BankTerms.Months[planIndex]};
                preview.text=loan?$"Первый платёж: {Rub(test.Payment)}    ·    Всего к возврату: {Rub(test.FullCost)}\n"+
                    (home==null?"Досрочное погашение без комиссии.":$"Первоначальный взнос: {Rub(home.Price-amount)} · жильё в залоге до погашения."):
                    $"Проценты за первый полный месяц: {Rub(MarketPricing.Round(amount*test.Rate/12))}\n"+
                    (plan==BankPlan.Savings?"Закрытие в любой день с начисленными процентами.":"Досрочное закрытие: возврат первоначальной суммы без процентов.");
            }
            if(home!=null)Button(panel,home.Name+"  ›",22,113,480,42,()=>{mortgageIndex=(mortgageIndex+1)%homes.Length;BuildContent();});
            else
            {
                Label(panel,"Сумма, ₽",22,112,112,42,18,Muted);
                var input=NameInput(panel,bankInput,144,111,276);
                bankAmountField=input;
                input.onValueChanged.AddListener(v=>{bankInput=v;Preview(v);});
            }
            Preview(bankInput);
            Label(panel,bankMessage,22,237,875,42,17,Expense);
            Button(panel,"Оформить договор",583,285,313,42,()=>
            {bankMessage=session.StartContract(plan,amount,home);BuildContent();},true);
        }
        void BankHistory()
        {
            var contracts=session.Bank.contracts;
            var list=ScrollList(content,"Банковская история",0,104,920,390,contracts.Count*70);
            if(contracts.Count==0)Label(list,"Договоров ещё нет. Сравните условия на вкладке «Продукты».",18,22,880,65,21,Muted);
            for(int i=0;i<contracts.Count;i++)
            {
                var c=contracts[contracts.Count-1-i];int y=i*70;
                Label(list,$"№{c.number} · {BankTerms.Names[(int)c.plan]}",18,y+3,490,34,18,Ink,true);
                Label(list,(c.closed?"Закрыт":"Действует")+$"   ·   Месяц открытия {c.openedMonth}   ·   Просрочек: {c.lateMonths}",18,y+38,570,24,15,Muted);
                Label(list,Rub(c.Balance),581,y+12,185,42,16,Forest);
                Button(list,"Детали",777,y+12,128,40,()=>{agreement=c;bankMessage="";BuildContent();});
            }
        }
        void Agreement()
        {
            var c=agreement;
            Label(content,$"Договор №{c.number}   ·   {BankTerms.Names[(int)c.plan]}   ·   {c.Rate*100:0.##}% годовых",0,101,920,36,21,Ink,true);
            Label(content,$"Открыт на {Rub(c.Original)}   ·   Остаток {Rub(c.Balance)}   ·   "+(c.closed?"Завершён":"Действует"),0,143,920,33,17,Muted);
            if(c.Loan)
            {
                Label(content,"План при своевременной оплате: месяц / основной долг / проценты / остаток",0,186,920,31,16,Forest);
                int remaining=c.closed?0:Math.Max(1,c.term-c.paidMonths);
                var list=ScrollList(content,"График платежей",0,224,920,133,remaining*31);
                decimal balance=c.Balance;
                for(int i=0;i<remaining && balance>0;i++)
                {
                    decimal principal=i+1==remaining?balance:Math.Min(balance,c.NextPrincipal+(i==0?c.dueCents/100m:0));
                    decimal interest=MarketPricing.Round(balance*c.Rate/12)+(i==0?c.Interest:0);balance-=principal;
                    Label(list,$"{c.openedMonth+c.paidMonths+i+1}     ·     {Rub(principal)}     ·     {Rub(interest)}     ·     {Rub(balance)}",12,31*i,893,30,15,Ink);
                }
            }
            else Label(content,c.term==0?"Счёт до востребования.":"Плановый возврат: игровой месяц "+(c.openedMonth+c.term),0,195,920,50,19,Forest);
            Label(content,bankMessage,0,365,920,38,16,Expense);
            if(c.closed)return;
            TMP_InputField input=null;
            if(c.Loan) input=NameInput(content,"1000",0,425,280);
            if(c.plan==BankPlan.Savings)
            {
                input=NameInput(content,"1000",0,425,186);
                void Transfer(bool deposit)
                {
                    decimal.TryParse(input.text.Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var amount);
                    bankMessage=session.TransferSavings(c,amount,deposit);BuildContent();
                }
                Button(content,"Пополнить",198,425,160,42,()=>Transfer(true));
                Button(content,"Снять",370,425,157,42,()=>Transfer(false));
            }
            bankAmountField=input;
            Button(content,c.Loan?"Погасить на сумму":"Подтвердить закрытие",550,425,370,42,()=>
            {
                decimal amount=0;
                if(input!=null)decimal.TryParse(input.text.Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out amount);
                bankMessage=session.EndContract(c,amount);BuildContent();
            },true);
        }
    }
}
