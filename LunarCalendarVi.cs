using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml.Serialization;

namespace TinhLaiSuatVay
{
    public struct LunarDateVi
    {
        public int Day;
        public int Month;
        public int Year;
        public bool IsLeapMonth;

        public string ShortText
        {
            get
            {
                return string.Format("{0:00}/{1:00}{2} ÂL", Day, Month, IsLeapMonth ? "N" : "");
            }
        }

        public string FullText
        {
            get
            {
                string dayPart = Day <= 10 ? ("Mùng " + Day) : ("Ngày " + Day);
                string leap = IsLeapMonth ? " (nhuận)" : "";
                return string.Format("{0} tháng {1}{2} năm {3} ÂL", dayPart, Month, leap, Year);
            }
        }

        public string MonthKey
        {
            get { return string.Format("{0:0000}-{1:00}{2}", Year, Month, IsLeapMonth ? "L" : ""); }
        }
    }

    public class UpcomingLunarFirstItem
    {
        public int Index { get; set; }
        public DateTime SolarDate { get; set; }
        public LunarDateVi LunarDate { get; set; }
        public int DaysRemaining { get; set; }
        public string Note { get; set; }
        public decimal TotalAmountDueVnd { get; set; }

        public string LunarLabel { get { return LunarDate.FullText; } }
        public string SolarText { get { return SolarDate.ToString("dd/MM/yyyy"); } }
        public string WeekdayText { get { return LunarCalendarVi.GetVietnameseWeekday(SolarDate.DayOfWeek); } }
        public string CountdownText
        {
            get
            {
                if (DaysRemaining == 0) return "HÔM NAY (Mùng 1)!";
                if (DaysRemaining == 1) return "Ngày mai";
                return "Còn " + DaysRemaining + " ngày";
            }
        }
        public string AmountDueText
        {
            get { return TotalAmountDueVnd > 0m ? LoanCalculator.FormatVndWithUnit(TotalAmountDueVnd) : "—"; }
        }
    }

    /// <summary>
    /// Exact Vietnamese Lunar Calendar converter (UTC+7 Hanoi time, Ho Ngoc Duc / Jean Meeus astronomical algorithm).
    /// Valid for years 1900..2100.
    /// </summary>
    public static class LunarCalendarVi
    {
        private const double Pi = Math.PI;
        private const double TimeZoneVietnam = 7.0;

        public static int JdFromDate(int dd, int mm, int yy)
        {
            int a = (14 - mm) / 12;
            int y = yy + 4800 - a;
            int m = mm + 12 * a - 3;
            int jd = dd + (153 * m + 2) / 5 + 365 * y + y / 4 - y / 100 + y / 400 - 32045;
            if (jd < 2299161)
                jd = dd + (153 * m + 2) / 5 + 365 * y + y / 4 - 32083;
            return jd;
        }

        public static DateTime JdToDate(int jd)
        {
            int a, b, c;
            if (jd > 2299160)
            {
                a = jd + 32044;
                b = (4 * a + 3) / 146097;
                c = a - (b * 146097) / 4;
            }
            else
            {
                b = 0;
                c = jd + 32082;
            }
            int d = (4 * c + 3) / 1461;
            int e = c - (1461 * d) / 4;
            int m = (5 * e + 2) / 153;
            int day = e - (153 * m + 2) / 5 + 1;
            int month = m + 3 - 12 * (m / 10);
            int year = b * 100 + d - 4800 + m / 10;
            return new DateTime(year, month, day);
        }

