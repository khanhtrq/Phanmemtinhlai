using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;

namespace TinhLaiSuatVay
{
    public class AdvisoryMetadata
    {
        public string BankName { get; set; }
        public string OfficerName { get; set; }
        public string OfficerPhone { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public string LoanPurpose { get; set; }
        public decimal UpfrontFeeVnd { get; set; }
        public string Notes { get; set; }
        public PrepaymentPolicy PrepaymentPolicy { get; set; }
    }

    public static class AdvisoryExporter
    {
        public static string BuildRateSummary(LoanResult res)
        {
            if (res.EffectivePromoMonths > 0)
            {
                return string.Format(
                    "Ưu đãi {0}/năm ({1} tháng) → Thả nổi {2}/năm",
                    LoanCalculator.FormatPercent(res.PromoAnnualRatePercent),
                    res.EffectivePromoMonths,
                    LoanCalculator.FormatPercent(res.MainAnnualRatePercent));
            }
            return LoanCalculator.FormatPercent(res.MainAnnualRatePercent) + "/năm";
        }

        public static string BuildZaloText(LoanResult res, AdvisoryMetadata meta)
        {
            StringBuilder sb = new StringBuilder();
            if (meta != null && !string.IsNullOrWhiteSpace(meta.BankName))
                sb.AppendLine("🏦 " + meta.BankName.Trim().ToUpper());
            sb.AppendLine("📋 BẢNG DỰ TÍNH PHƯƠNG ÁN VAY VỐN");
            if (meta != null && !string.IsNullOrWhiteSpace(meta.CustomerName))
                sb.AppendLine("👤 Kính gửi: " + meta.CustomerName.Trim() + (string.IsNullOrWhiteSpace(meta.CustomerPhone) ? "" : " (" + meta.CustomerPhone.Trim() + ")"));
            if (meta != null && !string.IsNullOrWhiteSpace(meta.LoanPurpose))
                sb.AppendLine("🎯 Mục đích: " + meta.LoanPurpose.Trim());
            sb.AppendLine("──────────────────────");
            sb.AppendLine("• Số tiền vay: " + LoanCalculator.FormatVndWithUnit(res.PrincipalVnd));
            sb.AppendLine("• Thời gian vay: " + res.TotalMonths + " tháng" +
                (res.TotalMonths % 12 == 0 ? (" (" + (res.TotalMonths / 12) + " năm)") : ""));
            sb.AppendLine("• Hình thức: " + LoanCalculator.GetMethodName(res.Request.Method));
            sb.AppendLine("• Lãi suất: " + BuildRateSummary(res));
            if (res.EffectiveGraceMonths > 0)
                sb.AppendLine("• Ân hạn nợ gốc: " + res.EffectiveGraceMonths + " tháng đầu (chỉ trả lãi)");
            sb.AppendLine("• Quy ước tính lãi: " + (res.Request.UseActual365 ? "Ngày thực tế / 365 (TT14)" : "Chuẩn tháng (/12)"));
            sb.AppendLine("• Ngày giải ngân dự kiến: " + res.Request.DisbursementDate.ToString("dd/MM/yyyy"));
            sb.AppendLine("──────────────────────");

            if (res.EffectiveGraceMonths > 0)
            {
                sb.AppendLine("▸ Giai đoạn ân hạn (tháng 1): " + LoanCalculator.FormatVndWithUnit(res.FirstMonthPayment));
                sb.AppendLine("▸ Sau ân hạn (tháng " + (res.EffectiveGraceMonths + 1) + "): " + LoanCalculator.FormatVndWithUnit(res.Schedule[res.EffectiveGraceMonths].TotalPayment));
            }
            else if (res.Request.Method == LoanMethod.ReducingBalance)
            {
                sb.AppendLine("▸ Tháng đầu trả: " + LoanCalculator.FormatVndWithUnit(res.FirstMonthPayment));
                if (res.EffectivePromoMonths > 0 && res.EffectivePromoMonths < res.TotalMonths)
                    sb.AppendLine("▸ Sau ưu đãi (tháng " + (res.EffectivePromoMonths + 1) + "): " + LoanCalculator.FormatVndWithUnit(res.PostPromoPayment));
                sb.AppendLine("▸ Tháng cuối trả: " + LoanCalculator.FormatVndWithUnit(res.LastMonthPayment));
            }
            else
            {
                sb.AppendLine("▸ Trả mỗi tháng: " + LoanCalculator.FormatVndWithUnit(res.FirstMonthPayment));
                if (res.EffectivePromoMonths > 0 && res.EffectivePromoMonths < res.TotalMonths)
                    sb.AppendLine("▸ Sau ưu đãi (tháng " + (res.EffectivePromoMonths + 1) + "): " + LoanCalculator.FormatVndWithUnit(res.PostPromoPayment));
            }

            sb.AppendLine("▸ Kỳ trả cao nhất: " + LoanCalculator.FormatVndWithUnit(res.MaxMonthlyPayment));
            sb.AppendLine("▸ Tổng tiền lãi dự kiến: " + LoanCalculator.FormatVndWithUnit(res.TotalInterest));
            sb.AppendLine("▸ Tổng gốc + lãi: " + LoanCalculator.FormatVndWithUnit(res.TotalPayment));

            if (meta != null && meta.UpfrontFeeVnd > 0)
            {
                sb.AppendLine("▸ Phí hồ sơ / Bảo hiểm: " + LoanCalculator.FormatVndWithUnit(meta.UpfrontFeeVnd));
                sb.AppendLine("▸ Tổng chi phí thực tế: " + LoanCalculator.FormatVndWithUnit(res.TotalPayment + meta.UpfrontFeeVnd));
            }
            if (meta != null && meta.PrepaymentPolicy != null)
            {
                sb.AppendLine("▸ Phí trả nợ trước hạn: " + meta.PrepaymentPolicy.BuildSummaryLine());
            }

            if (meta != null && (!string.IsNullOrWhiteSpace(meta.OfficerName) || !string.IsNullOrWhiteSpace(meta.OfficerPhone)))
            {
                sb.AppendLine("──────────────────────");
                string contact = "📞 Tư vấn viên: ";
                if (!string.IsNullOrWhiteSpace(meta.OfficerName)) contact += meta.OfficerName.Trim();
                if (!string.IsNullOrWhiteSpace(meta.OfficerPhone)) contact += " - " + meta.OfficerPhone.Trim();
                sb.AppendLine(contact);
            }

            return sb.ToString();
        }

