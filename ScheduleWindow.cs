using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace TinhLaiSuatVay
{
    public class ScheduleWindow : Window
    {
        private readonly LoanResult _result;
        private readonly AdvisoryMetadata _meta;
        private readonly PrepaymentPolicy _policy;
        private bool _suppressAutoTier = false;

        private DataGrid _dg;
        private TextBox _txtSettleMonth;
        private TextBox _txtPenaltyPct;
        private TextBlock _lblSettleYearTier;
        private TextBlock _lblSettleRemPrincipal;
        private TextBlock _lblSettlePenalty;
        private TextBlock _lblSettlePayoff;
        private TextBlock _lblSettleSavings;

        private TextBox _txtBankName;
        private TextBox _txtCustomerName;
        private TextBox _txtOfficerName;
        private TextBox _txtOfficerPhone;
        private TextBox _txtUpfrontFee;

        public ScheduleWindow(LoanResult result, AdvisoryMetadata sharedMeta, PrepaymentPolicy policy)
        {
            _result = result;
            _meta = sharedMeta ?? new AdvisoryMetadata();
            _policy = policy ?? new PrepaymentPolicy();

            Title = "Lịch trả nợ chi tiết & Tất toán trước hạn";
            Width = 960;
            Height = 680;
            MinWidth = 760;
            MinHeight = 540;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
            FontFamily = new FontFamily("Segoe UI");

            BuildUi();
            UpdateEarlySettlement();
        }

        private void BuildUi()
        {
            Grid root = new Grid();
            root.Margin = new Thickness(14);
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Summary
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // DataGrid
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Early settlement simulator
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Customer / Officer info + export

            // 1. Summary card
            Border summaryCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE5, 0xE9)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 0, 0, 10)
            };

            StackPanel headerStack = new StackPanel();
            string modeLine = string.Format(
                "{0}  •  {1}  •  Giải ngân: {2} ({3})",
                LoanCalculator.GetMethodName(_result.Request.Method),
                AdvisoryExporter.BuildRateSummary(_result),
                _result.Request.DisbursementDate.ToString("dd/MM/yyyy"),
                _result.Request.UseActual365 ? "Ngày thực tế / 365" : "Chuẩn tháng / 12");
            headerStack.Children.Add(new TextBlock
            {
                Text = modeLine,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                Margin = new Thickness(0, 0, 0, 8),
                TextWrapping = TextWrapping.Wrap
            });

            Grid sumGrid = new Grid();
            for (int i = 0; i < 4; i++)
                sumGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            AddSummaryStat(sumGrid, 0, "SỐ TIỀN VAY", LoanCalculator.FormatVndWithUnit(_result.PrincipalVnd), Color.FromRgb(0x11, 0x18, 0x27));
            AddSummaryStat(sumGrid, 1, "KỲ TRẢ CAO NHẤT", LoanCalculator.FormatVndWithUnit(_result.MaxMonthlyPayment), Color.FromRgb(0x0F, 0x76, 0x6E));
            AddSummaryStat(sumGrid, 2, "TỔNG TIỀN LÃI", LoanCalculator.FormatVndWithUnit(_result.TotalInterest), Color.FromRgb(0xC2, 0x41, 0x0C));
            AddSummaryStat(sumGrid, 3, "TỔNG GỐC + LÃI", LoanCalculator.FormatVndWithUnit(_result.TotalPayment), Color.FromRgb(0x00, 0x67, 0xC0));

            headerStack.Children.Add(sumGrid);
            summaryCard.Child = headerStack;
            Grid.SetRow(summaryCard, 0);
            root.Children.Add(summaryCard);

            // 2. DataGrid card
            Border gridCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE5, 0xE9)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(4),
                Margin = new Thickness(0, 0, 0, 10)
            };

            _dg = new DataGrid
            {
                AutoGenerateColumns = false,
                IsReadOnly = true,
                CanUserAddRows = false,
                CanUserDeleteRows = false,
                CanUserReorderColumns = false,
                CanUserSortColumns = false,
                SelectionMode = DataGridSelectionMode.Single,
                HeadersVisibility = DataGridHeadersVisibility.Column,
                GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
                HorizontalGridLinesBrush = new SolidColorBrush(Color.FromRgb(0xEE, 0xF0, 0xF3)),
                AlternatingRowBackground = new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC)),
                RowBackground = Brushes.White,
                BorderThickness = new Thickness(0),
                Background = Brushes.White,
                RowHeight = 30,
                ColumnHeaderHeight = 34,
                FontSize = 12.5,
                ItemsSource = _result.Schedule
            };
            _dg.SelectionChanged += delegate
            {
                ScheduleRow sel = _dg.SelectedItem as ScheduleRow;
                if (sel != null && sel.Month < _result.TotalMonths)
                {
                    _txtSettleMonth.Text = sel.Month.ToString(CultureInfo.InvariantCulture);
                }
            };

            Style headerStyle = new Style(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader));
            headerStyle.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0xF1, 0xF5, 0xF9))));
            headerStyle.Setters.Add(new Setter(Control.ForegroundProperty, new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55))));
            headerStyle.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.SemiBold));
            headerStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 0, 8, 0)));
            headerStyle.Setters.Add(new Setter(Control.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0))));
            headerStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0, 0, 0, 1)));
            headerStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Right));
            _dg.ColumnHeaderStyle = headerStyle;

            Style leftHeaderStyle = new Style(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader), headerStyle);
            leftHeaderStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));

            Style rightCell = new Style(typeof(TextBlock));
            rightCell.Setters.Add(new Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right));
            rightCell.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
            rightCell.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(6, 0, 8, 0)));

            Style leftCell = new Style(typeof(TextBlock));
            leftCell.Setters.Add(new Setter(TextBlock.TextAlignmentProperty, TextAlignment.Left));
            leftCell.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
            leftCell.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(8, 0, 6, 0)));

            Style boldLeftCell = new Style(typeof(TextBlock), leftCell);
            boldLeftCell.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.SemiBold));

            Style boldRightCell = new Style(typeof(TextBlock), rightCell);
            boldRightCell.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.SemiBold));
            boldRightCell.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0))));

            Style interestCell = new Style(typeof(TextBlock), rightCell);
            interestCell.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(0xC2, 0x41, 0x0C))));

            _dg.Columns.Add(new DataGridTextColumn { Header = "Kỳ", Binding = new Binding("MonthText"), Width = new DataGridLength(64), HeaderStyle = leftHeaderStyle, ElementStyle = boldLeftCell });
            _dg.Columns.Add(new DataGridTextColumn { Header = "Ngày trả", Binding = new Binding("DueDateText"), Width = new DataGridLength(86), HeaderStyle = leftHeaderStyle, ElementStyle = leftCell });
            _dg.Columns.Add(new DataGridTextColumn { Header = "Lãi suất", Binding = new Binding("RateText"), Width = new DataGridLength(88), ElementStyle = rightCell });
            _dg.Columns.Add(new DataGridTextColumn { Header = "Dư nợ đầu kỳ", Binding = new Binding("OpeningText"), Width = new DataGridLength(1, DataGridLengthUnitType.Star), ElementStyle = rightCell });
            _dg.Columns.Add(new DataGridTextColumn { Header = "Tiền gốc", Binding = new Binding("PrincipalText"), Width = new DataGridLength(0.95, DataGridLengthUnitType.Star), ElementStyle = rightCell });
            _dg.Columns.Add(new DataGridTextColumn { Header = "Tiền lãi", Binding = new Binding("InterestText"), Width = new DataGridLength(0.9, DataGridLengthUnitType.Star), ElementStyle = interestCell });
            _dg.Columns.Add(new DataGridTextColumn { Header = "Tổng trả", Binding = new Binding("TotalText"), Width = new DataGridLength(1, DataGridLengthUnitType.Star), ElementStyle = boldRightCell });
            _dg.Columns.Add(new DataGridTextColumn { Header = "Dư nợ cuối", Binding = new Binding("ClosingText"), Width = new DataGridLength(1, DataGridLengthUnitType.Star), ElementStyle = rightCell });

            gridCard.Child = _dg;
            Grid.SetRow(gridCard, 1);
            root.Children.Add(gridCard);

            // 3. Early Settlement Simulator Card
            Border esCard = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xFB, 0xEB)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xFD, 0xE6, 0x8A)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 9, 12, 9),
                Margin = new Thickness(0, 0, 0, 10)
            };

            StackPanel esWrap = new StackPanel();
            DockPanel esTop = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
            TextBlock esTitle = new TextBlock
            {
                Text = "Mô phỏng tất toán trước hạn (tự áp dụng biểu phí theo từng năm vay):",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x92, 0x40, 0x0E)),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(esTitle, Dock.Left);
            esTop.Children.Add(esTitle);

            StackPanel esInputs = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            _lblSettleYearTier = new TextBlock
            {
                Text = "",
                FontSize = 11.2,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x5A, 0x9E)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            esInputs.Children.Add(_lblSettleYearTier);

            esInputs.Children.Add(new TextBlock { Text = "Tại kỳ:", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
            int defaultSettle = Math.Max(1, Math.Min(_result.TotalMonths - 1, _result.TotalMonths / 2));
            decimal defaultPct = _policy.GetPenaltyPercentForMonth(defaultSettle);
            _txtSettleMonth = new TextBox
            {
                Text = defaultSettle.ToString(CultureInfo.InvariantCulture),
                Width = 46,
                Height = 25,
                Padding = new Thickness(4, 2, 4, 2),
                TextAlignment = TextAlignment.Center,
                FontWeight = FontWeights.SemiBold
            };
            _txtSettleMonth.TextChanged += delegate { OnSettleMonthChanged(); };
            esInputs.Children.Add(_txtSettleMonth);

            esInputs.Children.Add(new TextBlock { Text = "Phí phạt (%):", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 4, 0) });
            _txtPenaltyPct = new TextBox
            {
                Text = defaultPct.ToString("0.##", CultureInfo.InvariantCulture),
                Width = 44,
                Height = 25,
                Padding = new Thickness(4, 2, 4, 2),
                TextAlignment = TextAlignment.Center,
                FontWeight = FontWeights.SemiBold
            };
            _txtPenaltyPct.TextChanged += delegate { UpdateEarlySettlement(); };
            esInputs.Children.Add(_txtPenaltyPct);

            string[] presets = new string[] { "0", "1", "2", "3" };
            for (int i = 0; i < presets.Length; i++)
            {
                string val = presets[i];
                Button pb = new Button
                {
                    Content = val + "%",
                    FontSize = 11,
                    Padding = new Thickness(6, 2, 6, 2),
                    Margin = new Thickness(4, 0, 0, 0),
                    Background = Brushes.White,
                    BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0x77, 0x06)),
                    BorderThickness = new Thickness(1),
                    Cursor = Cursors.Hand
                };
                pb.Click += delegate { _txtPenaltyPct.Text = val; };
                esInputs.Children.Add(pb);
            }
            DockPanel.SetDock(esInputs, Dock.Right);
            esTop.Children.Add(esInputs);
            esWrap.Children.Add(esTop);

            Grid esRes = new Grid();
            for (int i = 0; i < 4; i++)
                esRes.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _lblSettleRemPrincipal = AddEsStat(esRes, 0, "Dư nợ gốc còn lại", Color.FromRgb(0x11, 0x18, 0x27));
            _lblSettlePenalty = AddEsStat(esRes, 1, "Phí phạt trả trước", Color.FromRgb(0xB4, 0x53, 0x09));
            _lblSettlePayoff = AddEsStat(esRes, 2, "Tổng cần nộp tất toán", Color.FromRgb(0x00, 0x67, 0xC0));
            _lblSettleSavings = AddEsStat(esRes, 3, "Tiết kiệm ròng so với vay hết kỳ", Color.FromRgb(0x15, 0x80, 0x3D));

            esWrap.Children.Add(esRes);
            esCard.Child = esWrap;
            Grid.SetRow(esCard, 2);
            root.Children.Add(esCard);

            // 4. Customer/Officer Metadata & Action Bar
            Border exportCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE5, 0xE9)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10)
            };

            StackPanel expStack = new StackPanel();
            Grid metaGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            for (int i = 0; i < 5; i++)
                metaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _txtBankName = AddMetaField(metaGrid, 0, "Ngân hàng / Chi nhánh", _meta.BankName ?? "");
            _txtCustomerName = AddMetaField(metaGrid, 1, "Tên khách hàng", _meta.CustomerName ?? "");
            _txtOfficerName = AddMetaField(metaGrid, 2, "Cán bộ tín dụng", _meta.OfficerName ?? "");
            _txtOfficerPhone = AddMetaField(metaGrid, 3, "SĐT liên hệ", _meta.OfficerPhone ?? "");
            _txtUpfrontFee = AddMetaField(metaGrid, 4, "Phí HS / Bảo hiểm (VNĐ)", _meta.UpfrontFeeVnd > 0 ? Math.Round(_meta.UpfrontFeeVnd, 0).ToString(CultureInfo.InvariantCulture) : "0");
            expStack.Children.Add(metaGrid);

            DockPanel footer = new DockPanel();
            TextBlock note = new TextBlock
            {
                Text = "(ƯĐ): Lãi ưu đãi  •  (ÂH): Ân hạn gốc  •  Đơn vị: VNĐ",
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(note, Dock.Left);
            footer.Children.Add(note);

            StackPanel btnBar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

            Button btnZalo = CreateFlatButton("Chép gửi Zalo", Color.FromRgb(0x02, 0x84, 0xC7), Brushes.White);
            btnZalo.Margin = new Thickness(0, 0, 8, 0);
            btnZalo.Click += OnCopyZalo;

            Button btnPrint = CreateFlatButton("In Phiếu Tư Vấn / PDF", Color.FromRgb(0x00, 0x67, 0xC0), Brushes.White);
            btnPrint.Margin = new Thickness(0, 0, 8, 0);
            btnPrint.Click += OnPrintAdvisory;

            Button btnCsv = CreateFlatButton("Xuất Excel (.csv)", Color.FromRgb(0x0F, 0x76, 0x6E), Brushes.White);
            btnCsv.Margin = new Thickness(0, 0, 8, 0);
            btnCsv.Click += OnExportCsv;

            Button btnClose = CreateFlatButton("Đóng", Colors.White, new SolidColorBrush(Color.FromRgb(0x1F, 0x29, 0x37)));
            btnClose.BorderBrush = new SolidColorBrush(Color.FromRgb(0xD1, 0xD5, 0xDB));
            btnClose.BorderThickness = new Thickness(1);
            btnClose.Click += delegate { SaveMetadata(); Close(); };

            btnBar.Children.Add(btnZalo);
            btnBar.Children.Add(btnPrint);
            btnBar.Children.Add(btnCsv);
            btnBar.Children.Add(btnClose);
            DockPanel.SetDock(btnBar, Dock.Right);
            footer.Children.Add(btnBar);

            expStack.Children.Add(footer);
            exportCard.Child = expStack;
            Grid.SetRow(exportCard, 3);
            root.Children.Add(exportCard);

            Content = root;
        }

        private TextBox AddMetaField(Grid grid, int col, string label, string value)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, col < 4 ? 8 : 0, 0) };
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                Margin = new Thickness(0, 0, 0, 2)
            });
            TextBox tb = new TextBox
            {
                Text = value,
                Height = 27,
                Padding = new Thickness(6, 3, 6, 3),
                FontSize = 12,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1))
            };
            sp.Children.Add(tb);
            Grid.SetColumn(sp, col);
            grid.Children.Add(sp);
            return tb;
        }

        private void SaveMetadata()
        {
            _meta.BankName = _txtBankName.Text;
            _meta.CustomerName = _txtCustomerName.Text;
            _meta.OfficerName = _txtOfficerName.Text;
            _meta.OfficerPhone = _txtOfficerPhone.Text;

            string rawFee = (_txtUpfrontFee.Text ?? "").Replace(".", "").Replace(",", "").Trim();
            decimal fee;
            _meta.UpfrontFeeVnd = decimal.TryParse(rawFee, NumberStyles.Number, CultureInfo.InvariantCulture, out fee) && fee > 0 ? fee : 0m;
        }

        private void OnSettleMonthChanged()
        {
            int month;
            if (int.TryParse((_txtSettleMonth.Text ?? "").Trim(), out month) && month >= 1 && month < _result.TotalMonths)
            {
                decimal tierPct = _policy.GetPenaltyPercentForMonth(month);
                _suppressAutoTier = true;
                _txtPenaltyPct.Text = tierPct.ToString("0.##", CultureInfo.InvariantCulture);
                _suppressAutoTier = false;
            }
            UpdateEarlySettlement();
        }

        private void UpdateEarlySettlement()
        {
            if (_lblSettleRemPrincipal == null || _suppressAutoTier) return;

            int month;
            decimal pct;
            string rawPct = (_txtPenaltyPct.Text ?? "0").Replace(",", ".").Trim();
            if (!int.TryParse((_txtSettleMonth.Text ?? "").Trim(), out month) ||
                !decimal.TryParse(rawPct, NumberStyles.Number, CultureInfo.InvariantCulture, out pct))
            {
                if (_lblSettleYearTier != null) _lblSettleYearTier.Text = "";
                _lblSettleRemPrincipal.Text = "—";
                _lblSettlePenalty.Text = "—";
                _lblSettlePayoff.Text = "Nhập kỳ & phí hợp lệ";
                _lblSettleSavings.Text = "—";
                return;
            }

            if (_lblSettleYearTier != null)
            {
                int yr = PrepaymentPolicy.GetLoanYear(month);
                _lblSettleYearTier.Text = string.Format("[Năm {0}]", yr);
            }

            EarlySettlementResult es = LoanCalculator.CalculateEarlySettlement(_result, month, pct, _policy.MinPenaltyFeeVnd);
            if (!es.IsValid)
            {
                _lblSettleRemPrincipal.Text = "—";
                _lblSettlePenalty.Text = "—";
                _lblSettlePayoff.Text = es.ErrorMessage;
                _lblSettleSavings.Text = "—";
                return;
            }

            _lblSettleRemPrincipal.Text = LoanCalculator.FormatVndWithUnit(es.RemainingPrincipal);
            _lblSettlePenalty.Text = LoanCalculator.FormatVndWithUnit(es.PenaltyFee);
            _lblSettlePayoff.Text = LoanCalculator.FormatVndWithUnit(es.TotalPayoffNeeded);
            if (es.NetSavings >= 0)
            {
                _lblSettleSavings.Text = "+" + LoanCalculator.FormatVndWithUnit(es.NetSavings);
                _lblSettleSavings.Foreground = new SolidColorBrush(Color.FromRgb(0x15, 0x80, 0x3D));
            }
            else
            {
                _lblSettleSavings.Text = LoanCalculator.FormatVndWithUnit(es.NetSavings) + " (Lỗ phí)";
                _lblSettleSavings.Foreground = new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26));
            }
        }

        private TextBlock AddEsStat(Grid parent, int col, string label, Color valColor)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 10.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x78, 0x35, 0x0F))
            });
            TextBlock val = new TextBlock
            {
                Text = "0 đ",
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(valColor),
                Margin = new Thickness(0, 1, 0, 0)
            };
            sp.Children.Add(val);
            Grid.SetColumn(sp, col);
            parent.Children.Add(sp);
            return val;
        }

        private void AddSummaryStat(Grid parent, int col, string label, string value, Color valueColor)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B))
            });
            sp.Children.Add(new TextBlock
            {
                Text = value,
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(valueColor),
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(sp, col);
            parent.Children.Add(sp);
        }

        private Button CreateFlatButton(string text, Color bg, Brush fg)
        {
            Button b = new Button
            {
                Content = text,
                Padding = new Thickness(13, 7, 13, 7),
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Background = new SolidColorBrush(bg),
                Foreground = fg,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(cp);
            tpl.VisualTree = border;
            b.Template = tpl;
            return b;
        }

        private void OnCopyZalo(object sender, RoutedEventArgs e)
        {
            SaveMetadata();
            try
            {
                Clipboard.SetText(AdvisoryExporter.BuildZaloText(_result, _meta));
                MessageBox.Show(this, "Đã sao chép bảng tư vấn chuẩn Zalo vào Clipboard!", "Sao chép thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Không thể sao chép: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnPrintAdvisory(object sender, RoutedEventArgs e)
        {
            SaveMetadata();
            try
            {
                string filePath = Path.Combine(Path.GetTempPath(), "PhieuTuVanVay_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".html");
                AdvisoryExporter.ExportPrintableHtml(filePath, _result, _meta);
                Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Không thể tạo phiếu tư vấn: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnExportCsv(object sender, RoutedEventArgs e)
        {
            SaveMetadata();
            SaveFileDialog dlg = new SaveFileDialog
            {
                Title = "Xuất lịch trả nợ sang Excel (CSV)",
                Filter = "File Excel CSV (*.csv)|*.csv",
                FileName = "LichTraNo_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv"
            };
            if (dlg.ShowDialog(this) == true)
            {
                try
                {
                    AdvisoryExporter.ExportCsv(dlg.FileName, _result, _meta);
                    MessageBox.Show(this, "Đã xuất file Excel (.csv) thành công!\n" + dlg.FileName, "Xuất Excel", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Không thể lưu file: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
