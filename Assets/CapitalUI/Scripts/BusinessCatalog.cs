using System;
using System.Collections.Generic;

namespace CapitalBuilder.Economy
{
    public sealed class BusinessKind
    {
        public readonly string Id, Title;
        public readonly decimal Price, Revenue, Expenses;
        public const int MaxLevel = 10;

        BusinessKind(string id, string title, decimal price, decimal revenue, decimal expenses)
        {
            Id=id; Title=title; Price=price; Revenue=revenue; Expenses=expenses;
        }

        public decimal RevenueAt(int level) => Revenue*(1m+.25m*(level-1));
        public decimal ExpensesAt(int level) => Expenses*(1m+.18m*(level-1));
        public decimal UpgradePrice(int currentLevel) => Price*(.30m+.12m*(currentLevel-1));
        public static readonly IReadOnlyList<BusinessKind> Catalog = Array.AsReadOnly(new[] {
            new BusinessKind("shop","Интернет-магазин",50000,12000,7000),
            new BusinessKind("coffee","Кофейня",150000,35000,20000),
            new BusinessKind("wash","Автомойка",350000,80000,45000),
            new BusinessKind("market","Супермаркет",800000,180000,100000),
            new BusinessKind("restaurant","Ресторан",2000000,450000,250000),
            new BusinessKind("it","IT-компания",5000000,1200000,700000),
            new BusinessKind("factory","Завод",15000000,3500000,2000000),
            new BusinessKind("studio","Дизайн-студия",90000,23500,14000),
            new BusinessKind("logistics","Логистический центр",48000000,7100000,5400000),
            new BusinessKind("energy","Энергетическая компания",350000000,34000000,26000000),
            new BusinessKind("chips","Фабрика процессоров",4100000000,410000000,320000000)
        });

        public static BusinessKind Find(string id)
        {
            foreach(var kind in Catalog) if(kind.Id==id) return kind;
            throw new ArgumentException("Неизвестный тип предприятия: "+id);
        }
    }
}