        public static void ExportCsv(string filePath, LoanResult res, AdvisoryMetadata meta)
        {
            StringBuilder sb = new StringBuilder();
            if (meta != null && !string.IsNullOrWhiteSpace(meta.BankName))
                sb.AppendLine("Ngan hang," + EscapeCsv(meta.BankName));
            if (meta != null && !string.IsNullOrWhiteSpace(meta.CustomerName))
                sb.AppendLine("Khach hang," + EscapeCsv(meta.CustomerName));
            if (meta != null && !string.IsNullOrWhiteSpace(meta.OfficerName))
                sb.AppendLine("Can bo tin dung," + EscapeCsv(meta.OfficerName + (string.IsNullOrWhiteSpace(meta.OfficerPhone) ? "" : " - " + meta.OfficerPhone)));

            sb.AppendLine("Hinh thuc tinh," + EscapeCsv(LoanCalculator.GetMethodName(res.Request.Method)));
            sb.AppendLine("Quy uoc tinh lai," + (res.Request.UseActual365 ? "Ngay thuc te / 365" : "Chuan thang / 12"));
            sb.AppendLine("Ngay giai ngan," + res.Request.DisbursementDate.ToString("dd/MM/yyyy"));
            sb.AppendLine("So tien vay (VND)," + Math.Round(res.PrincipalVnd, 0, MidpointRounding.AwayFromZero));
            sb.AppendLine("Lai suat," + EscapeCsv(BuildRateSummary(res)));
            sb.AppendLine("Thoi gian vay (thang)," + res.TotalMonths);
            sb.AppendLine("An han no goc (thang)," + res.EffectiveGraceMonths);
            sb.AppendLine("Ky tra cao nhat (VND)," + Math.Round(res.MaxMonthlyPayment, 0, MidpointRounding.AwayFromZero));
            sb.AppendLine("Tong tien lai (VND)," + Math.Round(res.TotalInterest, 0, MidpointRounding.AwayFromZero));
            sb.AppendLine("Tong phai tra (VND)," + Math.Round(res.TotalPayment, 0, MidpointRounding.AwayFromZero));
            if (meta != null && meta.UpfrontFeeVnd > 0)
                sb.AppendLine("Phi tham dinh / Bao hiem (VND)," + Math.Round(meta.UpfrontFeeVnd, 0, MidpointRounding.AwayFromZero));
            sb.AppendLine();

            sb.AppendLine("Ky tra,Ngay den han,So ngay,Lai suat (%/nam),Trang thai,Du no dau ky (VND),Tien goc (VND),Tien lai (VND),Tong tra thang (VND),Du no cuoi ky (VND)");
            foreach (ScheduleRow row in res.Schedule)
            {
                string status = row.IsGracePeriod ? "An han goc" : (row.IsPromoPeriod ? "Uu dai" : "Thong thuong");
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "Ky {0},{1},{2},{3:0.##},{4},{5},{6},{7},{8},{9}",
                    row.Month,
                    row.DueDate.ToString("dd/MM/yyyy"),
                    row.DaysInPeriod,
                    row.AppliedAnnualRatePercent,
                    status,
                    Math.Round(row.OpeningBalance, 0, MidpointRounding.AwayFromZero),
                    Math.Round(row.PrincipalPaid, 0, MidpointRounding.AwayFromZero),
                    Math.Round(row.InterestPaid, 0, MidpointRounding.AwayFromZero),
                    Math.Round(row.TotalPayment, 0, MidpointRounding.AwayFromZero),
                    Math.Round(row.ClosingBalance, 0, MidpointRounding.AwayFromZero)));
            }

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
        }

