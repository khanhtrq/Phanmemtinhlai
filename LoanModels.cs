using System;
using System.Collections.Generic;
using System.Globalization;

namespace TinhLaiSuatVay
{
    public enum LoanMethod
    {
        ReducingBalance = 0,  // Du no giam dan (Goc deu)
        EqualInstallment = 1, // Tra gop deu (Nien kim / EMI)
        FlatRate = 2          // Lai phang (Tren du no goc)
    }

    public enum InputField
    {
        Principal = 0,
        InterestRate = 1,
        Term = 2,
        PromoRate = 3,
        PromoMonths = 4,
        GraceMonths = 5
    }

    public class LoanRequest
    {
        public decimal PrincipalVnd { get; set; }
        public decimal MainRateInput { get; set; }     // Main rate (or Floating rate when Promo enabled)
        public bool RateIsAnnual { get; set; }
        public decimal TermInput { get; set; }
        public bool TermIsYears { get; set; }
        public LoanMethod Method { get; set; }

        // Banking extensions
        public bool UsePromoRate { get; set; }
        public decimal PromoRateInput { get; set; }    // Same unit as RateIsAnnual
        public int PromoMonths { get; set; }
        public int GraceMonths { get; set; }           // An han no goc (chi tra lai)
        public bool UseActual365 { get; set; }         // Chuan Thong tu 14/2017/TT-NHNN (Ngay thuc te / 365)
        public DateTime DisbursementDate { get; set; } // Ngay giai ngan

        public LoanRequest()
        {
            RateIsAnnual = true;
            DisbursementDate = DateTime.Today;
        }

        public LoanRequest Clone()
        {
            return (LoanRequest)MemberwiseClone();
        }
    }

    public class ScheduleRow
    {
        public int Month { get; set; }
        public DateTime DueDate { get; set; }
        public int DaysInPeriod { get; set; }
        public decimal AppliedAnnualRatePercent { get; set; }
        public bool IsPromoPeriod { get; set; }
        public bool IsGracePeriod { get; set; }
        public decimal OpeningBalance { get; set; }
        public decimal PrincipalPaid { get; set; }
        public decimal InterestPaid { get; set; }
        public decimal TotalPayment { get; set; }
        public decimal ClosingBalance { get; set; }

        public string MonthText { get { return "Kỳ " + Month; } }
        public string DueDateText { get { return DueDate.ToString("dd/MM/yyyy"); } }
        public string DaysText { get { return DaysInPeriod + " ngày"; } }
        public string RateText
        {
            get
            {
                string tag = IsGracePeriod ? " (ÂH)" : (IsPromoPeriod ? " (ƯĐ)" : "");
                return string.Format(CultureInfo.InvariantCulture, "{0:0.##}%{1}", AppliedAnnualRatePercent, tag);
            }
        }
        public string OpeningText { get { return LoanCalculator.FormatVnd(OpeningBalance); } }
        public string PrincipalText { get { return LoanCalculator.FormatVnd(PrincipalPaid); } }
        public string InterestText { get { return LoanCalculator.FormatVnd(InterestPaid); } }
        public string TotalText { get { return LoanCalculator.FormatVnd(TotalPayment); } }
        public string ClosingText { get { return LoanCalculator.FormatVnd(ClosingBalance); } }
    }

