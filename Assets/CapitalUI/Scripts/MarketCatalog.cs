using System;
using System.Collections.Generic;
using System.Linq;

namespace CapitalBuilder.Economy
{
    public enum MarketGroup { Stock, Property, Coin }

    public sealed class MarketAsset
    {
        public readonly string Symbol, Name, Sector;
        public readonly MarketGroup Group;
        public readonly decimal BasePrice, MonthlyIncome;
        public readonly int Key;
        public readonly string Description;
        public readonly decimal Volatility;
        public bool Archived => Legacy.Contains(this) && Group!=MarketGroup.Property;

        MarketAsset(string symbol,string name,string sector,MarketGroup group,int price,decimal income=0,string description="",decimal volatility=.32m)
        {
            Symbol=symbol; Name=name; Sector=sector; Group=group; BasePrice=price; MonthlyIncome=income;
            Description=description; Volatility=volatility;
            foreach(char c in symbol) Key=unchecked(Key*31+c);
        }

        internal static readonly IReadOnlyList<MarketAsset> Legacy=Array.AsReadOnly(new[]{
            new MarketAsset("VTR","Ветроконтур","Энергетика",MarketGroup.Stock,480,1.8m),
            new MarketAsset("LNS","Линзариум","Оптика",MarketGroup.Stock,320),
            new MarketAsset("TRK","Терраколея","Транспорт",MarketGroup.Stock,720,3),
            new MarketAsset("SOT","Сотолист","Связь",MarketGroup.Stock,210,0.8m),
            new MarketAsset("FAR","Фарнелла","Медицина",MarketGroup.Stock,640),
            new MarketAsset("PLV","Полевика","Агротехника",MarketGroup.Stock,185,0.6m),
            new MarketAsset("MST","Мостолит","Строительство",MarketGroup.Stock,950,4),
            new MarketAsset("OBL","Облакод","Облачные сервисы",MarketGroup.Stock,1250),
            new MarketAsset("ISK","Искролит","Металлургия",MarketGroup.Stock,560,2),
            new MarketAsset("RIT","Ритмополис","Развлечения",MarketGroup.Stock,80),
            new MarketAsset("G01","Гараж","Недвижимость",MarketGroup.Property,300000,3500),
            new MarketAsset("G02","Студия","Недвижимость",MarketGroup.Property,2000000,18000),
            new MarketAsset("G03","Однокомнатная квартира","Недвижимость",MarketGroup.Property,4000000,31000),
            new MarketAsset("G04","Двухкомнатная квартира","Недвижимость",MarketGroup.Property,7000000,51000),
            new MarketAsset("G05","Частный дом","Недвижимость",MarketGroup.Property,12000000,84000),
            new MarketAsset("G06","Коммерческое помещение","Недвижимость",MarketGroup.Property,25000000,195000),
            new MarketAsset("G07","Торговый центр","Недвижимость",MarketGroup.Property,100000000,850000),
            new MarketAsset("YAR","Ярекс","Монета",MarketGroup.Coin,340),
            new MarketAsset("FLO","Флоринта","Монета",MarketGroup.Coin,1200),
            new MarketAsset("NIB","Нимбикс","Монета",MarketGroup.Coin,21000),
            new MarketAsset("TEY","Тейра","Монета",MarketGroup.Coin,92),
            new MarketAsset("LUM","Люмарис","Монета",MarketGroup.Coin,5700),
            new MarketAsset("QOR","Кворель","Монета",MarketGroup.Coin,1400),
            new MarketAsset("VIL","Вилон","Монета",MarketGroup.Coin,34000)
        });

