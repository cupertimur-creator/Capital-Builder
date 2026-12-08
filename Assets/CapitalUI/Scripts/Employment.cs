namespace CapitalBuilder.Economy
{
    public sealed class Employment
    {
        public Profession Current { get; private set; }
        readonly EconomyClock clock;
        decimal previousWork, startedAt;
        public decimal WorkedSeconds => previousWork + (Current == null ? 0 : clock.TotalSeconds - startedAt);
        public decimal Months => WorkedSeconds / EconomyClock.MonthSeconds;

        public Employment(EconomyClock clock, string id, decimal workedSeconds)
        {
            this.clock = clock;
            Current = Profession.Find(id);
            previousWork = workedSeconds;
            startedAt = clock.TotalSeconds;
        }

        public bool Eligible(Profession job) => WorkedSeconds >= job.RequiredMonths * EconomyClock.MonthSeconds;

        public bool Change(Profession next)
        {
            if (Current == next || (next != null && !Eligible(next))) return false;
            previousWork = WorkedSeconds;
            startedAt = clock.TotalSeconds;
            Current = next;
            return true;
        }
    }
}
