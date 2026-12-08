using System;
using System.Collections.Generic;
using System.Linq;

namespace CapitalBuilder.Economy
{
    public enum GoodsGroup { Cars, Garages, Aircraft, Hangars, Boats, Berths, Homes, Luxury }

    public sealed class Product
    {
        public readonly string Id, Name;
        public readonly GoodsGroup Group;
        public readonly decimal Price;
        public readonly int Capacity;
        internal Product(string id,string name,GoodsGroup group,long price,int capacity=0)
        {Id=id;Name=name;Group=group;Price=price;Capacity=capacity;}
        public GoodsGroup? Storage => Group==GoodsGroup.Cars?GoodsGroup.Garages:Group==GoodsGroup.Aircraft?
            GoodsGroup.Hangars:Group==GoodsGroup.Boats?GoodsGroup.Berths:(GoodsGroup?)null;
        public decimal Service=>MarketPricing.Round(Price*PropertyCatalog.ServiceRates[(int)Group]);
        public decimal Insurance=>Storage.HasValue||Group==GoodsGroup.Homes?MarketPricing.Round(Price*.0005m):0;
        public decimal Tax=>Storage.HasValue?MarketPricing.Round(Price*.00025m):0;
        public decimal Staff=>Price>=50000000 && Group!=GoodsGroup.Luxury?MarketPricing.Round(Price*.0008m):0;
        public decimal Monthly=>Service+Insurance+Tax+Staff;
        public decimal Resale(int ageMonths)
        {
            decimal decay=Group==GoodsGroup.Homes || Capacity>0?.001m:Group==GoodsGroup.Luxury?.003m:.008m;
            return MarketPricing.Round(Price*Math.Max(.30m,.88m-decay*Math.Max(0,ageMonths)));
        }
    }

    public static class PropertyCatalog
    {
        public static readonly string[] Groups={"Автомобили","Гаражи","Авиация","Ангары","Флот","Причалы","Жильё","Роскошь"};
        public static readonly decimal[] ServiceRates={.002m,.0008m,.004m,.001m,.003m,.001m,.001m,.0002m};
        public const int Food=4200, EconomyFood=1900, Utilities=900;
        public static readonly IReadOnlyList<Product> Items=Build();
        static readonly Dictionary<string,Product> ById=Items.ToDictionary(p=>p.Id);
        public static Product Find(string id)=>ById[id];
        static List<Product> Build()
        {
            var list=new List<Product>();
            void Add(GoodsGroup group,string id,string name,long price,int capacity=0)
                =>list.Add(new Product(id,name,group,price,capacity));
            void Series(GoodsGroup group,string prefix,string names,long[] prices,int[] capacities=null)
            {
                var titles=names.Split('|');
                for(int i=0;i<titles.Length;i++)Add(group,prefix+(i+1),titles[i],prices[i],capacities?[i]??0);
            }
            Series(GoodsGroup.Cars,"car","Lada Granta|Hyundai Solaris|Toyota Camry|BMW M5|Mercedes-Benz S-Class|Porsche 911|Lamborghini Huracán|Ferrari SF90|Bugatti Chiron|Rolls-Royce Phantom",
                new long[]{800000,1400000,4200000,14500000,21000000,23500000,38000000,97000000,350000000,85000000});
            Series(GoodsGroup.Garages,"garage","Обычный гараж|Двойной гараж|Гараж на 5 автомобилей|Подземный паркинг|Коллекционный гараж|Автомобильный комплекс",
                new long[]{280000,510000,1200000,2300000,6500000,14000000},new[]{1,2,5,10,25,50});
            Series(GoodsGroup.Aircraft,"air","Частный винтовой самолёт|Вертолёт|Cessna Citation|Bombardier Global 7500|Gulfstream G700|Персональный авиалайнер",
                new long[]{18000000,48000000,620000000,5400000000,6500000000,18000000000});
            Series(GoodsGroup.Hangars,"hangar","Лёгкий ангар|Парный ангар|Деловой терминал|Частная авиабаза",
                new long[]{4000000,7200000,18500000,43000000},new[]{1,2,5,12});
            Series(GoodsGroup.Boats,"boat","Моторная лодка|Катер|Небольшая яхта|Премиальная яхта|Суперъяхта|Мегаяхта",
                new long[]{190000,1500000,9000000,78000000,1800000000,9600000000});
            Series(GoodsGroup.Berths,"berth","Лодочное место|Частный причал|Яхтенный понтон|Собственная марина",
                new long[]{90000,290000,980000,4500000},new[]{1,3,8,24});
            Series(GoodsGroup.Homes,"home","Небольшая квартира|Просторная квартира|Загородный дом|Пентхаус|Особняк|Роскошная вилла|Частный остров",
                new long[]{2400000,6200000,13500000,42000000,95000000,280000000,4200000000});
            Series(GoodsGroup.Luxury,"lux","Кнопочный телефон|Бюджетный смартфон|Флагманский смартфон|Камерофон|Складной смартфон|Офисный ПК|Ультрабук|Рабочая станция|Игровая консоль|Игровой компьютер|Гоночный симулятор|VR-комната|Кварцевые часы|Механические часы|Часы с турбийоном|Серебряный браслет|Золотые серьги|Колье с сапфирами|Брошь с бриллиантами|Коллекционная монета|Первое издание книги|Винтажная камера|Коллекционная гитара|Авторская литография|Пейзаж маслом|Серия акварелей|Картина старого мастера|Бронзовая скульптура|Фарфоровая ваза|Арт-инсталляция",
                new long[]{1500,12000,89000,110000,165000,45000,94000,340000,55000,210000,610000,970000,6500,135000,8900000,4500,32000,320000,4200000,3800,76000,125000,540000,28000,250000,420000,140000000,590000,88000,2700000});
            return list;
        }
    }
}