        static MarketAsset Stock(string symbol,string name,string sector,int price,decimal div,decimal vol,string description)=>
            new MarketAsset(symbol,name,sector,MarketGroup.Stock,price,div,description,vol);
        static MarketAsset Coin(string symbol,string name,int price,decimal vol,string description)=>
            new MarketAsset(symbol,name,"Цифровые активы",MarketGroup.Coin,price,0,description,vol);
        public static readonly IReadOnlyList<MarketAsset> Catalog=Array.AsReadOnly(new[]{
            Stock("AAPL","Apple","Электроника",15800,14,.32m,"Продажи устройств и сервисов зависят от потребительского спроса."),
            Stock("NVDA","NVIDIA","Полупроводники",11600,1,.53m,"Ускорители для дата-центров чувствительны к циклу инвестиций."),
            Stock("MSFT","Microsoft","Облачные сервисы",32000,48,.26m,"Облачная инфраструктура и корпоративные подписки."),
            Stock("TSLA","Tesla","Автомобили",20200,0,.57m,"Электромобили: спрос зависит от ставок и стоимости батарей."),
            Stock("AMZN","Amazon","Торговля",16200,0,.35m,"Розничная торговля, логистика и облачная инфраструктура."),
            Stock("GOOGL","Google (Alphabet)","Реклама",14100,12,.31m,"Поиск и видеосервисы зависят от рекламных бюджетов."),
            Stock("META","Meta","Реклама",42600,22,.39m,"Социальные платформы зарабатывают на цифровой рекламе."),
            Stock("AMD","AMD","Полупроводники",10800,0,.49m,"Процессоры и графические чипы для ПК и серверов."),
            Stock("INTC","Intel","Полупроводники",2200,0,.41m,"Собственные фабрики требуют крупных капиталовложений."),
            Stock("KO","Coca-Cola","Потребительские товары",5100,18,.17m,"Напитки повседневного спроса слабее реагируют на спады."),
            Stock("NFLX","Netflix","Медиа",7400,0,.42m,"Подписки на видео и затраты на производство контента."),
            Stock("SBER","Сбербанк","Банки",280,1.3m,.29m,"Розничные и корпоративные кредиты зависят от деловой активности."),
            Stock("GAZP","Газпром","Энергетика",95,.35m,.39m,"Газовая инфраструктура и поставки промышленным клиентам."),
            Stock("LKOH","Лукойл","Энергетика",6400,28,.33m,"Добыча и переработка нефти реагируют на сырьевой цикл."),
            Stock("YDEX","Яндекс","Облачные сервисы",3800,3,.43m,"Поиск, облако и городские цифровые сервисы."),
            Coin("BTC","Bitcoin",6500000,.54m,"Децентрализованная платёжная сеть с ограниченной эмиссией."),
            Coin("ETH","Ethereum",264000,.63m,"Сеть смарт-контрактов и децентрализованных приложений."),
            Coin("SOL","Solana",11800,.78m,"Блокчейн для быстрых переводов и приложений."),
            Coin("XRP","XRP",154,.71m,"Актив сети XRP Ledger для расчётов."),
            Coin("BNB","BNB",48000,.61m,"Монета экосистемы BNB Chain."),
            Coin("DOGE","Dogecoin",15,.91m,"Платёжная монета с высокой чувствительностью к настроениям."),
            Coin("ADA","Cardano",54,.73m,"Сеть с подтверждением доли и программируемыми контрактами."),
            Coin("LTC","Litecoin",7200,.59m,"Платёжная сеть с коротким интервалом между блоками."),
            Coin("AVAX","Avalanche",2200,.82m,"Платформа специализированных блокчейнов."),
            Coin("TON","Toncoin",430,.76m,"Монета сети The Open Network.")
        }.Concat(Legacy.Where(a=>a.Group==MarketGroup.Property)).ToArray());
        static readonly Dictionary<string,MarketAsset> Symbols=Legacy.Concat(Catalog).Distinct().ToDictionary(a=>a.Symbol);
        public static MarketAsset Find(string symbol)
        {
            if(Symbols.TryGetValue(symbol,out var asset)) return asset;
            throw new ArgumentException("Неизвестный актив: "+symbol);
        }
    }

