using System;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace TinhLaiSuatVay
{
    public class BankingToolsWindow : Window
    {
        private readonly LoanResult _currentLoan;
        private readonly SavedScenario _savedA;
        private readonly CustomerProfile _customer;
        private readonly Action<decimal, decimal, int, LoanMethod> _applyReverseToMain;

        // Tab 1: DTI & LTV
        private TextBox _txtIncome;
        private TextBox _txtOtherDebt;
        private TextBox _txtCollateral;
        private TextBlock _lblDtiValue;
        private Border _badgeDti;
        private TextBlock _lblDtiStatus;
        private TextBlock _lblRemainingIncome;
        private TextBlock _lblLtvValue;
        private Border _badgeLtv;
        private TextBlock _lblLtvStatus;
        private TextBlock _lblMaxLoan70;
        private TextBlock _lblMaxLoan80;

        // Tab 2: Reverse Loan
        private TextBox _txtAffordableMonthly;
        private TextBox _txtRevRate;
        private TextBox _txtRevMonths;
        private ComboBox _cboRevMethod;
        private TextBlock _lblRevMaxLoan;
        private TextBlock _lblRevTotalInterest;
        private TextBlock _lblRevTotalPay;
        private decimal _computedMaxPrincipal;

        public BankingToolsWindow(
            LoanResult currentLoan,
            SavedScenario savedScenarioA,
            CustomerProfile activeCustomer,
            int initialTabIndex,
            Action<decimal, decimal, int, LoanMethod> applyReverseToMain)
        {
            _currentLoan = currentLoan;
            _savedA = savedScenarioA;
            _customer = activeCustomer;
            _applyReverseToMain = applyReverseToMain;

            Title = "Nghiệp vụ Tín dụng Ngân hàng (DTI / LTV • Hạn mức • So sánh)";
            Width = 720;
            Height = 560;
            MinWidth = 620;
            MinHeight = 480;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
            FontFamily = new FontFamily("Segoe UI");

            TabControl tabs = new TabControl
            {
                Margin = new Thickness(14),
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE5, 0xE9))
            };

            tabs.Items.Add(BuildDtiLtvTab());
            tabs.Items.Add(BuildReverseLoanTab());
            tabs.Items.Add(BuildCompareTab());

            if (initialTabIndex >= 0 && initialTabIndex < tabs.Items.Count)
                tabs.SelectedIndex = initialTabIndex;

            Content = tabs;

            RecalcDtiLtv();
            RecalcReverseLoan();
        }

        private TabItem BuildDtiLtvTab()
        {
            TabItem tab = new TabItem { Header = "  1. Thẩm định DTI & LTV  ", FontSize = 13, FontWeight = FontWeights.SemiBold };
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel { Margin = new Thickness(16) };

            decimal peakPay = (_currentLoan != null && _currentLoan.IsValid) ? _currentLoan.MaxMonthlyPayment : 0m;
            decimal loanAmt = (_currentLoan != null && _currentLoan.IsValid) ? _currentLoan.PrincipalVnd : 0m;

            // Current loan reference banner
            Border refBox = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xEF, 0xF6, 0xFF)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xBF, 0xDB, 0xFE)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 9, 12, 9),
                Margin = new Thickness(0, 0, 0, 14)
            };
            string custPrefix = _customer != null ? ("Khách hàng: " + _customer.DisplayName + "  •  ") : "";
            refBox.Child = new TextBlock
            {
                Text = string.Format(
                    "{0}Khoản vay thẩm định: {1}  •  Kỳ trả cao nhất (tính DTI): {2}/tháng",
                    custPrefix,
                    LoanCalculator.FormatVndWithUnit(loanAmt),
                    LoanCalculator.FormatVndWithUnit(peakPay)),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x40, 0xAF)),
                TextWrapping = TextWrapping.Wrap
            };
            sp.Children.Add(refBox);

            // Inputs grid
            Grid inp = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            inp.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            inp.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            inp.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            string defIncome = (_customer != null && _customer.MonthlyIncomeVnd > 0m)
                ? Math.Round(_customer.MonthlyIncomeVnd, 0).ToString(CultureInfo.InvariantCulture)
                : "25000000";
            string defOtherDebt = (_customer != null && _customer.OtherMonthlyDebtVnd > 0m)
                ? Math.Round(_customer.OtherMonthlyDebtVnd, 0).ToString(CultureInfo.InvariantCulture)
                : "0";
            string defCollateral = (_customer != null && _customer.CollateralValueVnd > 0m)
                ? Math.Round(_customer.CollateralValueVnd, 0).ToString(CultureInfo.InvariantCulture)
                : (loanAmt > 0 ? Math.Round(loanAmt / 0.7m, 0).ToString(CultureInfo.InvariantCulture) : "2000000000");

            _txtIncome = CreateInputBox(inp, 0, "Tổng thu nhập / tháng (VNĐ)", defIncome);
            _txtOtherDebt = CreateInputBox(inp, 1, "Trả nợ khác / tháng (VNĐ)", defOtherDebt);
            _txtCollateral = CreateInputBox(inp, 2, "Giá trị định giá TSĐB (VNĐ)", defCollateral);

            _txtIncome.TextChanged += delegate { RecalcDtiLtv(); };
            _txtOtherDebt.TextChanged += delegate { RecalcDtiLtv(); };
            _txtCollateral.TextChanged += delegate { RecalcDtiLtv(); };
            sp.Children.Add(inp);

            // 2 result cards: DTI (left) & LTV (right)
            Grid cards = new Grid();
            cards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            cards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // DTI Card
            Border dtiCard = CreateMetricCard();
            StackPanel dtiStack = new StackPanel();
            dtiStack.Children.Add(new TextBlock { Text = "TỶ LỆ TRẢ NỢ / THU NHẬP (DTI)", FontSize = 11.5, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)) });
            _lblDtiValue = new TextBlock { Text = "0%", FontSize = 30, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 4, 0, 6) };
            dtiStack.Children.Add(_lblDtiValue);

            _badgeDti = new Border { CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 4, 8, 4), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 10) };
            _lblDtiStatus = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold };
            _badgeDti.Child = _lblDtiStatus;
            dtiStack.Children.Add(_badgeDti);

            _lblRemainingIncome = new TextBlock { FontSize = 12.5, Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)), TextWrapping = TextWrapping.Wrap };
            dtiStack.Children.Add(_lblRemainingIncome);
            dtiStack.Children.Add(new TextBlock
            {
                Text = "\nChuẩn tham chiếu ngân hàng:\n• ≤ 50%: An toàn, dễ phê duyệt\n• 50% – 70%: Cần chứng minh thêm nguồn thu\n• > 70%: Rủi ro cao, cân nhắc giảm hạn mức",
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B))
            });
            dtiCard.Child = dtiStack;
            Grid.SetColumn(dtiCard, 0);
            cards.Children.Add(dtiCard);

            // LTV Card
            Border ltvCard = CreateMetricCard();
            StackPanel ltvStack = new StackPanel();
            ltvStack.Children.Add(new TextBlock { Text = "TỶ LỆ CHO VAY / TÀI SẢN ĐẢM BẢO (LTV)", FontSize = 11.5, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)) });
            _lblLtvValue = new TextBlock { Text = "0%", FontSize = 30, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 4, 0, 6) };
            ltvStack.Children.Add(_lblLtvValue);

            _badgeLtv = new Border { CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 4, 8, 4), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 10) };
            _lblLtvStatus = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold };
            _badgeLtv.Child = _lblLtvStatus;
            ltvStack.Children.Add(_badgeLtv);

            _lblMaxLoan70 = new TextBlock { FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x0F, 0x76, 0x6E)), Margin = new Thickness(0, 0, 0, 4) };
            _lblMaxLoan80 = new TextBlock { FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)) };
            ltvStack.Children.Add(_lblMaxLoan70);
            ltvStack.Children.Add(_lblMaxLoan80);
            ltvStack.Children.Add(new TextBlock
            {
                Text = "\nChuẩn tham chiếu TSĐB:\n• ≤ 70%: Mức an toàn phổ biến (BĐS/Xe)\n• 70% – 80%: Mức cao (yêu cầu hồ sơ tốt)\n• > 80%: Vượt hạn mức thế chấp thông thường",
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B))
            });
            ltvCard.Child = ltvStack;
            Grid.SetColumn(ltvCard, 2);
            cards.Children.Add(ltvCard);

            sp.Children.Add(cards);
            sv.Content = sp;
            tab.Content = sv;
            return tab;
        }

        private TabItem BuildReverseLoanTab()
        {
            TabItem tab = new TabItem { Header = "  2. Tính ngược Hạn mức vay  ", FontSize = 13, FontWeight = FontWeights.SemiBold };
            StackPanel sp = new StackPanel { Margin = new Thickness(18) };

            sp.Children.Add(new TextBlock
            {
                Text = "Khách hàng trả được tối đa bao nhiêu mỗi tháng → Vay được tối đa bao nhiêu?",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                Margin = new Thickness(0, 0, 0, 14)
            });

            Grid inp = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            inp.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
            inp.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.8, GridUnitType.Star) });
            inp.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.8, GridUnitType.Star) });
            inp.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });

            string defRate = (_currentLoan != null && _currentLoan.IsValid)
                ? Math.Round(_currentLoan.MainAnnualRatePercent, 2).ToString(CultureInfo.InvariantCulture)
                : "8.5";
            string defMonths = (_currentLoan != null && _currentLoan.IsValid)
                ? _currentLoan.TotalMonths.ToString(CultureInfo.InvariantCulture)
                : "120";

            _txtAffordableMonthly = CreateInputBox(inp, 0, "Khả năng trả / tháng (VNĐ)", "10000000");
            _txtRevRate = CreateInputBox(inp, 1, "Lãi suất (%/năm)", defRate);
            _txtRevMonths = CreateInputBox(inp, 2, "Kỳ hạn (Tháng)", defMonths);

            StackPanel methodWrap = new StackPanel();
            methodWrap.Children.Add(new TextBlock
            {
                Text = "Hình thức trả nợ",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                Margin = new Thickness(0, 0, 0, 4)
            });
            _cboRevMethod = new ComboBox { Height = 32, FontSize = 12.5, VerticalContentAlignment = VerticalAlignment.Center };
            _cboRevMethod.Items.Add("Dư nợ giảm dần (Gốc đều)");
            _cboRevMethod.Items.Add("Trả góp đều (EMI)");
            _cboRevMethod.Items.Add("Lãi phẳng");
            _cboRevMethod.SelectedIndex = (_currentLoan != null && _currentLoan.IsValid) ? (int)_currentLoan.Request.Method : 1;
            methodWrap.Children.Add(_cboRevMethod);
            Grid.SetColumn(methodWrap, 3);
            inp.Children.Add(methodWrap);

            _txtAffordableMonthly.TextChanged += delegate { RecalcReverseLoan(); };
            _txtRevRate.TextChanged += delegate { RecalcReverseLoan(); };
            _txtRevMonths.TextChanged += delegate { RecalcReverseLoan(); };
            _cboRevMethod.SelectionChanged += delegate { RecalcReverseLoan(); };
            sp.Children.Add(inp);

            // Big result card
            Border resCard = CreateMetricCard();
            resCard.Background = new SolidColorBrush(Color.FromRgb(0xF0, 0xF9, 0xFF));
            resCard.BorderBrush = new SolidColorBrush(Color.FromRgb(0xBA, 0xE6, 0xFD));
            StackPanel rs = new StackPanel();
            rs.Children.Add(new TextBlock
            {
                Text = "HẠN MỨC CHO VAY TỐI ĐA ĐỀ XUẤT",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x03, 0x69, 0xA1))
            });
            _lblRevMaxLoan = new TextBlock
            {
                Text = "0 đ",
                FontSize = 32,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                Margin = new Thickness(0, 4, 0, 10)
            };
            rs.Children.Add(_lblRevMaxLoan);

            Grid sub = new Grid();
            sub.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sub.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _lblRevTotalInterest = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0xC2, 0x41, 0x0C)) };
            _lblRevTotalPay = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)) };
            Grid.SetColumn(_lblRevTotalInterest, 0);
            Grid.SetColumn(_lblRevTotalPay, 1);
            sub.Children.Add(_lblRevTotalInterest);
            sub.Children.Add(_lblRevTotalPay);
            rs.Children.Add(sub);

            Button btnApply = new Button
            {
                Content = "Áp dụng hạn mức này vào Máy tính chính",
                Margin = new Thickness(0, 16, 0, 0),
                Padding = new Thickness(16, 9, 16, 9),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Background = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Left,
                Cursor = Cursors.Hand
            };
            btnApply.Click += delegate
            {
                if (_computedMaxPrincipal <= 0m) return;
                decimal rate = ParseNumber(_txtRevRate.Text);
                int months = (int)ParseNumber(_txtRevMonths.Text);
                LoanMethod m = (LoanMethod)_cboRevMethod.SelectedIndex;
                if (_applyReverseToMain != null)
                {
                    _applyReverseToMain(Math.Round(_computedMaxPrincipal, 0, MidpointRounding.AwayFromZero), rate, months, m);
                    Close();
                }
            };
            rs.Children.Add(btnApply);

            resCard.Child = rs;
            sp.Children.Add(resCard);

            tab.Content = sp;
            return tab;
        }

        private TabItem BuildCompareTab()
        {
            TabItem tab = new TabItem { Header = "  3. So sánh Phương án A & B  ", FontSize = 13, FontWeight = FontWeights.SemiBold };
            StackPanel sp = new StackPanel { Margin = new Thickness(16) };

            if (_savedA == null || _savedA.Result == null || !_savedA.Result.IsValid)
            {
                Border emptyBox = CreateMetricCard();
                emptyBox.Padding = new Thickness(20);
                emptyBox.Child = new TextBlock
                {
                    Text = "Chưa có Phương án A để so sánh.\n\nCách dùng:\n1. Nhập thông số gói vay thứ nhất trên Máy tính chính rồi bấm nút [Lưu PA A].\n2. Thay đổi lãi suất, kỳ hạn hoặc hình thức tính để tạo Phương án B.\n3. Bấm [So sánh] để xem bảng đối chiếu chi tiết giữa Phương án A và Phương án B.",
                    FontSize = 13,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                    TextWrapping = TextWrapping.Wrap
                };
                sp.Children.Add(emptyBox);
                tab.Content = sp;
                return tab;
            }

            if (_currentLoan == null || !_currentLoan.IsValid)
            {
                sp.Children.Add(new TextBlock { Text = "Phương án hiện tại (B) chưa hợp lệ để so sánh.", FontSize = 13 });
                tab.Content = sp;
                return tab;
            }

            LoanResult a = _savedA.Result;
            LoanResult b = _currentLoan;

            Grid tbl = new Grid();
            tbl.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });
            tbl.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
            tbl.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
            tbl.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });

            AddCompareRow(tbl, 0, "Tiêu chí đối chiếu", "Phương án A (Đã lưu)", "Phương án B (Hiện tại)", "Chênh lệch (B - A)", true, false);
            AddCompareRow(tbl, 1, "Số tiền vay", LoanCalculator.FormatVndWithUnit(a.PrincipalVnd), LoanCalculator.FormatVndWithUnit(b.PrincipalVnd), FormatSignedVnd(b.PrincipalVnd - a.PrincipalVnd), false, false);
            AddCompareRow(tbl, 2, "Hình thức tính", LoanCalculator.GetMethodName(a.Request.Method), LoanCalculator.GetMethodName(b.Request.Method), "—", false, false);
            AddCompareRow(tbl, 3, "Lãi suất", AdvisoryExporter.BuildRateSummary(a), AdvisoryExporter.BuildRateSummary(b), "—", false, false);
            AddCompareRow(tbl, 4, "Kỳ hạn / Ân hạn", a.TotalMonths + " th" + (a.EffectiveGraceMonths > 0 ? " (ÂH " + a.EffectiveGraceMonths + ")" : ""), b.TotalMonths + " th" + (b.EffectiveGraceMonths > 0 ? " (ÂH " + b.EffectiveGraceMonths + ")" : ""), (b.TotalMonths - a.TotalMonths).ToString("+#;-#;0") + " tháng", false, false);
            AddCompareRow(tbl, 5, "Trả tháng đầu", LoanCalculator.FormatVndWithUnit(a.FirstMonthPayment), LoanCalculator.FormatVndWithUnit(b.FirstMonthPayment), FormatSignedVnd(b.FirstMonthPayment - a.FirstMonthPayment), false, false);
            AddCompareRow(tbl, 6, "Kỳ trả cao nhất", LoanCalculator.FormatVndWithUnit(a.MaxMonthlyPayment), LoanCalculator.FormatVndWithUnit(b.MaxMonthlyPayment), FormatSignedVnd(b.MaxMonthlyPayment - a.MaxMonthlyPayment), false, false);
            AddCompareRow(tbl, 7, "Tổng tiền lãi", LoanCalculator.FormatVndWithUnit(a.TotalInterest), LoanCalculator.FormatVndWithUnit(b.TotalInterest), FormatSignedVnd(b.TotalInterest - a.TotalInterest), false, true);
            AddCompareRow(tbl, 8, "Tổng gốc + lãi", LoanCalculator.FormatVndWithUnit(a.TotalPayment), LoanCalculator.FormatVndWithUnit(b.TotalPayment), FormatSignedVnd(b.TotalPayment - a.TotalPayment), false, true);

            Border tblWrap = new Border
            {
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Child = tbl,
                Margin = new Thickness(0, 0, 0, 12)
            };
            sp.Children.Add(tblWrap);

            // Executive verdict banner
            decimal diffInt = b.TotalInterest - a.TotalInterest;
            string verdict;
            Color vBg, vFg;
            if (Math.Abs(diffInt) < 1m)
            {
                verdict = "Hai phương án có tổng tiền lãi tương đương nhau.";
                vBg = Color.FromRgb(0xF1, 0xF5, 0xF9);
                vFg = Color.FromRgb(0x33, 0x41, 0x55);
            }
            else if (diffInt > 0)
            {
                verdict = "Kết luận: Phương án A tiết kiệm hơn Phương án B là " + LoanCalculator.FormatVndWithUnit(diffInt) + " tiền lãi.";
                vBg = Color.FromRgb(0xEC, 0xFD, 0xF5);
                vFg = Color.FromRgb(0x06, 0x5F, 0x46);
            }
            else
            {
                verdict = "Kết luận: Phương án B (hiện tại) tiết kiệm hơn Phương án A là " + LoanCalculator.FormatVndWithUnit(-diffInt) + " tiền lãi.";
                vBg = Color.FromRgb(0xEF, 0xF6, 0xFF);
                vFg = Color.FromRgb(0x1E, 0x40, 0xAF);
            }

            Border verdictBox = new Border
            {
                Background = new SolidColorBrush(vBg),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 10),
                Child = new TextBlock { Text = verdict, FontSize = 13, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(vFg), TextWrapping = TextWrapping.Wrap }
            };
            sp.Children.Add(verdictBox);

            Button btnCopyCmp = new Button
            {
                Content = "Sao chép bảng so sánh gửi khách (Zalo)",
                Padding = new Thickness(14, 8, 14, 8),
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Background = new SolidColorBrush(Color.FromRgb(0x02, 0x84, 0xC7)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Right,
                Cursor = Cursors.Hand
            };
            btnCopyCmp.Click += delegate
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("📊 SO SÁNH 2 PHƯƠNG ÁN VAY VỐN");
                sb.AppendLine("──────────────────────");
                sb.AppendLine("▸ PHƯƠNG ÁN A: " + LoanCalculator.FormatVndWithUnit(a.PrincipalVnd) + " | " + a.TotalMonths + " tháng | " + AdvisoryExporter.BuildRateSummary(a));
                sb.AppendLine("  • Trả tháng đầu: " + LoanCalculator.FormatVndWithUnit(a.FirstMonthPayment) + " | Cao nhất: " + LoanCalculator.FormatVndWithUnit(a.MaxMonthlyPayment));
                sb.AppendLine("  • Tổng lãi: " + LoanCalculator.FormatVndWithUnit(a.TotalInterest) + " | Tổng trả: " + LoanCalculator.FormatVndWithUnit(a.TotalPayment));
                sb.AppendLine("▸ PHƯƠNG ÁN B: " + LoanCalculator.FormatVndWithUnit(b.PrincipalVnd) + " | " + b.TotalMonths + " tháng | " + AdvisoryExporter.BuildRateSummary(b));
                sb.AppendLine("  • Trả tháng đầu: " + LoanCalculator.FormatVndWithUnit(b.FirstMonthPayment) + " | Cao nhất: " + LoanCalculator.FormatVndWithUnit(b.MaxMonthlyPayment));
                sb.AppendLine("  • Tổng lãi: " + LoanCalculator.FormatVndWithUnit(b.TotalInterest) + " | Tổng trả: " + LoanCalculator.FormatVndWithUnit(b.TotalPayment));
                sb.AppendLine("──────────────────────");
                sb.AppendLine("✅ " + verdict);
                Clipboard.SetText(sb.ToString());
                MessageBox.Show(this, "Đã sao chép bảng so sánh vào Clipboard!", "Sao chép thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            };
            sp.Children.Add(btnCopyCmp);

            tab.Content = sp;
            return tab;
        }

        private void AddCompareRow(Grid tbl, int rowIndex, string c0, string c1, string c2, string c3, bool isHeader, bool highlight)
        {
            tbl.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Brush bg = isHeader
                ? new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0))
                : (highlight ? new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC)) : (rowIndex % 2 == 0 ? Brushes.White : new SolidColorBrush(Color.FromRgb(0xFB, 0xFC, 0xFE))));
            Brush fg = isHeader ? Brushes.White : new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B));
            FontWeight fw = (isHeader || highlight) ? FontWeights.Bold : FontWeights.Normal;

            string[] vals = new string[] { c0, c1, c2, c3 };
            for (int col = 0; col < 4; col++)
            {
                Border cell = new Border
                {
                    Background = bg,
                    BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(9, 7, 9, 7)
                };
                TextBlock tb = new TextBlock
                {
                    Text = vals[col],
                    Foreground = fg,
                    FontWeight = (col == 0 && !isHeader) ? FontWeights.SemiBold : fw,
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = col == 0 ? TextAlignment.Left : TextAlignment.Right
                };
                cell.Child = tb;
                Grid.SetRow(cell, rowIndex);
                Grid.SetColumn(cell, col);
                tbl.Children.Add(cell);
            }
        }

        private string FormatSignedVnd(decimal diff)
        {
            decimal rounded = Math.Round(diff, 0, MidpointRounding.AwayFromZero);
            if (rounded == 0m) return "0 đ";
            return (rounded > 0 ? "+" : "-") + LoanCalculator.FormatVndWithUnit(Math.Abs(rounded));
        }

        private void RecalcDtiLtv()
        {
            if (_lblDtiValue == null) return;
            decimal peakPay = (_currentLoan != null && _currentLoan.IsValid) ? _currentLoan.MaxMonthlyPayment : 0m;
            decimal loanAmt = (_currentLoan != null && _currentLoan.IsValid) ? _currentLoan.PrincipalVnd : 0m;

            decimal income = ParseNumber(_txtIncome.Text);
            decimal otherDebt = ParseNumber(_txtOtherDebt.Text);
            decimal collateral = ParseNumber(_txtCollateral.Text);

            if (income > 0m)
            {
                decimal totalDebt = peakPay + otherDebt;
                decimal dti = (totalDebt / income) * 100m;
                decimal remaining = income - totalDebt;
                _lblDtiValue.Text = LoanCalculator.FormatPercent(dti);
                _lblRemainingIncome.Text = "Thu nhập còn lại sau trả nợ: " + LoanCalculator.FormatVndWithUnit(remaining) + "/tháng";

                if (dti <= 50m)
                {
                    SetBadge(_badgeDti, _lblDtiStatus, _lblDtiValue, "AN TOÀN — Đạt chuẩn phê duyệt", Color.FromRgb(0xDC, 0xFC, 0xE7), Color.FromRgb(0x15, 0x80, 0x3D));
                }
                else if (dti <= 70m)
                {
                    SetBadge(_badgeDti, _lblDtiStatus, _lblDtiValue, "CẦN LƯU Ý — Nên bổ sung nguồn thu", Color.FromRgb(0xFE, 0xF3, 0xC7), Color.FromRgb(0xB4, 0x53, 0x09));
                }
                else
                {
                    SetBadge(_badgeDti, _lblDtiStatus, _lblDtiValue, "RỦI RO CAO — Vượt ngưỡng DTI", Color.FromRgb(0xFE, 0xE2, 0xE2), Color.FromRgb(0xB9, 0x1C, 0x1C));
                }
            }
            else
            {
                _lblDtiValue.Text = "—";
                _lblRemainingIncome.Text = "Nhập thu nhập hàng tháng để thẩm định DTI";
                SetBadge(_badgeDti, _lblDtiStatus, _lblDtiValue, "Chưa đủ dữ liệu", Color.FromRgb(0xF1, 0xF5, 0xF9), Color.FromRgb(0x47, 0x55, 0x69));
            }

            if (collateral > 0m)
            {
                decimal ltv = (loanAmt / collateral) * 100m;
                _lblLtvValue.Text = LoanCalculator.FormatPercent(ltv);
                _lblMaxLoan70.Text = "• Hạn mức tối đa 70% TSĐB: " + LoanCalculator.FormatVndWithUnit(collateral * 0.70m);
                _lblMaxLoan80.Text = "• Hạn mức tối đa 80% TSĐB: " + LoanCalculator.FormatVndWithUnit(collateral * 0.80m);

                if (ltv <= 70m)
                {
                    SetBadge(_badgeLtv, _lblLtvStatus, _lblLtvValue, "AN TOÀN — Trong hạn mức chuẩn", Color.FromRgb(0xDC, 0xFC, 0xE7), Color.FromRgb(0x15, 0x80, 0x3D));
                }
                else if (ltv <= 80m)
                {
                    SetBadge(_badgeLtv, _lblLtvStatus, _lblLtvValue, "MỨC CAO — Cần hồ sơ thu nhập tốt", Color.FromRgb(0xFE, 0xF3, 0xC7), Color.FromRgb(0xB4, 0x53, 0x09));
                }
                else
                {
                    SetBadge(_badgeLtv, _lblLtvStatus, _lblLtvValue, "VƯỢT NGƯỠNG — Cần bổ sung TSĐB", Color.FromRgb(0xFE, 0xE2, 0xE2), Color.FromRgb(0xB9, 0x1C, 0x1C));
                }
            }
            else
            {
                _lblLtvValue.Text = "—";
                _lblMaxLoan70.Text = "Nhập giá trị tài sản đảm bảo để tính LTV";
                _lblMaxLoan80.Text = "";
                SetBadge(_badgeLtv, _lblLtvStatus, _lblLtvValue, "Chưa đủ dữ liệu", Color.FromRgb(0xF1, 0xF5, 0xF9), Color.FromRgb(0x47, 0x55, 0x69));
            }
        }

        private void RecalcReverseLoan()
        {
            if (_lblRevMaxLoan == null) return;
            decimal affordable = ParseNumber(_txtAffordableMonthly.Text);
            decimal rate = ParseNumber(_txtRevRate.Text);
            int months = (int)ParseNumber(_txtRevMonths.Text);
            LoanMethod method = (LoanMethod)_cboRevMethod.SelectedIndex;

            if (affordable <= 0m || months <= 0 || months > 600 || rate < 0m || rate > 1000m)
            {
                _computedMaxPrincipal = 0m;
                _lblRevMaxLoan.Text = "0 đ";
                _lblRevTotalInterest.Text = "Nhập số tiền trả hàng tháng & kỳ hạn hợp lệ";
                _lblRevTotalPay.Text = "";
                return;
            }

            _computedMaxPrincipal = LoanCalculator.CalculateMaxLoanPrincipal(affordable, rate, true, months, method);
            LoanRequest simReq = new LoanRequest
            {
                PrincipalVnd = Math.Round(_computedMaxPrincipal, 0, MidpointRounding.AwayFromZero),
                MainRateInput = rate,
                RateIsAnnual = true,
                TermInput = months,
                TermIsYears = false,
                Method = method
            };
            LoanResult sim = LoanCalculator.Calculate(simReq);

            _lblRevMaxLoan.Text = LoanCalculator.FormatVndWithUnit(_computedMaxPrincipal);
            _lblRevTotalInterest.Text = "Tổng lãi dự kiến: " + LoanCalculator.FormatVndWithUnit(sim.TotalInterest);
            _lblRevTotalPay.Text = "Tổng gốc + lãi: " + LoanCalculator.FormatVndWithUnit(sim.TotalPayment);
        }

        private void SetBadge(Border badge, TextBlock badgeText, TextBlock bigVal, string text, Color bg, Color fg)
        {
            badge.Background = new SolidColorBrush(bg);
            badgeText.Text = text;
            badgeText.Foreground = new SolidColorBrush(fg);
            bigVal.Foreground = new SolidColorBrush(fg);
        }

        private Border CreateMetricCard()
        {
            return new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xFA, 0xFB, 0xFC)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14)
            };
        }

        private TextBox CreateInputBox(Grid parent, int col, string label, string defaultVal)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                Margin = new Thickness(0, 0, 0, 4)
            });
            TextBox tb = new TextBox
            {
                Text = defaultVal,
                Height = 32,
                Padding = new Thickness(8, 5, 8, 5),
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1))
            };
            sp.Children.Add(tb);
            Grid.SetColumn(sp, col);
            parent.Children.Add(sp);
            return tb;
        }

        private decimal ParseNumber(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 0m;
            string cleaned = s.Trim().Replace(" ", "");
            // If it contains dots used as thousand separators (multiple dots or 3 digits after dot in large money strings)
            if (cleaned.IndexOf('.') >= 0 && cleaned.IndexOf(',') < 0)
            {
                string[] parts = cleaned.Split('.');
                if (parts.Length > 2 || (parts.Length == 2 && parts[1].Length == 3 && parts[0].Length >= 1 && cleaned.Length >= 5))
                {
                    cleaned = cleaned.Replace(".", "");
                }
            }
            else
            {
                cleaned = cleaned.Replace(",", ".");
            }

            decimal val;
            if (decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out val))
                return val;
            return 0m;
        }
    }
}
