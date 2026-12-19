using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

namespace TinhLaiSuatVay
{
    public class CustomerProfile
    {
        public string Id { get; set; }
        public string OwnerUsername { get; set; }     // Tai khoan phu trach khach hang
        public string Salutation { get; set; }        // Anh / Chi / Ong / Ba / Cong ty
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string IdNumber { get; set; }          // CCCD / CMND (optional)
        public string LoanPurpose { get; set; }       // Vay mua nha, mua oto, SXKD...
        public decimal MonthlyIncomeVnd { get; set; }
        public decimal OtherMonthlyDebtVnd { get; set; }
        public string CollateralDesc { get; set; }
        public decimal CollateralValueVnd { get; set; }
        public string Notes { get; set; }
        public DateTime UpdatedAt { get; set; }

        // Optional saved loan snapshot for 1-click reload
        public bool HasSavedLoan { get; set; }
        public decimal SavedPrincipalVnd { get; set; }
        public decimal SavedMainRate { get; set; }
        public bool SavedRateIsAnnual { get; set; }
        public decimal SavedTerm { get; set; }
        public bool SavedTermIsYears { get; set; }
        public int SavedMethod { get; set; }
        public bool SavedUsePromo { get; set; }
        public decimal SavedPromoRate { get; set; }
        public int SavedPromoMonths { get; set; }
        public int SavedGraceMonths { get; set; }
        public bool SavedUseActual365 { get; set; }

        public CustomerProfile()
        {
            Id = Guid.NewGuid().ToString("N");
            Salutation = "Anh";
            LoanPurpose = "Vay mua nhà / Bất động sản";
            UpdatedAt = DateTime.Now;
            SavedRateIsAnnual = true;
        }

        [XmlIgnore]
        public string DisplayName
        {
            get
            {
                string sal = string.IsNullOrWhiteSpace(Salutation) ? "" : (Salutation.Trim() + " ");
                string name = string.IsNullOrWhiteSpace(FullName) ? "(Chưa đặt tên)" : FullName.Trim();
                return sal + name;
            }
        }

        [XmlIgnore]
        public string SummaryLine
        {
            get
            {
                string s = DisplayName;
                if (!string.IsNullOrWhiteSpace(Phone)) s += "  •  " + Phone.Trim();
                if (!string.IsNullOrWhiteSpace(LoanPurpose)) s += "  •  " + LoanPurpose.Trim();
                return s;
            }
        }

        [XmlIgnore]
        public string LoanBadgeText
        {
            get
            {
                if (!HasSavedLoan || SavedPrincipalVnd <= 0m) return "Chưa lưu khoản vay";
                return LoanCalculator.FormatVndWithUnit(SavedPrincipalVnd) + " • " +
                       Math.Round(SavedMainRate, 2) + (SavedRateIsAnnual ? "%/năm" : "%/th");
            }
        }
    }

    public class OfficerProfile
    {
        public string BankName { get; set; }
        public string OfficerName { get; set; }
        public string OfficerPhone { get; set; }
    }

    [XmlRoot("BankingCustomerData")]
    public class CustomerDatabase
    {
        public OfficerProfile Officer { get; set; }
        public List<CustomerProfile> Customers { get; set; }

        public CustomerDatabase()
        {
            Officer = new OfficerProfile();
            Customers = new List<CustomerProfile>();
        }
    }

    public static class CustomerStore
    {
        public static string GetDataFilePath()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                return Path.Combine(baseDir, "customers_data.xml");
            }
            catch
            {
                return Path.Combine(Path.GetTempPath(), "TinhLaiSuatVay_customers.xml");
            }
        }

        public static CustomerDatabase Load()
        {
            return LoadFrom(GetDataFilePath());
        }

        public static CustomerDatabase LoadFrom(string path)
        {
            try
            {
                if (!File.Exists(path))
                    return new CustomerDatabase();

                XmlSerializer ser = new XmlSerializer(typeof(CustomerDatabase));
                using (FileStream fs = File.OpenRead(path))
                {
                    CustomerDatabase db = ser.Deserialize(fs) as CustomerDatabase;
                    if (db == null) return new CustomerDatabase();
                    if (db.Officer == null) db.Officer = new OfficerProfile();
                    if (db.Customers == null) db.Customers = new List<CustomerProfile>();
                    return db;
                }
            }
            catch
            {
                return new CustomerDatabase();
            }
        }

        public static bool Save(CustomerDatabase db)
        {
            return SaveTo(db, GetDataFilePath());
        }

        public static bool SaveTo(CustomerDatabase db, string path)
        {
            try
            {
                XmlSerializer ser = new XmlSerializer(typeof(CustomerDatabase));
                using (FileStream fs = File.Create(path))
                {
                    ser.Serialize(fs, db);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
