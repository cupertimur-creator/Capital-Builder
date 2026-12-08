using System;

namespace CapitalBuilder.Economy
{
    public static class IncomeTax
    {
        public const int SalaryPercent = 13;

        public static decimal OnSalary(decimal gross) =>
            decimal.Round(gross * SalaryPercent / 100m, 2, MidpointRounding.AwayFromZero);

        public static decimal TakeHome(decimal gross) => gross - OnSalary(gross);
        public static decimal OnInvestmentGain(decimal gain)=>OnSalary(Math.Max(0,gain));
        public const int ProfitPercent = 6;
        public static decimal OnProfit(decimal profit) =>
            decimal.Round(Math.Max(0,profit)*ProfitPercent/100m,2,MidpointRounding.AwayFromZero);
    }
}
