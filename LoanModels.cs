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

    public class PrepaymentPolicy
    {
        public decimal Year1Percent { get; set; }     // Thang 1 - 12
        public decimal Year2Percent { get; set; }     // Thang 13 - 24
        public decimal Year3Percent { get; set; }     // Thang 25 - 36
        public decimal Year4Percent { get; set; }     // Thang 37 - 48
        public decimal Year5PlusPercent { get; set; } // Tu thang 49 tro di
        public decimal MinPenaltyFeeVnd { get; set; } // Phi phat toi thieu (neu co, VD 0 hoac 500.000d)

        public PrepaymentPolicy()
        {
            Year1Percent = 3.0m;
            Year2Percent = 2.0m;
            Year3Percent = 1.0m;
            Year4Percent = 0.5m;
            Year5PlusPercent = 0.0m;
            MinPenaltyFeeVnd = 0m;
        }

        public static int GetLoanYear(int month)
        {
            if (month <= 1) return 1;
            return ((month - 1) / 12) + 1;
        }

        public decimal GetPenaltyPercentForYear(int year)
        {
            if (year <= 1) return Year1Percent;
            if (year == 2) return Year2Percent;
            if (year == 3) return Year3Percent;
            if (year == 4) return Year4Percent;
            return Year5PlusPercent;
        }

        public decimal GetPenaltyPercentForMonth(int month)
        {
            return GetPenaltyPercentForYear(GetLoanYear(month));
        }

        public decimal CalculatePenaltyFee(decimal prepaidPrincipalVnd, int month)
        {
            decimal pct = GetPenaltyPercentForMonth(month);
            if (pct <= 0m || prepaidPrincipalVnd <= 0m) return 0m;
            decimal fee = prepaidPrincipalVnd * (pct / 100m);
            if (MinPenaltyFeeVnd > 0m && fee < MinPenaltyFeeVnd)
                return MinPenaltyFeeVnd;
            return fee;
        }

        public string BuildSummaryLine()
        {
            return string.Format(
                "Năm 1: {0} | Năm 2: {1} | Năm 3: {2} | Năm 4: {3} | Từ năm 5: {4}",
                LoanCalculator.FormatPercent(Year1Percent),
                LoanCalculator.FormatPercent(Year2Percent),
                LoanCalculator.FormatPercent(Year3Percent),
                LoanCalculator.FormatPercent(Year4Percent),
                LoanCalculator.FormatPercent(Year5PlusPercent));
        }
    }

    public class EarlySettlementResult
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; }
        public int LoanYear { get; set; }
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

        public string YearLabel { get { return "Năm " + LoanYear + " (Kỳ " + SettleAtMonth + ")"; } }
        public string DateText { get { return SettleDate.ToString("dd/MM/yyyy"); } }
        public string PenaltyRateText { get { return LoanCalculator.FormatPercent(PenaltyRatePercent); } }
        public string RemainingText { get { return LoanCalculator.FormatVnd(RemainingPrincipal); } }
        public string PenaltyFeeText { get { return LoanCalculator.FormatVnd(PenaltyFee); } }
        public string TotalPayoffText { get { return LoanCalculator.FormatVnd(TotalPayoffNeeded); } }
        public string AvoidedInterestText { get { return LoanCalculator.FormatVnd(FutureInterestAvoided); } }
        public string NetSavingsText
        {
            get
            {
                if (NetSavings >= 0m) return "+" + LoanCalculator.FormatVnd(NetSavings);
                return LoanCalculator.FormatVnd(NetSavings);
            }
        }
    }

    public class PartialPrepaymentResult
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; }
        public bool IsFullSettlement { get; set; }
        public int PrepayAtMonth { get; set; }
        public int LoanYear { get; set; }
        public decimal PrepayAmountVnd { get; set; }
        public decimal PenaltyRatePercent { get; set; }
        public decimal PenaltyFee { get; set; }
        public decimal TotalCashOutNeeded { get; set; }
        public decimal OldRemainingBalance { get; set; }
        public decimal NewRemainingBalance { get; set; }
        public decimal OldNextMonthPayment { get; set; }
        public decimal NewNextMonthPayment { get; set; }
        public int OldTotalMonths { get; set; }
        public int NewTotalMonths { get; set; }
        public int MonthsShortened { get; set; }
        public decimal GrossInterestSaved { get; set; }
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
            decimal penaltyRatePercent,
            decimal minPenaltyFeeVnd)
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
            decimal penalty = 0m;
            if (penaltyRatePercent > 0m && remPrincipal > 0m)
            {
                penalty = remPrincipal * (penaltyRatePercent / 100m);
                if (minPenaltyFeeVnd > 0m && penalty < minPenaltyFeeVnd)
                    penalty = minPenaltyFeeVnd;
            }

            es.IsValid = true;
            es.LoanYear = PrepaymentPolicy.GetLoanYear(settleAtMonth);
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

        public static EarlySettlementResult CalculateEarlySettlement(
            LoanResult loan,
            int settleAtMonth,
            decimal penaltyRatePercent)
        {
            return CalculateEarlySettlement(loan, settleAtMonth, penaltyRatePercent, 0m);
        }

        public static EarlySettlementResult CalculateEarlySettlement(
            LoanResult loan,
            int settleAtMonth,
            PrepaymentPolicy policy)
        {
            PrepaymentPolicy p = policy ?? new PrepaymentPolicy();
            decimal pct = p.GetPenaltyPercentForMonth(settleAtMonth);
            return CalculateEarlySettlement(loan, settleAtMonth, pct, p.MinPenaltyFeeVnd);
        }

        public static List<EarlySettlementResult> CalculateYearlySettlementSummary(
            LoanResult loan,
            PrepaymentPolicy policy)
        {
            List<EarlySettlementResult> rows = new List<EarlySettlementResult>();
            if (loan == null || !loan.IsValid || loan.TotalMonths < 2)
                return rows;

            PrepaymentPolicy p = policy ?? new PrepaymentPolicy();
            int totalYears = (loan.TotalMonths - 1) / 12;

            if (totalYears == 0)
            {
                int mid = Math.Max(1, loan.TotalMonths / 2);
                EarlySettlementResult r = CalculateEarlySettlement(loan, mid, p);
                if (r.IsValid) rows.Add(r);
                return rows;
            }

            for (int y = 1; y <= totalYears; y++)
            {
                int month = y * 12;
                if (month < loan.TotalMonths)
                {
                    EarlySettlementResult r = CalculateEarlySettlement(loan, month, p);
                    if (r.IsValid) rows.Add(r);
                }
            }
            return rows;
        }

        public static PartialPrepaymentResult CalculatePartialPrepayment(
            LoanResult loan,
            int prepayAtMonth,
            decimal prepayAmountVnd,
            PrepaymentPolicy policy,
            bool shortenTerm)
        {
            PartialPrepaymentResult res = new PartialPrepaymentResult();
            if (loan == null || !loan.IsValid || loan.Schedule.Count == 0)
            {
                res.IsValid = false;
                res.ErrorMessage = "Chưa có phương án vay hợp lệ";
                return res;
            }

            if (prepayAtMonth < 1 || prepayAtMonth >= loan.TotalMonths)
            {
                res.IsValid = false;
                res.ErrorMessage = string.Format("Chọn kỳ trả trước từ 1 đến {0}", loan.TotalMonths - 1);
                return res;
            }

            if (prepayAmountVnd <= 0m)
            {
                res.IsValid = false;
                res.ErrorMessage = "Nhập số tiền trả trước gốc > 0";
                return res;
            }

            PrepaymentPolicy p = policy ?? new PrepaymentPolicy();
            ScheduleRow atRow = loan.Schedule[prepayAtMonth - 1];
            decimal oldRemBal = atRow.ClosingBalance;
            if (oldRemBal <= 0m)
            {
                res.IsValid = false;
                res.ErrorMessage = "Khoản vay đã hết dư nợ tại kỳ này";
                return res;
            }

            decimal effectivePrepay = Math.Min(prepayAmountVnd, oldRemBal);
            decimal newBal = oldRemBal - effectivePrepay;
            if (newBal < 1m) newBal = 0m;

            decimal pct = p.GetPenaltyPercentForMonth(prepayAtMonth);
            decimal fee = p.CalculatePenaltyFee(effectivePrepay, prepayAtMonth);

            decimal oldRemainingInterest = 0m;
            for (int i = prepayAtMonth; i < loan.Schedule.Count; i++)
                oldRemainingInterest += loan.Schedule[i].InterestPaid;

            decimal oldNextPay = loan.Schedule[prepayAtMonth].TotalPayment;

            res.IsValid = true;
            res.PrepayAtMonth = prepayAtMonth;
            res.LoanYear = PrepaymentPolicy.GetLoanYear(prepayAtMonth);
            res.PrepayAmountVnd = effectivePrepay;
            res.PenaltyRatePercent = pct;
            res.PenaltyFee = fee;
            res.TotalCashOutNeeded = effectivePrepay + fee;
            res.OldRemainingBalance = oldRemBal;
            res.NewRemainingBalance = newBal;
            res.OldNextMonthPayment = oldNextPay;
            res.OldTotalMonths = loan.TotalMonths;

            // If customer pays off 100% of remaining balance -> Full settlement
            if (newBal == 0m)
            {
                res.IsFullSettlement = true;
                res.NewNextMonthPayment = 0m;
                res.NewTotalMonths = prepayAtMonth;
                res.MonthsShortened = loan.TotalMonths - prepayAtMonth;
                res.GrossInterestSaved = oldRemainingInterest;
                res.NetSavings = oldRemainingInterest - fee;
                return res;
            }

            // Simulate remaining schedule after partial prepayment
            int remMonths = loan.TotalMonths - prepayAtMonth;
            LoanRequest req = loan.Request;
            DateTime startDate = req.DisbursementDate == DateTime.MinValue ? DateTime.Today : req.DisbursementDate.Date;

            decimal bal = newBal;
            decimal newRemainingInterest = 0m;
            decimal newNextPay = 0m;
            int simulatedMonths = 0;

            if (!shortenTerm)
            {
                // Option A: Keep remaining term, reduce monthly installment
                decimal currentEmi = 0m;
                int promoEnd = loan.EffectivePromoMonths;

                for (int m = prepayAtMonth + 1; m <= loan.TotalMonths; m++)
                {
                    DateTime prevDate = startDate.AddMonths(m - 1);
                    DateTime dueDate = startDate.AddMonths(m);
                    int days = (dueDate - prevDate).Days;

                    bool isPromo = (promoEnd > 0 && m <= promoEnd);
                    decimal annualPct = isPromo ? loan.PromoAnnualRatePercent : loan.MainAnnualRatePercent;
                    decimal monthlyRate = annualPct / 100m / 12m;
                    decimal periodFactor = req.UseActual365 ? (annualPct / 100m * days / 365m) : monthlyRate;

                    decimal opening = bal;
                    decimal principalPaid;
                    decimal interestPaid;
                    decimal totalPaid;

                    if (req.Method == LoanMethod.ReducingBalance)
                    {
                        principalPaid = (m == loan.TotalMonths) ? opening : (newBal / remMonths);
                        interestPaid = opening * periodFactor;
                        totalPaid = principalPaid + interestPaid;
                    }
                    else if (req.Method == LoanMethod.EqualInstallment)
                    {
                        bool needEmi = (m == prepayAtMonth + 1) || (promoEnd > prepayAtMonth && m == promoEnd + 1);
                        if (needEmi)
                            currentEmi = ComputeEmi(opening, monthlyRate, loan.TotalMonths - m + 1);

                        interestPaid = opening * periodFactor;
                        if (m == loan.TotalMonths)
                        {
                            principalPaid = opening;
                            totalPaid = principalPaid + interestPaid;
                        }
                        else
                        {
                            principalPaid = Math.Min(opening, Math.Max(0m, currentEmi - interestPaid));
                            totalPaid = principalPaid + interestPaid;
                        }
                    }
                    else // FlatRate on remaining principal
                    {
                        principalPaid = (m == loan.TotalMonths) ? opening : (newBal / remMonths);
                        interestPaid = newBal * periodFactor;
                        totalPaid = principalPaid + interestPaid;
                    }

                    if (m == prepayAtMonth + 1) newNextPay = totalPaid;
                    newRemainingInterest += interestPaid;
                    bal = opening - principalPaid;
                    if (bal < 0.01m) bal = 0m;
                    simulatedMonths++;
                }

                res.NewTotalMonths = loan.TotalMonths;
                res.MonthsShortened = 0;
            }
            else
            {
                // Option B: Keep prior payment pace, shorten remaining loan term
                decimal keepPrincipal = loan.FixedMonthlyPrincipal;
                decimal keepPayment = oldNextPay;
                int promoEnd = loan.EffectivePromoMonths;

                for (int m = prepayAtMonth + 1; m <= loan.TotalMonths && bal > 0.01m; m++)
                {
                    DateTime prevDate = startDate.AddMonths(m - 1);
                    DateTime dueDate = startDate.AddMonths(m);
                    int days = (dueDate - prevDate).Days;

                    bool isPromo = (promoEnd > 0 && m <= promoEnd);
                    decimal annualPct = isPromo ? loan.PromoAnnualRatePercent : loan.MainAnnualRatePercent;
                    decimal monthlyRate = annualPct / 100m / 12m;
                    decimal periodFactor = req.UseActual365 ? (annualPct / 100m * days / 365m) : monthlyRate;

                    decimal opening = bal;
                    decimal interestPaid = (req.Method == LoanMethod.FlatRate) ? (newBal * periodFactor) : (opening * periodFactor);
                    decimal principalPaid;

                    if (req.Method == LoanMethod.ReducingBalance)
                    {
                        principalPaid = Math.Min(opening, keepPrincipal);
                    }
                    else
                    {
                        decimal targetPrincipal = keepPayment - interestPaid;
                        if (targetPrincipal <= 0m) targetPrincipal = newBal / remMonths;
                        principalPaid = Math.Min(opening, targetPrincipal);
                    }

                    if (m == loan.TotalMonths) principalPaid = opening;
                    decimal totalPaid = principalPaid + interestPaid;
                    if (m == prepayAtMonth + 1) newNextPay = totalPaid;

                    newRemainingInterest += interestPaid;
                    bal = opening - principalPaid;
                    if (bal < 0.01m) bal = 0m;
                    simulatedMonths++;
                }

                res.NewTotalMonths = prepayAtMonth + simulatedMonths;
                res.MonthsShortened = Math.Max(0, loan.TotalMonths - res.NewTotalMonths);
            }

            res.NewNextMonthPayment = newNextPay;
            res.GrossInterestSaved = Math.Max(0m, oldRemainingInterest - newRemainingInterest);
            res.NetSavings = res.GrossInterestSaved - fee;
            return res;
        }
    }
}