    public class LoanResult
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; }
        public LoanRequest Request { get; set; }

        public decimal PrincipalVnd { get; set; }
        public int TotalMonths { get; set; }
        public int EffectivePromoMonths { get; set; }
        public int EffectiveGraceMonths { get; set; }
        public decimal MainAnnualRatePercent { get; set; }
        public decimal PromoAnnualRatePercent { get; set; }

        public decimal FirstMonthPayment { get; set; }
        public decimal PostPromoPayment { get; set; }  // Payment right after promo ends (or after grace ends)
        public decimal LastMonthPayment { get; set; }
        public decimal MaxMonthlyPayment { get; set; } // Highest single monthly installment (for DTI underwriting)
        public decimal FixedMonthlyPrincipal { get; set; }
        public decimal TotalInterest { get; set; }
        public decimal TotalPayment { get; set; }
        public List<ScheduleRow> Schedule { get; set; }

        public LoanResult()
        {
            Schedule = new List<ScheduleRow>();
        }
    }

    public class EarlySettlementResult
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; }
        public int SettleAtMonth { get; set; }
        public DateTime SettleDate { get; set; }
        public decimal PenaltyRatePercent { get; set; }
        public decimal RemainingPrincipal { get; set; }
        public decimal PenaltyFee { get; set; }
        public decimal TotalPayoffNeeded { get; set; }
        public decimal InterestPaidSoFar { get; set; }
        public decimal PrincipalPaidSoFar { get; set; }
        public decimal FutureInterestAvoided { get; set; }
        public decimal NetSavings { get; set; }
    }

    public class SavedScenario
    {
        public string Name { get; set; }
        public DateTime SavedAt { get; set; }
        public LoanResult Result { get; set; }
    }

    public static class LoanCalculator
    {
        private static readonly CultureInfo ViCulture;

        static LoanCalculator()
        {
            ViCulture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            ViCulture.NumberFormat.NumberGroupSeparator = ".";
            ViCulture.NumberFormat.NumberDecimalSeparator = ",";
        }

        public static string FormatVnd(decimal amount)
        {
            decimal rounded = Math.Round(amount, 0, MidpointRounding.AwayFromZero);
            return rounded.ToString("#,##0", ViCulture);
        }

        public static string FormatVndWithUnit(decimal amount)
        {
            return FormatVnd(amount) + " đ";
        }

        public static string FormatPercent(decimal pct)
        {
            return Math.Round(pct, 2, MidpointRounding.AwayFromZero).ToString("0.##", CultureInfo.InvariantCulture) + "%";
        }

        public static string GetMethodName(LoanMethod method)
        {
            if (method == LoanMethod.ReducingBalance) return "Dư nợ giảm dần (Gốc đều)";
            if (method == LoanMethod.EqualInstallment) return "Trả góp đều hàng tháng (EMI)";
            return "Lãi phẳng (Tính trên dư nợ gốc)";
        }

        public static string FormatDecimalInput(string raw, bool groupIntegerPart)
        {
            if (string.IsNullOrEmpty(raw))
                return "0";

            int dotIdx = raw.IndexOf('.');
            string intPart = dotIdx >= 0 ? raw.Substring(0, dotIdx) : raw;
            string fracPart = dotIdx >= 0 ? raw.Substring(dotIdx + 1) : null;

            if (string.IsNullOrEmpty(intPart))
                intPart = "0";

            if (groupIntegerPart)
            {
                decimal intVal;
                if (decimal.TryParse(intPart, NumberStyles.Integer, CultureInfo.InvariantCulture, out intVal))
                {
                    intPart = intVal.ToString("#,##0", ViCulture);
                }
            }

            if (fracPart != null)
                return intPart + "." + fracPart;
            return intPart;
        }

        public static LoanResult Calculate(LoanRequest req)
        {
            LoanResult res = new LoanResult();
            res.Request = req.Clone();

            if (req.PrincipalVnd <= 0)
            {
                res.IsValid = false;
                res.ErrorMessage = "Nhập số tiền vay > 0";
                return res;
            }

            int months = req.TermIsYears
                ? (int)Math.Round(req.TermInput * 12m, 0, MidpointRounding.AwayFromZero)
                : (int)Math.Round(req.TermInput, 0, MidpointRounding.AwayFromZero);

            if (months <= 0)
            {
                res.IsValid = false;
                res.ErrorMessage = "Nhập thời gian vay > 0";
                return res;
            }

            if (months > 600)
            {
                res.IsValid = false;
                res.ErrorMessage = "Thời gian tối đa 600 tháng (50 năm)";
                return res;
            }

            if (req.MainRateInput < 0 || req.MainRateInput > 1000 ||
                (req.UsePromoRate && (req.PromoRateInput < 0 || req.PromoRateInput > 1000)))
            {
                res.IsValid = false;
                res.ErrorMessage = "Lãi suất không hợp lệ";
                return res;
            }

            int graceMonths = Math.Max(0, req.GraceMonths);
            if (graceMonths >= months)
            {
                res.IsValid = false;
                res.ErrorMessage = "Thời gian ân hạn gốc phải nhỏ hơn kỳ hạn vay";
                return res;
            }

            int promoMonths = req.UsePromoRate ? Math.Max(0, Math.Min(req.PromoMonths, months)) : 0;

            decimal mainAnnualPct = req.RateIsAnnual ? req.MainRateInput : (req.MainRateInput * 12m);
            decimal promoAnnualPct = req.UsePromoRate
                ? (req.RateIsAnnual ? req.PromoRateInput : (req.PromoRateInput * 12m))
                : mainAnnualPct;

            res.IsValid = true;
            res.PrincipalVnd = req.PrincipalVnd;
            res.TotalMonths = months;
            res.EffectivePromoMonths = promoMonths;
            res.EffectiveGraceMonths = graceMonths;
            res.MainAnnualRatePercent = mainAnnualPct;
            res.PromoAnnualRatePercent = promoAnnualPct;

            int amortMonths = months - graceMonths;
            res.FixedMonthlyPrincipal = req.PrincipalVnd / amortMonths;

            DateTime startDate = req.DisbursementDate == DateTime.MinValue ? DateTime.Today : req.DisbursementDate.Date;
            decimal balance = req.PrincipalVnd;
            decimal totalInterest = 0m;
            decimal maxPayment = 0m;
            decimal currentEmi = 0m;

            for (int m = 1; m <= months; m++)
            {
                DateTime prevDate = startDate.AddMonths(m - 1);
                DateTime dueDate = startDate.AddMonths(m);
                int days = (dueDate - prevDate).Days;

                bool isPromo = (promoMonths > 0 && m <= promoMonths);
                bool isGrace = (graceMonths > 0 && m <= graceMonths);
                decimal annualPct = isPromo ? promoAnnualPct : mainAnnualPct;
                decimal monthlyRate = annualPct / 100m / 12m;
                decimal periodRateFactor = req.UseActual365
                    ? (annualPct / 100m * days / 365m)
                    : monthlyRate;

                decimal opening = balance;
                decimal principalPaid = 0m;
                decimal interestPaid = 0m;
                decimal totalPaid = 0m;

                if (isGrace)
                {
                    principalPaid = 0m;
                    interestPaid = (req.Method == LoanMethod.FlatRate)
                        ? (req.PrincipalVnd * periodRateFactor)
                        : (opening * periodRateFactor);
                    totalPaid = interestPaid;
                }
                else if (req.Method == LoanMethod.ReducingBalance)
                {
                    principalPaid = (m == months) ? opening : (req.PrincipalVnd / amortMonths);
                    interestPaid = opening * periodRateFactor;
                    totalPaid = principalPaid + interestPaid;
                }
                else if (req.Method == LoanMethod.EqualInstallment)
                {
                    // Recompute EMI at first amortization month AND when rate transitions from promo -> floating
                    bool needRecalcEmi = (m == graceMonths + 1) || (promoMonths > graceMonths && m == promoMonths + 1);
                    if (needRecalcEmi)
                    {
                        int remMonths = months - m + 1;
                        currentEmi = ComputeEmi(opening, monthlyRate, remMonths);
                    }

                    interestPaid = opening * periodRateFactor;
                    if (m == months)
                    {
                        principalPaid = opening;
                        totalPaid = principalPaid + interestPaid;
                    }
                    else
                    {
                        principalPaid = currentEmi - interestPaid;
                        if (principalPaid < 0m) principalPaid = 0m;
                        if (principalPaid > opening) principalPaid = opening;
                        totalPaid = principalPaid + interestPaid;
                    }
                }
                else // FlatRate
                {
                    principalPaid = (m == months) ? opening : (req.PrincipalVnd / amortMonths);
                    interestPaid = req.PrincipalVnd * periodRateFactor;
                    totalPaid = principalPaid + interestPaid;
                }

                decimal closing = opening - principalPaid;
                if (closing < 0.01m) closing = 0m;

                totalInterest += interestPaid;
                if (totalPaid > maxPayment) maxPayment = totalPaid;
                balance = closing;

                res.Schedule.Add(new ScheduleRow
                {
                    Month = m,
                    DueDate = dueDate,
                    DaysInPeriod = days,
                    AppliedAnnualRatePercent = annualPct,
                    IsPromoPeriod = isPromo,
                    IsGracePeriod = isGrace,
                    OpeningBalance = opening,
                    PrincipalPaid = principalPaid,
                    InterestPaid = interestPaid,
                    TotalPayment = totalPaid,
                    ClosingBalance = closing
                });
            }

            res.FirstMonthPayment = res.Schedule[0].TotalPayment;
            res.LastMonthPayment = res.Schedule[res.Schedule.Count - 1].TotalPayment;
            res.MaxMonthlyPayment = maxPayment;
            res.TotalInterest = totalInterest;
            res.TotalPayment = req.PrincipalVnd + totalInterest;

            // Identify post-promo or post-grace milestone payment for quick display
            if (promoMonths > 0 && promoMonths < months)
            {
                res.PostPromoPayment = res.Schedule[promoMonths].TotalPayment;
            }
            else if (graceMonths > 0 && graceMonths < months)
            {
                res.PostPromoPayment = res.Schedule[graceMonths].TotalPayment;
            }
            else
            {
                res.PostPromoPayment = res.FirstMonthPayment;
            }

            return res;
        }

        public static decimal ComputeEmi(decimal principal, decimal monthlyRate, int months)
        {
            if (months <= 0) return 0m;
            if (monthlyRate <= 0m) return principal / months;
            double r = (double)monthlyRate;
            double factor = Math.Pow(1.0 + r, months);
            double emi = (double)principal * (r * factor) / (factor - 1.0);
            return (decimal)emi;
        }

        // Reverse calculator: Max affordable loan principal given max monthly payment
        public static decimal CalculateMaxLoanPrincipal(
            decimal affordableMonthlyVnd,
            decimal rateInput,
            bool rateIsAnnual,
            int totalMonths,
            LoanMethod method)
        {
            if (affordableMonthlyVnd <= 0m || totalMonths <= 0 || rateInput < 0m)
                return 0m;

            decimal monthlyRate = rateIsAnnual ? (rateInput / 100m / 12m) : (rateInput / 100m);

            if (monthlyRate == 0m)
                return affordableMonthlyVnd * totalMonths;

            if (method == LoanMethod.EqualInstallment)
            {
                double r = (double)monthlyRate;
                double factor = Math.Pow(1.0 + r, totalMonths);
                double p = (double)affordableMonthlyVnd * (factor - 1.0) / (r * factor);
                return (decimal)p;
            }
            else
            {
                // Both ReducingBalance (peak = Month 1 = P/n + P*r) and FlatRate (every month = P/n + P*r)
                decimal denom = (1m / totalMonths) + monthlyRate;
                return affordableMonthlyVnd / denom;
            }
        }

        // Early settlement simulator at end of month `settleAtMonth`
        public static EarlySettlementResult CalculateEarlySettlement(
            LoanResult loan,
            int settleAtMonth,
            decimal penaltyRatePercent)
        {
            EarlySettlementResult es = new EarlySettlementResult();
            if (loan == null || !loan.IsValid || loan.Schedule.Count == 0)
            {
                es.IsValid = false;
                es.ErrorMessage = "Chưa có phương án vay hợp lệ";
                return es;
            }

            if (settleAtMonth < 1 || settleAtMonth >= loan.TotalMonths)
            {
                es.IsValid = false;
                es.ErrorMessage = string.Format("Chọn tháng tất toán từ 1 đến {0}", loan.TotalMonths - 1);
                return es;
            }

            if (penaltyRatePercent < 0m || penaltyRatePercent > 50m)
            {
                es.IsValid = false;
                es.ErrorMessage = "Phí phạt tất toán không hợp lệ (0% - 50%)";
                return es;
            }

            decimal paidPrincipal = 0m;
            decimal paidInterest = 0m;
            decimal futureInterest = 0m;

            for (int i = 0; i < loan.Schedule.Count; i++)
            {
                ScheduleRow row = loan.Schedule[i];
                if (row.Month <= settleAtMonth)
                {
                    paidPrincipal += row.PrincipalPaid;
                    paidInterest += row.InterestPaid;
                }
                else
                {
                    futureInterest += row.InterestPaid;
                }
            }

            ScheduleRow settleRow = loan.Schedule[settleAtMonth - 1];
            decimal remPrincipal = settleRow.ClosingBalance;
            decimal penalty = remPrincipal * (penaltyRatePercent / 100m);

            es.IsValid = true;
            es.SettleAtMonth = settleAtMonth;
            es.SettleDate = settleRow.DueDate;
            es.PenaltyRatePercent = penaltyRatePercent;
            es.RemainingPrincipal = remPrincipal;
            es.PenaltyFee = penalty;
            es.TotalPayoffNeeded = remPrincipal + penalty;
            es.PrincipalPaidSoFar = paidPrincipal;
            es.InterestPaidSoFar = paidInterest;
            es.FutureInterestAvoided = futureInterest;
            es.NetSavings = futureInterest - penalty;
            return es;
        }
    }
}
