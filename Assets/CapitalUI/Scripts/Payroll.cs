using System;
using System.Globalization;

namespace CapitalBuilder.Economy
{
    public sealed class Payroll
    {
        public decimal Balance { get; private set; }
        // Sum(rate * time). Divide once at settlement, not once per frame.
        public decimal RateSeconds { get; private set; }
        public decimal Pending => decimal.Round(RateSeconds / EconomyClock.MonthSeconds, 2, MidpointRounding.AwayFromZero);

        public Payroll(decimal balance, decimal rateSeconds)
        {
            Balance = balance;
            RateSeconds = rateSeconds;
        }

        public void Accrue(decimal rate, decimal seconds) => RateSeconds += rate * seconds;
        internal void Post(decimal amount) => Balance += amount;

        public decimal Settle(out decimal gross, out decimal tax)
        {
            gross = Pending;
            tax = IncomeTax.OnSalary(gross);
            decimal pay = gross - tax;
            Balance += pay;
            RateSeconds = 0;
            return pay;
        }

        public static string Money(decimal amount) => amount.ToString(
            amount == decimal.Truncate(amount) ? "#,0" : "#,0.00", CultureInfo.GetCultureInfo("ru-RU")) + " ₽";
    }
}