    // Bounded, interpolated price bands. Reconstruct any past daily close from the save seed.
    public static class MarketPricing
    {
        public const int SessionsPerDay=4;
        public const decimal MaintenanceRate=.001m, RepairRate=.002m, MonthlyPropertyTax=.0005m;
        public const int VacancyPercent=18, RepairPercent=10;
        public static decimal Round(decimal amount)=>decimal.Round(amount,2,MidpointRounding.AwayFromZero);
        // Settle fractional lots in whole kopecks without paying out rounding gains on split orders.
        public static decimal TradeAmount(decimal price,decimal quantity,bool buy)
        {
            decimal cents=price*quantity*100;
            return (buy ? decimal.Ceiling(cents) : decimal.Floor(cents))/100;
        }

        public static uint Draw(int seed,int key,int index)
        {
            unchecked
            {
                uint x=(uint)seed ^ ((uint)key*0x85ebca6bu) ^ ((uint)index*0x9e3779b9u);
                x^=x>>16; x*=0x7feb352du; x^=x>>15; x*=0x846ca68bu;
                return x^(x>>16);
            }
        }
        static decimal Noise(int seed,int key,int i)=>Draw(seed,key,i)%20001/10000m-1;
        static decimal Wave(int seed,int key,int day,int width)
        {
            int i=day/width;
            decimal u=(day%width)/(decimal)width;
            return Noise(seed,key,i)*(1-u)+Noise(seed,key,i+1)*u;
        }
        public static int EventTarget(int seed,int month)=>(int)(Draw(seed,83,month)%15);
        static bool Crisis(int seed,int month)=>month>=0 && Draw(seed,631,month/3)%5==0;
        public static decimal Demand(int seed,int month)=>Crisis(seed,month)?-.16m:Crisis(seed,month-3)?.09m:0;
        public static bool Expansion(int seed,int month)=>Draw(seed,91,month)%2==0;
        public static string EventText(int seed,int day)
        {
            int month=day/30;
            var company=MarketAsset.Catalog[EventTarget(seed,month)];
            return (Crisis(seed,month)?"Кризис ликвидности":Crisis(seed,month-3)?"Восстановление рынка":"Устойчивый спрос")+" · "+company.Sector+
                (Expansion(seed,month) ? ": рост заказов." : ": спад заказов.");
        }
        public static decimal Price(MarketAsset a,int seed,int day)
        {
            if(day<=0) return a.BasePrice;
            bool property=a.Group==MarketGroup.Property, coin=a.Group==MarketGroup.Coin;
            decimal amplitude=property ? .17m : a.Archived ? (coin?.68m:.32m) : a.Volatility;
            decimal movement=.55m*Wave(seed,a.Key,day,property?90:23)
                +.30m*Wave(seed+1,a.Key,day,property?28:6)+.15m*Wave(seed+2,a.Key,day,property?12:1);
            decimal factor=1+amplitude*movement*Math.Min(1m,day/(property?60m:8m));
            if(a.Archived && a.Group==MarketGroup.Stock && a==MarketAsset.Legacy[(int)(Draw(seed,83,day/30)%10)])
                factor+=(Expansion(seed,day/30)?1:-1)*.12m*Math.Min(day%30+1,30-day%30)/15m;
            if(!property && !a.Archived)
            {
                decimal sector=a.Sector==MarketAsset.Catalog[EventTarget(seed,day/30)].Sector ?
                    (Expansion(seed,day/30)?1:-1)*.11m*Math.Min(day%30+1,30-day%30)/15m : 0;
                factor+=Demand(seed,day/30)*Math.Min(1m,day/10m)+sector;
            }
            return Round(a.BasePrice*Math.Max(.04m,factor));
        }
        public static decimal Quote(MarketAsset asset,int seed,int tick)
        {
            int day=tick/SessionsPerDay,phase=tick%SessionsPerDay;
            decimal opening=Price(asset,seed,day);
            if(phase==0 || asset.Archived || asset.Group==MarketGroup.Property)return opening;
            decimal fraction=phase/(decimal)SessionsPerDay;
            decimal swing=Noise(seed+17,asset.Key,tick)*asset.BasePrice*asset.Volatility*.06m;
            return Round(Math.Max(asset.BasePrice*.035m,opening+(Price(asset,seed,day+1)-opening)*fraction+swing));
        }
    }
}