        private static double NewMoon(int k)
        {
            double T = k / 1236.85;
            double T2 = T * T;
            double T3 = T2 * T;
            double dr = Pi / 180.0;
            double Jd1 = 2415020.75933 + 29.53058868 * k + 0.0001178 * T2 - 0.000000155 * T3;
            Jd1 = Jd1 + 0.00033 * Math.Sin((166.56 + 132.87 * T - 0.009173 * T2) * dr);
            double M = 359.2242 + 29.10535608 * k - 0.0000333 * T2 - 0.00000347 * T3;
            double Mpr = 306.0253 + 385.81691806 * k + 0.0107306 * T2 + 0.00001236 * T3;
            double F = 21.2964 + 390.67050646 * k - 0.0016528 * T2 - 0.00000239 * T3;
            double C1 = (0.1734 - 0.000393 * T) * Math.Sin(M * dr) + 0.0021 * Math.Sin(2 * dr * M);
            C1 = C1 - 0.4068 * Math.Sin(Mpr * dr) + 0.0161 * Math.Sin(dr * 2 * Mpr);
            C1 = C1 - 0.0004 * Math.Sin(dr * 3 * Mpr);
            C1 = C1 + 0.0104 * Math.Sin(dr * 2 * F) - 0.0051 * Math.Sin(dr * (M + Mpr));
            C1 = C1 - 0.0074 * Math.Sin(dr * (M - Mpr)) + 0.0004 * Math.Sin(dr * (2 * F + M));
            C1 = C1 - 0.0004 * Math.Sin(dr * (2 * F - M)) - 0.0006 * Math.Sin(dr * (2 * F + Mpr));
            C1 = C1 + 0.0010 * Math.Sin(dr * (2 * F - Mpr)) + 0.0005 * Math.Sin(dr * (2 * Mpr + M));
            double deltat;
            if (T < -11)
                deltat = 0.001 + 0.000839 * T + 0.0002261 * T2 - 0.00000845 * T3 - 0.000000081 * T * T3;
            else
                deltat = -0.000278 + 0.000265 * T + 0.000262 * T2;
            return Jd1 + C1 - deltat;
        }

        private static int GetNewMoonDay(int k, double timeZone)
        {
            return (int)Math.Floor(NewMoon(k) + 0.5 + timeZone / 24.0);
        }

        private static double SunLongitude(double jdn)
        {
            double T = (jdn - 2451545.0) / 36525.0;
            double T2 = T * T;
            double dr = Pi / 180.0;
            double M = 357.52910 + 35999.05030 * T - 0.0001559 * T2 - 0.00000048 * T * T2;
            double L0 = 280.46645 + 36000.76983 * T + 0.0003032 * T2;
            double DL = (1.914600 - 0.004817 * T - 0.000014 * T2) * Math.Sin(dr * M);
            DL = DL + (0.019993 - 0.000101 * T) * Math.Sin(dr * 2 * M) + 0.000290 * Math.Sin(dr * 3 * M);
            double L = (L0 + DL) * dr;
            L = L - Pi * 2.0 * Math.Floor(L / (Pi * 2.0));
            return L;
        }

        private static int GetSunLongitudeSector(int dayNumber, double timeZone)
        {
            return (int)Math.Floor(SunLongitude(dayNumber - 0.5 - timeZone / 24.0) / Pi * 6.0);
        }

        private static int GetLunarMonth11(int yy, double timeZone)
        {
            int off = JdFromDate(31, 12, yy) - 2415021;
            int k = (int)Math.Floor(off / 29.530588853);
            int nm = GetNewMoonDay(k, timeZone);
            int sunLong = GetSunLongitudeSector(nm, timeZone);
            if (sunLong >= 9)
                nm = GetNewMoonDay(k - 1, timeZone);
            return nm;
        }

        private static int GetLeapMonthOffset(int a11, double timeZone)
        {
            int k = (int)Math.Floor((a11 - 2415021.076998695) / 29.530588853 + 0.5);
            int last = 0;
            int i = 1;
            int arc = GetSunLongitudeSector(GetNewMoonDay(k + i, timeZone), timeZone);
            do
            {
                last = arc;
                i++;
                arc = GetSunLongitudeSector(GetNewMoonDay(k + i, timeZone), timeZone);
            } while (arc != last && i < 14);
            return i - 1;
        }

