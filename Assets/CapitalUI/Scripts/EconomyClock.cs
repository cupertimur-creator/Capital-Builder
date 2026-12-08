using System;

namespace CapitalBuilder.Economy
{
    public sealed class EconomyClock
    {
        public const int MonthSeconds = 300;
        public const int DaysPerMonth = 30;
        public decimal TotalSeconds => (Month - 1m) * MonthSeconds + Elapsed;
        public int Day => 1 + (int)(Elapsed * DaysPerMonth / MonthSeconds);
        public int Month { get; private set; }
        public int CalendarMonth => (Month - 1) % 12 + 1;
        public int Year => (Month - 1) / 12 + 1;
        public int Speed { get; private set; }
        public decimal Elapsed { get; private set; }
        public event Action<decimal> WorkedInterval;
        public event Action MonthEnded;
        public event Action DayEnded;
        internal Func<decimal,decimal> LimitToSettlement;
        internal event Action IntervalEnded;

        public EconomyClock(int month, decimal elapsed, int speed)
        {
            Month = Math.Max(1, month);
            Elapsed = elapsed >= 0 && elapsed < MonthSeconds ? elapsed : 0;
            SetSpeed(speed);
        }

        public void SetSpeed(int speed)
        {
            if (speed != 0 && speed != 1 && speed != 2 && speed != 5 && speed != 10 && speed != 20)
                throw new ArgumentOutOfRangeException(nameof(speed));
            Speed = speed;
        }

        public void Advance(decimal realSeconds)
        {
            decimal remaining = realSeconds * Speed;
            while (remaining > 0)
            {
                const int daySeconds=MonthSeconds/DaysPerMonth;
                decimal step = Math.Min(remaining, daySeconds - Elapsed%daySeconds);
                if(LimitToSettlement!=null)step=LimitToSettlement(step);
                WorkedInterval?.Invoke(step);
                remaining -= step;
                Elapsed += step;
                bool dayEnded=Elapsed%daySeconds==0;
                if (Elapsed == MonthSeconds)
                {
                    Elapsed = 0;
                    Month++;
                    MonthEnded?.Invoke();
                }
                IntervalEnded?.Invoke();
                if(dayEnded) DayEnded?.Invoke();
            }
        }
    }
}
