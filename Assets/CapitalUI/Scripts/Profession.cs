namespace CapitalBuilder.Economy
{
    public sealed class Profession
    {
        public readonly string Id;
        public readonly string Title;
        public readonly decimal Salary;
        public readonly int RequiredMonths;

        Profession(string id, string title, decimal salary, int months)
        {
            Id = id;
            Title = title;
            Salary = salary;
            RequiredMonths = months;
        }

        // IDs are part of the save format; salaries, names and unlock thresholds are not.
        public static readonly System.Collections.Generic.IReadOnlyList<Profession> Catalog =
            System.Array.AsReadOnly(new[] {
                new Profession("cleaner", "Уборщик", 20000m, 0),
                new Profession("courier", "Курьер", 30000m, 0),
                new Profession("cashier", "Кассир", 40000m, 2),
                new Profession("seller", "Продавец", 50000m, 4),
                new Profession("operator", "Оператор", 65000m, 6),
                new Profession("manager", "Менеджер", 85000m, 12),
                new Profession("accountant", "Бухгалтер", 110000m, 18),
                new Profession("programmer", "Программист", 150000m, 24),
                new Profession("lead", "Руководитель отдела", 220000m, 36),
                new Profession("director", "Директор", 350000m, 60)
            });

        public static Profession Find(string id)
        {
            foreach (var job in Catalog)
                if (job.Id == id) return job;
            return null;
        }
    }
}