        public static LunarDateVi SolarToLunar(DateTime solar)
        {
            int dayNumber = JdFromDate(solar.Day, solar.Month, solar.Year);
            int k = (int)Math.Floor((dayNumber - 2415021.076998695) / 29.530588853);
            int monthStart = GetNewMoonDay(k + 1, TimeZoneVietnam);
            if (monthStart > dayNumber)
                monthStart = GetNewMoonDay(k, TimeZoneVietnam);

            int a11 = GetLunarMonth11(solar.Year, TimeZoneVietnam);
            int b11 = a11;
            int lunarYear;
            if (a11 >= monthStart)
            {
                lunarYear = solar.Year;
                a11 = GetLunarMonth11(solar.Year - 1, TimeZoneVietnam);
            }
            else
            {
                lunarYear = solar.Year + 1;
                b11 = GetLunarMonth11(solar.Year + 1, TimeZoneVietnam);
            }

            int lunarDay = dayNumber - monthStart + 1;
            int diff = (int)Math.Floor((monthStart - a11) / 29.0);
            bool lunarLeap = false;
            int lunarMonth = diff + 11;
            if (b11 - a11 > 365)
            {
                int leapMonthDiff = GetLeapMonthOffset(a11, TimeZoneVietnam);
                if (diff >= leapMonthDiff)
                {
                    lunarMonth = diff + 10;
                    if (diff == leapMonthDiff)
                        lunarLeap = true;
                }
            }
            if (lunarMonth > 12)
                lunarMonth -= 12;
            if (lunarMonth >= 11 && diff < 4)
                lunarYear -= 1;

            return new LunarDateVi
            {
                Day = lunarDay,
                Month = lunarMonth,
                Year = lunarYear,
                IsLeapMonth = lunarLeap
            };
        }

        public static List<UpcomingLunarFirstItem> GetUpcomingLunarFirstDays(DateTime fromDate, int count, decimal totalMonthlyDueVnd)
        {
            List<UpcomingLunarFirstItem> list = new List<UpcomingLunarFirstItem>();
            DateTime start = fromDate.Date;
            int startJd = JdFromDate(start.Day, start.Month, start.Year);
            int k = (int)Math.Floor((startJd - 2415021.076998695) / 29.530588853);

            int found = 0;
            for (int step = 0; step < 30 && found < count; step++)
            {
                int nmJd = GetNewMoonDay(k + step, TimeZoneVietnam);
                if (nmJd < startJd) continue;
                DateTime solar = JdToDate(nmJd);
                LunarDateVi lunar = SolarToLunar(solar);
                string note = "";
                if (lunar.Month == 1 && !lunar.IsLeapMonth) note = "Tết Nguyên Đán (Mùng 1 Tết)";
                else if (lunar.IsLeapMonth) note = "Tháng nhuận Âm lịch";
                else if (lunar.Month == 12) note = "Đầu tháng Chạp (cuối năm ÂL)";

                found++;
                list.Add(new UpcomingLunarFirstItem
                {
                    Index = found,
                    SolarDate = solar,
                    LunarDate = lunar,
                    DaysRemaining = (solar - start).Days,
                    Note = note,
                    TotalAmountDueVnd = totalMonthlyDueVnd
                });
            }
            return list;
        }

        public static int DaysUntilNextLunarFirst(DateTime today, out DateTime nextSolarFirst, out LunarDateVi nextLunarFirst)
        {
            List<UpcomingLunarFirstItem> next = GetUpcomingLunarFirstDays(today, 1, 0m);
            if (next.Count > 0)
            {
                nextSolarFirst = next[0].SolarDate;
                nextLunarFirst = next[0].LunarDate;
                return next[0].DaysRemaining;
            }
            nextSolarFirst = today;
            nextLunarFirst = SolarToLunar(today);
            return 0;
        }

        public static string GetVietnameseWeekday(DayOfWeek dow)
        {
            switch (dow)
            {
                case DayOfWeek.Sunday: return "Chủ Nhật";
                case DayOfWeek.Monday: return "Thứ Hai";
                case DayOfWeek.Tuesday: return "Thứ Ba";
                case DayOfWeek.Wednesday: return "Thứ Tư";
                case DayOfWeek.Thursday: return "Thứ Năm";
                case DayOfWeek.Friday: return "Thứ Sáu";
                case DayOfWeek.Saturday: return "Thứ Bảy";
                default: return "";
            }
        }
    }

    public class RepaymentReminderItem
    {
        public string Id { get; set; }
        public string OwnerUsername { get; set; }
        public string CustomerName { get; set; }
        public string Phone { get; set; }
        public decimal MonthlyAmountVnd { get; set; }
        public string Note { get; set; }
        public bool IsEnabled { get; set; }
        public string LastRemindedLunarMonthKey { get; set; }

