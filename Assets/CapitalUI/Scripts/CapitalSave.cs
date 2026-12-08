using System;
using System.Globalization;
using System.Collections.Generic;
using UnityEngine;
using CapitalBuilder.Economy;

namespace CapitalBuilder.UI
{
    [Serializable]
    public sealed class CapitalSave
    {
        public const int Slots = 3;
        public string name;
        public bool goldCard;
        [NonSerialized] public decimal balance;
        [NonSerialized] public decimal elapsed, workedSeconds, rateSeconds;
        [SerializeField] int version;
        internal int Version=>version;
        [SerializeField] string funds, progress, experience, accrued;
        public int speed = 1;
        public string jobId;
        public int month;
        public string savedUtc;
        public List<FinancialOperation> operations = new List<FinancialOperation>();
        public List<Business> businesses = new List<Business>();
        public MarketState market;
        public Household household;
        public BankBook bank;
        public FinancialProgress progressBook;
        [NonSerialized] string lastValid;

        static string Key(int slot)
        {
            if (slot < 0 || slot >= Slots) throw new ArgumentOutOfRangeException(nameof(slot));
            return "CapitalBuilder.Portfolio.1." + slot;
        }

        [Serializable]
        sealed class Legacy { public int balance = 10000; }

        static CapitalSave Initial(int slot, string timestamp) => new CapitalSave
        {
            name = "Портфель " + (slot + 1).ToString("00"), balance = timestamp == null ? 100m : 10000m,
            month = 1, savedUtc = timestamp
        };

        public static CapitalSave Read(int slot)
        {
            string key = Key(slot);
            if (!PlayerPrefs.HasKey(key) && !PlayerPrefs.HasKey(key+".backup")) return null;
            string raw=PlayerPrefs.GetString(key,"");
            try{return Decode(slot,raw);}
            catch(Exception e) when (e is ArgumentException || e is FormatException || e is OverflowException || e is InvalidOperationException)
            {
                if(!PlayerPrefs.HasKey(key+".backup"))throw;
                Debug.LogWarning("Восстановлена резервная копия слота "+(slot+1));
                return Decode(slot,PlayerPrefs.GetString(key+".backup"));
            }
        }
        public static bool Exists(int slot)=>PlayerPrefs.HasKey(Key(slot)) || PlayerPrefs.HasKey(Key(slot)+".backup");
        public static bool TryPreview(int slot,out CapitalSave preview)
        {
            try{preview=Read(slot);return true;}
            catch(Exception e) when (e is ArgumentException || e is FormatException || e is OverflowException || e is InvalidOperationException)
            {
                preview=null;return false;
            }
        }
        static CapitalSave Decode(int slot,string raw)
        {
            // The first menu stored only the creation timestamp under the same key.
            if (!raw.StartsWith("{", StringComparison.Ordinal))
            {
                if(!DateTime.TryParse(raw,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out _))
                    throw new FormatException("Не распознано сохранение.");
                var legacy=Initial(slot,raw);legacy.lastValid=raw;return legacy;
            }
            var save = JsonUtility.FromJson<CapitalSave>(raw);
            if(save==null || (save.version>0 && save.month<1))throw new FormatException("Повреждён календарь.");
            if(save.version==0 && !raw.Contains("\"balance\"") && !raw.Contains("\"name\""))
                throw new FormatException("Не распознан формат портфеля.");
            if (save.operations == null) save.operations = new List<FinancialOperation>();
            if (save.businesses == null) save.businesses = new List<Business>();
            if (save.version == 0)
            {
                save.balance = JsonUtility.FromJson<Legacy>(raw).balance;
                save.speed = 1;
            }
            else
            {
                save.balance = decimal.Parse(save.funds, CultureInfo.InvariantCulture);
                save.elapsed = decimal.Parse(save.progress, CultureInfo.InvariantCulture);
                save.workedSeconds = decimal.Parse(save.experience, CultureInfo.InvariantCulture);
                save.rateSeconds = decimal.Parse(save.accrued, CultureInfo.InvariantCulture);
                if(save.speed!=0 && save.speed!=1 && save.speed!=2 && save.speed!=5 && save.speed!=10 && save.speed!=20)
                    throw new FormatException("Повреждена скорость времени.");
            }
            save.lastValid=raw;
            return save;
        }

        public static CapitalSave Open(int slot)
        {
            var existing = Read(slot);
            if (existing != null) return existing;
            var save = Initial(slot, null);
            save.Write(slot);
            return save;
        }

        public void Write(int slot)
        {
            string key = Key(slot);
            if(lastValid!=null && version<6 && !PlayerPrefs.HasKey(key+".before6"))
                PlayerPrefs.SetString(key+".before6",lastValid);
            version = 6;
            funds = balance.ToString(CultureInfo.InvariantCulture);
            progress = elapsed.ToString(CultureInfo.InvariantCulture);
            experience = workedSeconds.ToString(CultureInfo.InvariantCulture);
            accrued = rateSeconds.ToString(CultureInfo.InvariantCulture);
            savedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            string json=JsonUtility.ToJson(this);
            PlayerPrefs.SetString(key+".backup",lastValid??json);
            PlayerPrefs.SetString(key,json);
            PlayerPrefs.Save();
            lastValid=json;
        }

        public static void Delete(int slot)
        {
            PlayerPrefs.DeleteKey(Key(slot));
            PlayerPrefs.DeleteKey(Key(slot)+".backup");
            PlayerPrefs.DeleteKey(Key(slot)+".before6");
            PlayerPrefs.Save();
        }

        public string Money => Payroll.Money(balance);
        public string DateLabel => DateTime.TryParseExact(savedUtc, "O", CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind, out var stamp) ? stamp.ToLocalTime().ToString("dd.MM.yyyy  HH:mm") : "—";
    }
}