        public static void ExportPrintableHtml(string filePath, LoanResult res, AdvisoryMetadata meta)
        {
            string bank = (meta != null && !string.IsNullOrWhiteSpace(meta.BankName)) ? meta.BankName.Trim() : "PHIẾU TƯ VẤN TÍN DỤNG NGÂN HÀNG";
            string customer = (meta != null && !string.IsNullOrWhiteSpace(meta.CustomerName)) ? meta.CustomerName.Trim() : "Quý Khách hàng";
            string officer = (meta != null && !string.IsNullOrWhiteSpace(meta.OfficerName)) ? meta.OfficerName.Trim() : "—";
            string phone = (meta != null && !string.IsNullOrWhiteSpace(meta.OfficerPhone)) ? meta.OfficerPhone.Trim() : "";
            decimal upfrontFee = (meta != null && meta.UpfrontFeeVnd > 0) ? meta.UpfrontFeeVnd : 0m;

            StringBuilder rows = new StringBuilder();
            foreach (ScheduleRow row in res.Schedule)
            {
                string rowClass = row.IsGracePeriod ? " class=\"grace\"" : (row.IsPromoPeriod ? " class=\"promo\"" : "");
                rows.AppendFormat(
                    "<tr{0}><td>Kỳ {1}</td><td>{2}</td><td class=\"c\">{3}</td><td class=\"r\">{4}</td><td class=\"r\">{5}</td><td class=\"r\">{6}</td><td class=\"r interest\">{7}</td><td class=\"r total\">{8}</td><td class=\"r\">{9}</td></tr>\n",
                    rowClass,
                    row.Month,
                    row.DueDateText,
                    row.DaysInPeriod,
                    HtmlEncode(row.RateText),
                    row.OpeningText,
                    row.PrincipalText,
                    row.InterestText,
                    row.TotalText,
                    row.ClosingText);
            }

            string purposeRow = (meta != null && !string.IsNullOrWhiteSpace(meta.LoanPurpose))
                ? string.Format("<div><span>Mục đích vay vốn:</span><strong>{0}</strong></div>", HtmlEncode(meta.LoanPurpose.Trim()))
                : "";
            string phoneSuffix = (meta != null && !string.IsNullOrWhiteSpace(meta.CustomerPhone))
                ? (" (" + meta.CustomerPhone.Trim() + ")")
                : "";
            string feeBlock = upfrontFee > 0
                ? string.Format("<div><span>Phí hồ sơ / Bảo hiểm:</span><strong>{0}</strong></div><div><span>Tổng chi phí thực tế:</span><strong>{1}</strong></div>",
                    LoanCalculator.FormatVndWithUnit(upfrontFee),
                    LoanCalculator.FormatVndWithUnit(res.TotalPayment + upfrontFee))
                : "";

            string penaltySection = "";
            if (meta != null && meta.PrepaymentPolicy != null)
            {
                System.Collections.Generic.List<EarlySettlementResult> yRows = LoanCalculator.CalculateYearlySettlementSummary(res, meta.PrepaymentPolicy);
                StringBuilder pRowsHtml = new StringBuilder();
                for (int i = 0; i < yRows.Count; i++)
                {
                    EarlySettlementResult yr = yRows[i];
                    pRowsHtml.AppendFormat(
                        "<tr><td>{0}</td><td>{1}</td><td class=\"r interest\">{2}</td><td class=\"r\">{3}</td><td class=\"r interest\">{4}</td><td class=\"r total\">{5}</td><td class=\"r\">{6}</td></tr>\n",
                        HtmlEncode(yr.YearLabel),
                        yr.DateText,
                        HtmlEncode(yr.PenaltyRateText),
                        yr.RemainingText,
                        yr.PenaltyFeeText,
                        yr.TotalPayoffText,
                        HtmlEncode(yr.NetSavingsText));
                }
                if (yRows.Count > 0)
                {
                    penaltySection = @"
  <h3 style=""font-size:13.5px; color:#0067c0; margin:18px 0 6px; text-transform:uppercase;"">Biểu phí phạt & Dự kiến tất toán trước hạn theo từng năm</h3>
  <div style=""font-size:12px; color:#475569; margin-bottom:8px;"">Quy định phí phạt áp dụng: <strong>" + HtmlEncode(meta.PrepaymentPolicy.BuildSummaryLine()) + @"</strong>" +
  (meta.PrepaymentPolicy.MinPenaltyFeeVnd > 0m ? (" (Phí tối thiểu: " + LoanCalculator.FormatVndWithUnit(meta.PrepaymentPolicy.MinPenaltyFeeVnd) + ")") : "") + @"</div>
  <table>
    <thead>
      <tr>
        <th>Mốc năm</th>
        <th>Ngày dự kiến</th>
        <th>% Phạt</th>
        <th>Dư nợ gốc còn lại</th>
        <th>Tiền phạt trả trước</th>
        <th>Tổng cần nộp tất toán</th>
        <th>Lãi tiết kiệm ròng</th>
      </tr>
    </thead>
    <tbody>
      " + pRowsHtml.ToString() + @"
    </tbody>
  </table>";
                }
            }

            string html = @"<!DOCTYPE html>
<html lang=""vi"">
<head>
<meta charset=""utf-8"" />
<title>Phiếu dự tính lịch trả nợ — " + HtmlEncode(customer) + @"</title>
<style>
  * { box-sizing: border-box; }
  body { font-family: 'Segoe UI', Arial, sans-serif; color: #111827; margin: 0; padding: 24px; background: #f3f4f6; }
  .sheet { max-width: 960px; margin: 0 auto; background: #fff; padding: 28px 32px; border-radius: 10px; box-shadow: 0 2px 12px rgba(0,0,0,0.08); }
  .topbar { display: flex; justify-content: space-between; align-items: flex-start; border-bottom: 2px solid #0067c0; padding-bottom: 14px; margin-bottom: 18px; }
  .bank { font-size: 14px; font-weight: 700; color: #0067c0; letter-spacing: 0.4px; text-transform: uppercase; }
  .title { font-size: 22px; font-weight: 700; margin: 4px 0 2px; color: #0f172a; }
  .sub { font-size: 12.5px; color: #475569; }
  .actions { text-align: right; }
  .btn-print { background: #0067c0; color: #fff; border: none; padding: 9px 18px; border-radius: 6px; font-size: 13px; font-weight: 600; cursor: pointer; }
  .btn-print:hover { background: #00549e; }
  .kpis { display: grid; grid-template-columns: repeat(4, 1fr); gap: 12px; margin-bottom: 16px; }
  .kpi { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 12px 14px; }
  .kpi .lbl { font-size: 11px; color: #64748b; text-transform: uppercase; font-weight: 600; }
  .kpi .val { font-size: 16px; font-weight: 700; margin-top: 4px; color: #0f172a; }
  .kpi.orange .val { color: #c2410c; }
  .kpi.blue .val { color: #0067c0; }
  .meta-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 8px 24px; background: #fbfdff; border: 1px solid #e2e8f0; border-radius: 8px; padding: 12px 16px; margin-bottom: 18px; font-size: 13px; }
  .meta-grid div { display: flex; justify-content: space-between; border-bottom: 1px dashed #e5e7eb; padding: 4px 0; }
  .meta-grid span { color: #475569; }
  table { width: 100%; border-collapse: collapse; font-size: 12.5px; }
  th { background: #0067c0; color: #fff; padding: 8px 8px; text-align: right; font-weight: 600; }
  th:first-child, th:nth-child(2) { text-align: left; }
  th:nth-child(3) { text-align: center; }
  td { padding: 6px 8px; border-bottom: 1px solid #e5e7eb; }
  td.r { text-align: right; font-variant-numeric: tabular-nums; }
  td.c { text-align: center; }
  td.interest { color: #c2410c; }
  td.total { font-weight: 700; color: #0067c0; }
  tr:nth-child(even) { background: #f9fafb; }
  tr.promo { background: #eff6ff; }
  tr.grace { background: #fffbeb; }
  .legend { font-size: 11.5px; color: #64748b; margin-top: 10px; display: flex; gap: 16px; }
  .dot { display: inline-block; width: 10px; height: 10px; border-radius: 2px; margin-right: 5px; vertical-align: middle; border: 1px solid #cbd5e1; }
  .dot.p { background: #eff6ff; }
  .dot.g { background: #fffbeb; }
  .footer { margin-top: 20px; padding-top: 12px; border-top: 1px solid #e2e8f0; display: flex; justify-content: space-between; font-size: 12px; color: #475569; }
  @media print {
    body { background: #fff; padding: 0; }
    .sheet { box-shadow: none; padding: 0; max-width: 100%; }
    .no-print { display: none !important; }
    tr { page-break-inside: avoid; }
  }
</style>
</head>
<body>
<div class=""sheet"">
  <div class=""topbar"">
    <div>
      <div class=""bank"">" + HtmlEncode(bank) + @"</div>
      <div class=""title"">BẢNG DỰ TÍNH LỊCH TRẢ NỢ VAY</div>
      <div class=""sub"">Ngày lập phiếu: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + @" &nbsp;•&nbsp; Đơn vị tính: VNĐ</div>
    </div>
    <div class=""actions no-print"">
      <button class=""btn-print"" onclick=""window.print()"">🖨️ In phiếu / Lưu PDF</button>
    </div>
  </div>

  <div class=""kpis"">
    <div class=""kpi""><div class=""lbl"">Số tiền vay</div><div class=""val"">" + LoanCalculator.FormatVndWithUnit(res.PrincipalVnd) + @"</div></div>
    <div class=""kpi""><div class=""lbl"">Kỳ trả cao nhất</div><div class=""val"">" + LoanCalculator.FormatVndWithUnit(res.MaxMonthlyPayment) + @"</div></div>
    <div class=""kpi orange""><div class=""lbl"">Tổng tiền lãi dự kiến</div><div class=""val"">" + LoanCalculator.FormatVndWithUnit(res.TotalInterest) + @"</div></div>
    <div class=""kpi blue""><div class=""lbl"">Tổng gốc + lãi</div><div class=""val"">" + LoanCalculator.FormatVndWithUnit(res.TotalPayment) + @"</div></div>
  </div>

  <div class=""meta-grid"">
    <div><span>Khách hàng:</span><strong>" + HtmlEncode(customer + phoneSuffix) + @"</strong></div>
    <div><span>Cán bộ tín dụng:</span><strong>" + HtmlEncode(officer + (string.IsNullOrEmpty(phone) ? "" : " (" + phone + ")")) + @"</strong></div>
    " + purposeRow + @"
    <div><span>Hình thức tính:</span><strong>" + HtmlEncode(LoanCalculator.GetMethodName(res.Request.Method)) + @"</strong></div>
    <div><span>Lãi suất áp dụng:</span><strong>" + HtmlEncode(BuildRateSummary(res)) + @"</strong></div>
    <div><span>Kỳ hạn vay:</span><strong>" + res.TotalMonths + @" tháng" + (res.EffectiveGraceMonths > 0 ? (" (Ân hạn gốc " + res.EffectiveGraceMonths + " tháng)") : "") + @"</strong></div>
    <div><span>Ngày giải ngân / Quy ước:</span><strong>" + res.Request.DisbursementDate.ToString("dd/MM/yyyy") + @" • " + (res.Request.UseActual365 ? "Thực tế / 365" : "Chuẩn tháng / 12") + @"</strong></div>
    " + feeBlock + @"
  </div>

  <table>
    <thead>
      <tr>
        <th>Kỳ trả</th>
        <th>Ngày đến hạn</th>
        <th>Số ngày</th>
        <th>Lãi suất</th>
        <th>Dư nợ đầu kỳ</th>
        <th>Tiền gốc</th>
        <th>Tiền lãi</th>
        <th>Tổng trả tháng</th>
        <th>Dư nợ cuối kỳ</th>
      </tr>
    </thead>
    <tbody>
      " + rows.ToString() + @"
    </tbody>
  </table>

  <div class=""legend"">
    <span><span class=""dot p""></span>(ƯĐ): Giai đoạn lãi suất ưu đãi</span>
    <span><span class=""dot g""></span>(ÂH): Giai đoạn ân hạn nợ gốc (chỉ trả lãi)</span>
  </div>
  " + penaltySection + @"

  <div class=""footer"">
    <div><em>Lưu ý: Bảng tính mang tính chất dự kiến tham khảo tại thời điểm tư vấn. Số tiền thực tế có thể chênh lệch nhỏ theo ngày giải ngân và lãi suất thả nổi từng thời kỳ của ngân hàng.</em></div>
    <div style=""white-space:nowrap; margin-left:16px; font-weight:600; color:#334155;"">© Bản quyền thuộc về Khánh Trịnh - 0919616090</div>
  </div>
</div>
</body>
</html>";

            File.WriteAllText(filePath, html, new UTF8Encoding(true));
        }

        private static string EscapeCsv(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        private static string HtmlEncode(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return WebUtility.HtmlEncode(s);
        }
    }
}