        public RepaymentReminderItem()
        {
            Id = Guid.NewGuid().ToString("N");
            IsEnabled = true;
        }

        [XmlIgnore]
        public string AmountText { get { return LoanCalculator.FormatVndWithUnit(MonthlyAmountVnd); } }

        [XmlIgnore]
        public string StatusText
        {
            get
            {
                if (!IsEnabled) return "Tạm tắt";
                string curKey = LunarCalendarVi.SolarToLunar(DateTime.Today).MonthKey;
                return string.Equals(LastRemindedLunarMonthKey, curKey, StringComparison.OrdinalIgnoreCase)
                    ? "Đã nhắc tháng này"
                    : "Chờ báo động";
            }
        }
    }

    [XmlRoot("LunarRepaymentAlarmConfig")]
    public class LunarAlarmDatabase
    {
        public bool IsAlarmEnabled { get; set; }
        public bool AlertOnDay1 { get; set; }
        public bool AlertOnDay2 { get; set; }
        public bool AlertOnDay3 { get; set; }
        public int RemindDaysBeforeDay1 { get; set; }   // 0, 1, 2, 3 ngay truoc Mung 1 AL
        public int AlarmHour { get; set; }              // 0..23
        public int AlarmMinute { get; set; }            // 0..59
        public bool PlaySound { get; set; }
        public string LastDismissedSolarDate { get; set; } // yyyy-MM-dd
        public List<RepaymentReminderItem> Reminders { get; set; }

        public LunarAlarmDatabase()
        {
            IsAlarmEnabled = true;
            AlertOnDay1 = true;
            AlertOnDay2 = false;
            AlertOnDay3 = false;
            RemindDaysBeforeDay1 = 1;
            AlarmHour = 8;
            AlarmMinute = 0;
            PlaySound = true;
            Reminders = new List<RepaymentReminderItem>();
        }
    }

