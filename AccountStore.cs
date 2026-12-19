using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Xml.Serialization;

namespace TinhLaiSuatVay
{
    public enum AccountRole
    {
        Admin = 0,
        Staff = 1
    }

    public class UserAccount
    {
        public string Id { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string PasswordSalt { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string BankBranch { get; set; }
        public AccountRole Role { get; set; }
        public bool IsActive { get; set; }
        public bool IsDefaultPassword { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginAt { get; set; }

        public UserAccount()
        {
            Id = Guid.NewGuid().ToString("N");
            Role = AccountRole.Staff;
            IsActive = true;
            CreatedAt = DateTime.Now;
        }

        [XmlIgnore]
        public string RoleDisplay
        {
            get { return Role == AccountRole.Admin ? "Quản trị viên (Admin)" : "Chuyên viên tín dụng"; }
        }

        [XmlIgnore]
        public string StatusDisplay
        {
            get { return IsActive ? "Đang hoạt động" : "Đã khóa"; }
        }
    }

    [XmlRoot("BankingAccountDatabase")]
    public class AccountDatabase
    {
        public string LastUsername { get; set; }
        public List<UserAccount> Accounts { get; set; }

        public AccountDatabase()
        {
            Accounts = new List<UserAccount>();
        }
    }

    public static class PasswordSecurity
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 50000;

        public static void CreateHash(string password, out string hashBase64, out string saltBase64)
        {
            byte[] salt = new byte[SaltSize];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(salt);
            }

            byte[] hash = ComputePbkdf2(password ?? "", salt);
            saltBase64 = Convert.ToBase64String(salt);
            hashBase64 = Convert.ToBase64String(hash);
        }

        public static bool Verify(string password, string storedHashBase64, string storedSaltBase64)
        {
            if (string.IsNullOrEmpty(storedHashBase64) || string.IsNullOrEmpty(storedSaltBase64))
                return false;

            try
            {
                byte[] salt = Convert.FromBase64String(storedSaltBase64);
                byte[] expected = Convert.FromBase64String(storedHashBase64);
                byte[] actual = ComputePbkdf2(password ?? "", salt);
                return ConstantTimeEquals(expected, actual);
            }
            catch
            {
                return false;
            }
        }

        private static byte[] ComputePbkdf2(string password, byte[] salt)
        {
            using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations))
            {
                return pbkdf2.GetBytes(HashSize);
            }
        }

        private static bool ConstantTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
                diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }

    public static class AccountStore
    {
        public const string DefaultAdminUsername = "admin";
        public const string DefaultAdminPassword = "123456";

        public static string GetDataFilePath()
        {
            try
            {
                return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "accounts_data.xml");
            }
            catch
            {
                return Path.Combine(Path.GetTempPath(), "TinhLaiSuatVay_accounts.xml");
            }
        }

        public static AccountDatabase Load()
        {
            return LoadFrom(GetDataFilePath());
        }

        public static AccountDatabase LoadFrom(string path)
        {
            AccountDatabase db = null;
            try
            {
                if (File.Exists(path))
                {
                    XmlSerializer ser = new XmlSerializer(typeof(AccountDatabase));
                    using (FileStream fs = File.OpenRead(path))
                    {
                        db = ser.Deserialize(fs) as AccountDatabase;
                    }
                }
            }
            catch
            {
                db = null;
            }

            if (db == null) db = new AccountDatabase();
            if (db.Accounts == null) db.Accounts = new List<UserAccount>();

            // Ensure at least one Admin account exists on first run
            if (db.Accounts.Count == 0)
            {
                string hash, salt;
                PasswordSecurity.CreateHash(DefaultAdminPassword, out hash, out salt);
                db.Accounts.Add(new UserAccount
                {
                    Username = DefaultAdminUsername,
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    FullName = "Khánh Trịnh",
                    Phone = "0919616090",
                    BankBranch = "",
                    Role = AccountRole.Admin,
                    IsActive = true,
                    IsDefaultPassword = true,
                    CreatedAt = DateTime.Now
                });
                db.LastUsername = DefaultAdminUsername;
                SaveTo(db, path);
            }

            return db;
        }

        public static bool Save(AccountDatabase db)
        {
            return SaveTo(db, GetDataFilePath());
        }

        public static bool SaveTo(AccountDatabase db, string path)
        {
            try
            {
                XmlSerializer ser = new XmlSerializer(typeof(AccountDatabase));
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

        public static UserAccount FindByUsername(AccountDatabase db, string username)
        {
            if (db == null || db.Accounts == null || string.IsNullOrWhiteSpace(username))
                return null;

            string norm = username.Trim();
            for (int i = 0; i < db.Accounts.Count; i++)
            {
                if (string.Equals(db.Accounts[i].Username, norm, StringComparison.OrdinalIgnoreCase))
                    return db.Accounts[i];
            }
            return null;
        }

        public static UserAccount Authenticate(AccountDatabase db, string username, string password, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            {
                error = "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.";
                return null;
            }

            UserAccount acc = FindByUsername(db, username);
            if (acc == null || !PasswordSecurity.Verify(password, acc.PasswordHash, acc.PasswordSalt))
            {
                error = "Sai tên đăng nhập hoặc mật khẩu.";
                return null;
            }

            if (!acc.IsActive)
            {
                error = "Tài khoản này đang bị khóa. Vui lòng liên hệ Quản trị viên.";
                return null;
            }

            acc.LastLoginAt = DateTime.Now;
            db.LastUsername = acc.Username;
            return acc;
        }

        public static int CountActiveAdmins(AccountDatabase db)
        {
            if (db == null || db.Accounts == null) return 0;
            int count = 0;
            for (int i = 0; i < db.Accounts.Count; i++)
            {
                if (db.Accounts[i].Role == AccountRole.Admin && db.Accounts[i].IsActive)
                    count++;
            }
            return count;
        }

        public static bool HasDefaultAdminCredentials(AccountDatabase db)
        {
            UserAccount admin = FindByUsername(db, DefaultAdminUsername);
            return admin != null && admin.IsDefaultPassword &&
                   PasswordSecurity.Verify(DefaultAdminPassword, admin.PasswordHash, admin.PasswordSalt);
        }
    }
}
