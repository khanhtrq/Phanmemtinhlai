using System;
using System.IO;
using System.Windows;

namespace TinhLaiSuatVay
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            if (args != null && args.Length > 0 && args[0] == "--test")
            {
                return RunSelfTests();
            }

            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            while (true)
            {
                LoginWindow login = new LoginWindow();
                bool? ok = login.ShowDialog();
                if (ok != true || login.AuthenticatedUser == null)
                    break;

                MainWindow win = new MainWindow(login.Database, login.AuthenticatedUser);
                win.ShowDialog();
                if (!win.RequestedLogout)
                    break;
            }

            app.Shutdown(0);
            return 0;
        }

        private static int RunSelfTests()
        {
            // Test 1: Reducing Balance - 100M, 12%/yr, 12 months
            LoanResult r1 = LoanCalculator.Calculate(new LoanRequest
            {
                PrincipalVnd = 100000000m,
                MainRateInput = 12m,
                RateIsAnnual = true,
                TermInput = 12m,
                TermIsYears = false,
                Method = LoanMethod.ReducingBalance
            });
            if (!r1.IsValid || Math.Round(r1.TotalInterest, 0) != 6500000m || Math.Round(r1.FirstMonthPayment, 0) != 9333333m)
                return 1;

            // Test 2: Equal Installment (EMI) - 100M, 12%/yr, 12 months
            LoanResult r2 = LoanCalculator.Calculate(new LoanRequest
            {
                PrincipalVnd = 100000000m,
                MainRateInput = 12m,
                RateIsAnnual = true,
                TermInput = 12m,
                TermIsYears = false,
                Method = LoanMethod.EqualInstallment
            });
            if (!r2.IsValid || Math.Abs(Math.Round(r2.FirstMonthPayment, 0) - 8884879m) > 2m || r2.Schedule[11].ClosingBalance != 0m)
                return 2;

            // Test 3: Flat Rate - 100M, 12%/yr, 12 months
            LoanResult r3 = LoanCalculator.Calculate(new LoanRequest
            {
                PrincipalVnd = 100000000m,
                MainRateInput = 12m,
                RateIsAnnual = true,
                TermInput = 12m,
                TermIsYears = false,
                Method = LoanMethod.FlatRate
            });
            if (!r3.IsValid || Math.Round(r3.TotalInterest, 0) != 12000000m || Math.Round(r3.TotalPayment, 0) != 112000000m)
                return 3;

            // Test 4: 2-stage Promo + Floating Rate (120M, 6% for 6 months -> 12% for 6 months, Reducing Balance)
            LoanResult r4 = LoanCalculator.Calculate(new LoanRequest
            {
                PrincipalVnd = 120000000m,
                MainRateInput = 12m,
                RateIsAnnual = true,
                TermInput = 12m,
                TermIsYears = false,
                Method = LoanMethod.ReducingBalance,
                UsePromoRate = true,
                PromoRateInput = 6m,
                PromoMonths = 6
            });
            // Month 1: Principal 10M + Interest 120M * 0.5% (600k) = 10.6M
            // Month 7: Opening 60M, Principal 10M + Interest 60M * 1% (600k) = 10.6M
            if (!r4.IsValid || Math.Round(r4.Schedule[0].TotalPayment, 0) != 10600000m ||
                Math.Round(r4.Schedule[6].TotalPayment, 0) != 10600000m || r4.Schedule[11].ClosingBalance != 0m)
                return 4;

            // Test 5: Grace Period (100M, 12%/yr, 14 months, 2 months grace -> 12 months amortization)
            LoanResult r5 = LoanCalculator.Calculate(new LoanRequest
            {
                PrincipalVnd = 100000000m,
                MainRateInput = 12m,
                RateIsAnnual = true,
                TermInput = 14m,
                TermIsYears = false,
                Method = LoanMethod.ReducingBalance,
                GraceMonths = 2
            });
            // Months 1-2: Principal 0, Interest 1M each. Months 3-14: Reducing balance over 12 months (interest 6.5M) -> Total interest = 8.5M
            if (!r5.IsValid || r5.Schedule[0].PrincipalPaid != 0m || Math.Round(r5.Schedule[0].InterestPaid, 0) != 1000000m ||
                Math.Round(r5.TotalInterest, 0) != 8500000m || r5.Schedule[13].ClosingBalance != 0m)
                return 5;

            // Test 6: Actual/365 day count (Jan 2026 -> Feb 2026 = 31 days)
            LoanResult r6 = LoanCalculator.Calculate(new LoanRequest
            {
                PrincipalVnd = 365000000m,
                MainRateInput = 10m,
                RateIsAnnual = true,
                TermInput = 12m,
                TermIsYears = false,
                Method = LoanMethod.ReducingBalance,
                UseActual365 = true,
                DisbursementDate = new DateTime(2026, 1, 1)
            });
            // Month 1 (31 days): 365,000,000 * 10% * 31 / 365 = 3,100,000 VND exactly!
            if (!r6.IsValid || r6.Schedule[0].DaysInPeriod != 31 || Math.Round(r6.Schedule[0].InterestPaid, 0) != 3100000m)
                return 6;

            // Test 7: Reverse Loan Calculator (Max principal for 10M/mo, 12%/yr, 12 months)
            decimal maxEmi = LoanCalculator.CalculateMaxLoanPrincipal(8884878.87m, 12m, true, 12, LoanMethod.EqualInstallment);
            if (Math.Abs(maxEmi - 100000000m) > 50m)
                return 7;

            decimal maxRed = LoanCalculator.CalculateMaxLoanPrincipal(9333333.33m, 12m, true, 12, LoanMethod.ReducingBalance);
            if (Math.Abs(maxRed - 100000000m) > 50m)
                return 8;

            // Test 8: Early Settlement Simulator on r1 at month 6 with 2% penalty
            // After 6 months of 100M / 12m: remaining balance = 50,000,000; 2% penalty = 1,000,000; payoff = 51,000,000
            EarlySettlementResult es = LoanCalculator.CalculateEarlySettlement(r1, 6, 2m);
            if (!es.IsValid || Math.Round(es.RemainingPrincipal, 0) != 50000000m ||
                Math.Round(es.PenaltyFee, 0) != 1000000m || Math.Round(es.TotalPayoffNeeded, 0) != 51000000m)
                return 9;

            // Test 9: Advisory HTML & CSV generation smoke test
            string tmpHtml = Path.Combine(Path.GetTempPath(), "test_advisory_bvp.html");
            string tmpCsv = Path.Combine(Path.GetTempPath(), "test_advisory_bvp.csv");
            AdvisoryExporter.ExportPrintableHtml(tmpHtml, r4, new AdvisoryMetadata { BankName = "Test Bank", CustomerName = "Nguyen Van A" });
            AdvisoryExporter.ExportCsv(tmpCsv, r4, new AdvisoryMetadata { BankName = "Test Bank" });
            if (!File.Exists(tmpHtml) || !File.Exists(tmpCsv))
                return 10;
            File.Delete(tmpHtml);
            File.Delete(tmpCsv);

            // Test 10: CustomerStore XML round-trip persistence
            string tmpXml = Path.Combine(Path.GetTempPath(), "test_customers_bvp.xml");
            CustomerDatabase db = new CustomerDatabase();
            db.Officer.BankName = "Ngan hang A";
            db.Officer.OfficerName = "Khanh Trinh";
            db.Officer.OfficerPhone = "0919616090";
            db.Customers.Add(new CustomerProfile
            {
                Salutation = "Anh",
                FullName = "Nguyen Van An",
                Phone = "0912345678",
                LoanPurpose = "Vay mua nha",
                MonthlyIncomeVnd = 40000000m,
                CollateralValueVnd = 2500000000m,
                HasSavedLoan = true,
                SavedPrincipalVnd = 1200000000m
            });
            if (!CustomerStore.SaveTo(db, tmpXml)) return 11;
            CustomerDatabase loaded = CustomerStore.LoadFrom(tmpXml);
            File.Delete(tmpXml);
            if (loaded.Customers.Count != 1 || loaded.Customers[0].FullName != "Nguyen Van An" ||
                loaded.Customers[0].SavedPrincipalVnd != 1200000000m || loaded.Officer.OfficerPhone != "0919616090")
                return 12;

            // Test 11: PBKDF2 password hashing, AccountStore auth, lockout & persistence
            string tmpAcc = Path.Combine(Path.GetTempPath(), "test_accounts_bvp.xml");
            if (File.Exists(tmpAcc)) File.Delete(tmpAcc);
            AccountDatabase adb = AccountStore.LoadFrom(tmpAcc);
            if (adb.Accounts.Count != 1 || !AccountStore.HasDefaultAdminCredentials(adb)) return 13;

            string err;
            UserAccount authOk = AccountStore.Authenticate(adb, "admin", "123456", out err);
            if (authOk == null || authOk.Role != AccountRole.Admin) return 14;

            UserAccount authBad = AccountStore.Authenticate(adb, "admin", "wrongpass", out err);
            if (authBad != null) return 15;

            string sHash, sSalt;
            PasswordSecurity.CreateHash("staff@2026", out sHash, out sSalt);
            UserAccount staff = new UserAccount
            {
                Username = "nv01",
                PasswordHash = sHash,
                PasswordSalt = sSalt,
                FullName = "Tran Thi B",
                Role = AccountRole.Staff,
                IsActive = false // Locked account
            };
            adb.Accounts.Add(staff);
            AccountStore.SaveTo(adb, tmpAcc);
            AccountDatabase adb2 = AccountStore.LoadFrom(tmpAcc);
            File.Delete(tmpAcc);

            UserAccount lockedAttempt = AccountStore.Authenticate(adb2, "nv01", "staff@2026", out err);
            if (lockedAttempt != null) return 16; // Must block locked account!

            adb2.Accounts[1].IsActive = true;
            UserAccount staffOk = AccountStore.Authenticate(adb2, "nv01", "staff@2026", out err);
            if (staffOk == null || staffOk.Role != AccountRole.Staff || AccountStore.CountActiveAdmins(adb2) != 1)
                return 17;

            // Test 12: PrepaymentPolicy year-by-year penalty tiers & partial prepayment math
            PrepaymentPolicy pol = new PrepaymentPolicy(); // 3 / 2 / 1 / 0.5 / 0
            if (pol.GetPenaltyPercentForMonth(12) != 3.0m || pol.GetPenaltyPercentForMonth(13) != 2.0m ||
                pol.GetPenaltyPercentForMonth(36) != 1.0m || pol.GetPenaltyPercentForMonth(48) != 0.5m ||
                pol.GetPenaltyPercentForMonth(49) != 0.0m)
                return 18;

            // 120M, 12%/yr (1%/mo), 24m Reducing Balance -> Month 12 closing balance = 60M, rem interest = 3.9M
            LoanResult r24 = LoanCalculator.Calculate(new LoanRequest
            {
                PrincipalVnd = 120000000m,
                MainRateInput = 12m,
                RateIsAnnual = true,
                TermInput = 24m,
                TermIsYears = false,
                Method = LoanMethod.ReducingBalance
            });
            System.Collections.Generic.List<EarlySettlementResult> ySum = LoanCalculator.CalculateYearlySettlementSummary(r24, pol);
            if (ySum.Count != 1 || ySum[0].LoanYear != 1 || Math.Round(ySum[0].PenaltyFee, 0) != 1800000m ||
                Math.Round(ySum[0].NetSavings, 0) != 2100000m)
                return 19;

            // Partial prepayment 30M at Month 12 (Year 1 -> 3% penalty = 900k)
            // Mode A (keep 12 remaining months): gross saved = 1.95M, net saved = 1.05M, next pay = 2.8M
            PartialPrepaymentResult ppA = LoanCalculator.CalculatePartialPrepayment(r24, 12, 30000000m, pol, false);
            if (!ppA.IsValid || Math.Round(ppA.PenaltyFee, 0) != 900000m ||
                Math.Round(ppA.NetSavings, 0) != 1050000m || Math.Round(ppA.NewNextMonthPayment, 0) != 2800000m)
                return 20;

            // Mode B (shorten term, keep 5M/mo principal -> 6 months left, saves 6 months, net saved = 1.95M)
            PartialPrepaymentResult ppB = LoanCalculator.CalculatePartialPrepayment(r24, 12, 30000000m, pol, true);
            if (!ppB.IsValid || ppB.MonthsShortened != 6 || Math.Round(ppB.NetSavings, 0) != 1950000m)
                return 21;

            // Test 13: Exact Vietnamese Lunar Calendar (UTC+7) anchor dates (Tet Nguyen Dan 2025..2028)
            LunarDateVi tet2025 = LunarCalendarVi.SolarToLunar(new DateTime(2025, 1, 29));
            LunarDateVi tet2026 = LunarCalendarVi.SolarToLunar(new DateTime(2026, 2, 17));
            LunarDateVi tet2027 = LunarCalendarVi.SolarToLunar(new DateTime(2027, 2, 6));
            LunarDateVi tet2028 = LunarCalendarVi.SolarToLunar(new DateTime(2028, 1, 26));
            if (tet2025.Day != 1 || tet2025.Month != 1 || tet2025.Year != 2025 ||
                tet2026.Day != 1 || tet2026.Month != 1 || tet2026.Year != 2026 ||
                tet2027.Day != 1 || tet2027.Month != 1 || tet2027.Year != 2027 ||
                tet2028.Day != 1 || tet2028.Month != 1 || tet2028.Year != 2028)
                return 22;

            // Test 14: Upcoming 12 Lunar First Days (all must be Day == 1)
            System.Collections.Generic.List<UpcomingLunarFirstItem> up12 =
                LunarCalendarVi.GetUpcomingLunarFirstDays(new DateTime(2026, 12, 26), 12, 16000000m);
            if (up12.Count != 12) return 23;
            for (int i = 0; i < up12.Count; i++)
                if (up12[i].LunarDate.Day != 1) return 24;

            // Test 15: Lunar Alarm Trigger logic & .ics export
            LunarAlarmDatabase ldb = new LunarAlarmDatabase
            {
                IsAlarmEnabled = true,
                AlertOnDay1 = true,
                RemindDaysBeforeDay1 = 1,
                AlarmHour = 8,
                AlarmMinute = 0
            };
            string alarmReason;
            // On Mung 1 Tet 2027 (2027-02-06) -> MUST trigger!
            if (!LunarAlarmStore.ShouldTriggerAlert(ldb, new DateTime(2027, 2, 6, 9, 0, 0), out alarmReason))
                return 25;
            // 1 day before Mung 1 Tet 2027 (2027-02-05) -> MUST trigger!
            if (!LunarAlarmStore.ShouldTriggerAlert(ldb, new DateTime(2027, 2, 5, 9, 0, 0), out alarmReason))
                return 26;
            // Mid-month (2027-02-20 = 15/1 AL) -> MUST NOT trigger!
            if (LunarAlarmStore.ShouldTriggerAlert(ldb, new DateTime(2027, 2, 20, 9, 0, 0), out alarmReason))
                return 27;

            string tmpIcs = Path.Combine(Path.GetTempPath(), "test_lunar_bvp.ics");
            LunarAlarmStore.ExportIcsCalendar(tmpIcs, ldb, up12, "Trinh Khanh");
            if (!File.Exists(tmpIcs) || !File.ReadAllText(tmpIcs).Contains("BEGIN:VALARM"))
                return 28;
            File.Delete(tmpIcs);

            return 0;
        }
    }
}