    public static class LunarAlarmStore
    {
        public static string GetDataFilePath()
        {
            try { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lunar_alerts.xml"); }
            catch { return Path.Combine(Path.GetTempPath(), "TinhLaiSuatVay_lunar_alerts.xml"); }
        }

        public static LunarAlarmDatabase Load()
        {
            return LoadFrom(GetDataFilePath());
        }

        public static LunarAlarmDatabase LoadFrom(string path)
        {
            try
            {
                if (!File.Exists(path)) return new LunarAlarmDatabase();
                XmlSerializer ser = new XmlSerializer(typeof(LunarAlarmDatabase));
                using (FileStream fs = File.OpenRead(path))
                {
                    LunarAlarmDatabase db = ser.Deserialize(fs) as LunarAlarmDatabase;
                    if (db == null) return new LunarAlarmDatabase();
                    if (db.Reminders == null) db.Reminders = new List<RepaymentReminderItem>();
                    return db;
                }
            }
            catch
            {
                return new LunarAlarmDatabase();
            }
        }

        public static bool Save(LunarAlarmDatabase db)
        {
            return SaveTo(db, GetDataFilePath());
        }

        public static bool SaveTo(LunarAlarmDatabase db, string path)
        {
            try
            {
                XmlSerializer ser = new XmlSerializer(typeof(LunarAlarmDatabase));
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

        /// <summary>
        /// Evaluates whether the given date/time triggers an early-lunar-month repayment alarm.
        /// </summary>
        public static bool ShouldTriggerAlert(LunarAlarmDatabase db, DateTime now, out string reason)
        {
            reason = "";
            if (db == null || !db.IsAlarmEnabled) return false;

            LunarDateVi todayLunar = LunarCalendarVi.SolarToLunar(now.Date);
            if (db.AlertOnDay1 && todayLunar.Day == 1)
            {
                reason = "HÔM NAY LÀ " + todayLunar.FullText.ToUpper() + " — ĐẾN KỲ BÁO ĐỘNG TRẢ NỢ ĐẦU THÁNG ÂM LỊCH!";
                return true;
            }
            if (db.AlertOnDay2 && todayLunar.Day == 2)
            {
                reason = "HÔM NAY LÀ " + todayLunar.FullText.ToUpper() + " — NHẮC TRẢ NỢ ĐẦU THÁNG ÂM LỊCH!";
                return true;
            }
            if (db.AlertOnDay3 && todayLunar.Day == 3)
            {
                reason = "HÔM NAY LÀ " + todayLunar.FullText.ToUpper() + " — NHẮC TRẢ NỢ ĐẦU THÁNG ÂM LỊCH!";
                return true;
            }

            if (db.RemindDaysBeforeDay1 > 0)
            {
                DateTime nextSolar;
                LunarDateVi nextLunar;
                int daysLeft = LunarCalendarVi.DaysUntilNextLunarFirst(now.Date, out nextSolar, out nextLunar);
                if (daysLeft > 0 && daysLeft <= db.RemindDaysBeforeDay1)
                {
                    reason = string.Format(
                        "SẮP TỚI {0} (CÒN {1} NGÀY — NGÀY {2:dd/MM/yyyy}) — CHUẨN BỊ NHẮC TRẢ NỢ!",
                        nextLunar.FullText.ToUpper(), daysLeft, nextSolar);
                    return true;
                }
            }

            return false;
        }

        public static bool IsDueNowForPopup(LunarAlarmDatabase db, DateTime now, out string reason)
        {
            if (!ShouldTriggerAlert(db, now, out reason))
                return false;

            string todayStr = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (string.Equals(db.LastDismissedSolarDate, todayStr, StringComparison.OrdinalIgnoreCase))
                return false;

            TimeSpan targetTime = new TimeSpan(Math.Max(0, Math.Min(23, db.AlarmHour)), Math.Max(0, Math.Min(59, db.AlarmMinute)), 0);
            return now.TimeOfDay >= targetTime;
        }

        public static void ExportIcsCalendar(string filePath, LunarAlarmDatabase db, List<UpcomingLunarFirstItem> upcoming, string officerInfo)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("BEGIN:VCALENDAR");
            sb.AppendLine("VERSION:2.0");
            sb.AppendLine("PRODID:-//Trinh Khanh//May Tinh Lai Suat Vay//VI");
            sb.AppendLine("CALSCALE:GREGORIAN");

            int hour = Math.Max(0, Math.Min(23, db != null ? db.AlarmHour : 8));
            int minute = Math.Max(0, Math.Min(59, db != null ? db.AlarmMinute : 0));

            foreach (UpcomingLunarFirstItem item in upcoming)
            {
                DateTime startDt = new DateTime(item.SolarDate.Year, item.SolarDate.Month, item.SolarDate.Day, hour, minute, 0);
                DateTime endDt = startDt.AddMinutes(30);
                string desc = "Nhac tra no dau thang Am lich (" + item.LunarLabel + ").";
                if (item.TotalAmountDueVnd > 0m)
                    desc += " Tong so tien du kien: " + LoanCalculator.FormatVndWithUnit(item.TotalAmountDueVnd) + ".";
                if (!string.IsNullOrWhiteSpace(officerInfo))
                    desc += " " + officerInfo;

                sb.AppendLine("BEGIN:VEVENT");
                sb.AppendLine("UID:lunar-repay-" + item.SolarDate.ToString("yyyyMMdd") + "@trinhkhanh.local");
                sb.AppendLine("DTSTAMP:" + DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture));
                sb.AppendLine("DTSTART:" + startDt.ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture));
                sb.AppendLine("DTEND:" + endDt.ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture));
                sb.AppendLine("SUMMARY:Bao dong tra no dau thang Am lich - " + item.LunarDate.ShortText);
                sb.AppendLine("DESCRIPTION:" + desc);
                sb.AppendLine("BEGIN:VALARM");
                sb.AppendLine("TRIGGER:-PT15M");
                sb.AppendLine("ACTION:DISPLAY");
                sb.AppendLine("DESCRIPTION:Den han tra no dau thang Am lich (" + item.LunarDate.ShortText + ")");
                sb.AppendLine("END:VALARM");
                sb.AppendLine("END:VEVENT");
            }

            sb.AppendLine("END:VCALENDAR");
            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(false));
        }
    }
}
