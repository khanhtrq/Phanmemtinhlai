using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace TinhLaiSuatVay
{
    public class PresentationWindow : Window
    {
        private readonly LoanResult _result;
        private readonly CustomerProfile _customer;
        private readonly AdvisoryMetadata _meta;
        private readonly Action _openFullSchedule;

        public PresentationWindow(
            LoanResult result,
            CustomerProfile customer,
            AdvisoryMetadata meta,
            Action openFullSchedule)
        {
            _result = result;
            _customer = customer;
            _meta = meta ?? new AdvisoryMetadata();
            _openFullSchedule = openFullSchedule;

            string custTitle = _customer != null ? _customer.DisplayName : "Quý Khách hàng";
            Title = "Trình bày Phương án Vay vốn — " + custTitle;
            Width = 940;
            Height = 650;
            MinWidth = 780;
            MinHeight = 560;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = new SolidColorBrush(Color.FromRgb(0xF1, 0xF5, 0xF9));
            FontFamily = new FontFamily("Segoe UI");

            BuildUi();
        }

        private void BuildUi()
        {
            Grid root = new Grid { Margin = new Thickness(18) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: Executive Banner
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1: 4 Hero KPIs
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 2: Visual Ratio Bar
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 3: Terms + Preview table
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 4: Action Footer

            // 0. Executive Personalized Banner
            LinearGradientBrush bannerGrad = new LinearGradientBrush(
                Color.FromRgb(0x00, 0x4E, 0x92),
                Color.FromRgb(0x00, 0x72, 0xCE),
                new Point(0, 0),
                new Point(1, 1));

            Border banner = new Border
            {
                Background = bannerGrad,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(20, 16, 20, 16),
                Margin = new Thickness(0, 0, 0, 14)
            };

            DockPanel bannerDock = new DockPanel();

            StackPanel rightDate = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            rightDate.Children.Add(new TextBlock
            {
                Text = "NGÀY TƯ VẤN",
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xBF, 0xDB, 0xFE)),
                TextAlignment = TextAlignment.Right
            });
            rightDate.Children.Add(new TextBlock
            {
                Text = DateTime.Now.ToString("dd/MM/yyyy"),
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Right
            });
            if (!string.IsNullOrWhiteSpace(_meta.OfficerName))
            {
                rightDate.Children.Add(new TextBlock
                {
                    Text = "TVV: " + _meta.OfficerName + (string.IsNullOrWhiteSpace(_meta.OfficerPhone) ? "" : " • " + _meta.OfficerPhone),
                    FontSize = 11.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(0xE0, 0xF2, 0xFE)),
                    TextAlignment = TextAlignment.Right,
                    Margin = new Thickness(0, 3, 0, 0)
                });
            }
            DockPanel.SetDock(rightDate, Dock.Right);
            bannerDock.Children.Add(rightDate);

            StackPanel leftTitles = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            string bankHeader = !string.IsNullOrWhiteSpace(_meta.BankName)
                ? _meta.BankName.Trim().ToUpper()
                : "PHƯƠNG ÁN TƯ VẤN TÍN DỤNG CÁ NHÂN";
            leftTitles.Children.Add(new TextBlock
            {
                Text = bankHeader,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xBA, 0xE6, 0xFD))
            });

            string greeting = _customer != null
                ? ("Kính gửi: " + _customer.DisplayName)
                : "BẢNG DỰ TÍNH PHƯƠNG ÁN VAY VỐN";
            leftTitles.Children.Add(new TextBlock
            {
                Text = greeting,
                FontSize = 23,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 2, 0, 3)
            });

            string subInfo = LoanCalculator.GetMethodName(_result.Request.Method);
            if (_customer != null)
            {
                if (!string.IsNullOrWhiteSpace(_customer.LoanPurpose))
                    subInfo = "Mục đích: " + _customer.LoanPurpose + "  •  " + subInfo;
                if (!string.IsNullOrWhiteSpace(_customer.Phone))
                    subInfo += "  •  SĐT: " + _customer.Phone;
            }
            leftTitles.Children.Add(new TextBlock
            {
                Text = subInfo,
                FontSize = 12.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0xE0, 0xF2, 0xFE))
            });
            bannerDock.Children.Add(leftTitles);
            banner.Child = bannerDock;

            Grid.SetRow(banner, 0);
            root.Children.Add(banner);

            // 1. 4 Hero KPI Cards
            Grid kpis = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            for (int i = 0; i < 4; i++)
                kpis.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            string payLabel = _result.EffectiveGraceMonths > 0
                ? "TRẢ THÁNG ĐẦU (ÂN HẠN)"
                : (_result.Request.Method == LoanMethod.ReducingBalance ? "TRẢ THÁNG ĐẦU TIÊN" : "TRẢ MỖI THÁNG");
            string paySub = _result.EffectivePromoMonths > 0 && _result.EffectivePromoMonths < _result.TotalMonths
                ? ("Sau ưu đãi: " + LoanCalculator.FormatVndWithUnit(_result.PostPromoPayment))
                : (_result.Request.Method == LoanMethod.ReducingBalance
                    ? ("Tháng cuối: " + LoanCalculator.FormatVndWithUnit(_result.LastMonthPayment))
                    : ("Kỳ hạn: " + _result.TotalMonths + " tháng"));

            AddHeroCard(kpis, 0, "SỐ TIỀN VAY", LoanCalculator.FormatVndWithUnit(_result.PrincipalVnd),
                _result.TotalMonths + " tháng" + (_result.TotalMonths % 12 == 0 ? " (" + (_result.TotalMonths / 12) + " năm)" : ""),
                Color.FromRgb(0x0F, 0x17, 0x2A));
            AddHeroCard(kpis, 1, payLabel, LoanCalculator.FormatVndWithUnit(_result.FirstMonthPayment),
                paySub, Color.FromRgb(0x0F, 0x76, 0x6E));
            AddHeroCard(kpis, 2, "TỔNG TIỀN LÃI DỰ KIẾN", LoanCalculator.FormatVndWithUnit(_result.TotalInterest),
                "Kỳ cao nhất: " + LoanCalculator.FormatVndWithUnit(_result.MaxMonthlyPayment),
                Color.FromRgb(0xC2, 0x41, 0x0C));
            AddHeroCard(kpis, 3, "TỔNG GỐC + LÃI", LoanCalculator.FormatVndWithUnit(_result.TotalPayment),
                "Lãi suất: " + AdvisoryExporter.BuildRateSummary(_result),
                Color.FromRgb(0x00, 0x67, 0xC0));

            Grid.SetRow(kpis, 1);
            root.Children.Add(kpis);

            // 2. Visual Principal vs Interest Breakdown Bar
            Border chartCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 11, 16, 11),
                Margin = new Thickness(0, 0, 0, 12)
            };

            double principalRatio = _result.TotalPayment > 0m
                ? (double)(_result.PrincipalVnd / _result.TotalPayment)
                : 1.0;
            double interestRatio = Math.Max(0.0, 1.0 - principalRatio);

            StackPanel chartStack = new StackPanel();
            DockPanel chartTop = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            chartTop.Children.Add(new TextBlock
            {
                Text = "CƠ CẤU TỔNG SỐ TIỀN PHẢI TRẢ (GỐC VS LÃI)",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69))
            });
            TextBlock ratioLegend = new TextBlock
            {
                Text = string.Format(CultureInfo.InvariantCulture,
                    "Tiền gốc: {0:0.#}% ({1})   •   Tiền lãi: {2:0.#}% ({3})",
                    principalRatio * 100.0, LoanCalculator.FormatVndWithUnit(_result.PrincipalVnd),
                    interestRatio * 100.0, LoanCalculator.FormatVndWithUnit(_result.TotalInterest)),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                TextAlignment = TextAlignment.Right
            };
            DockPanel.SetDock(ratioLegend, Dock.Right);
            chartTop.Children.Add(ratioLegend);
            chartStack.Children.Add(chartTop);

            Grid barGrid = new Grid { Height = 16 };
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.02, principalRatio), GridUnitType.Star) });
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.001, interestRatio), GridUnitType.Star) });

            Border barPrincipal = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                CornerRadius = interestRatio > 0.002 ? new CornerRadius(5, 0, 0, 5) : new CornerRadius(5)
            };
            Grid.SetColumn(barPrincipal, 0);

            Border barInterest = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xEA, 0x58, 0x0C)),
                CornerRadius = new CornerRadius(0, 5, 5, 0)
            };
            Grid.SetColumn(barInterest, 1);

            barGrid.Children.Add(barPrincipal);
            if (interestRatio > 0.002) barGrid.Children.Add(barInterest);
            chartStack.Children.Add(barGrid);
            chartCard.Child = chartStack;

            Grid.SetRow(chartCard, 2);
            root.Children.Add(chartCard);

            // 3. Two-column Executive Details & First-months Preview
            Grid mid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.95, GridUnitType.Star) });
            mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.35, GridUnitType.Star) });

            // Left: Loan Terms Card
            Border termsCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(15, 12, 15, 12)
            };
            StackPanel tStack = new StackPanel();
            tStack.Children.Add(new TextBlock
            {
                Text = "TÓM TẮT ĐIỀU KHOẢN KHOẢN VAY",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                Margin = new Thickness(0, 0, 0, 8)
            });

            AddTermLine(tStack, "Hình thức trả nợ:", LoanCalculator.GetMethodName(_result.Request.Method));
            AddTermLine(tStack, "Lãi suất áp dụng:", AdvisoryExporter.BuildRateSummary(_result));
            AddTermLine(tStack, "Thời gian vay:", _result.TotalMonths + " tháng");
            AddTermLine(tStack, "Ân hạn nợ gốc:", _result.EffectiveGraceMonths > 0 ? (_result.EffectiveGraceMonths + " tháng đầu (chỉ trả lãi)") : "Không áp dụng");
            AddTermLine(tStack, "Ngày giải ngân dự kiến:", _result.Request.DisbursementDate.ToString("dd/MM/yyyy"));
            AddTermLine(tStack, "Quy ước tính lãi:", _result.Request.UseActual365 ? "Ngày thực tế / 365 (TT14)" : "Chuẩn tháng (/12)");
            if (_customer != null && (!string.IsNullOrWhiteSpace(_customer.CollateralDesc) || _customer.CollateralValueVnd > 0m))
            {
                string ts = string.IsNullOrWhiteSpace(_customer.CollateralDesc) ? "Tài sản đảm bảo" : _customer.CollateralDesc;
                if (_customer.CollateralValueVnd > 0m)
                {
                    decimal ltv = (_result.PrincipalVnd / _customer.CollateralValueVnd) * 100m;
                    ts += " (" + LoanCalculator.FormatVndWithUnit(_customer.CollateralValueVnd) + " • LTV " + LoanCalculator.FormatPercent(ltv) + ")";
                }
                AddTermLine(tStack, "Tài sản đảm bảo:", ts);
            }
            if (_customer != null && !string.IsNullOrWhiteSpace(_customer.Notes))
            {
                AddTermLine(tStack, "Ghi chú:", _customer.Notes);
            }

            termsCard.Child = tStack;
            Grid.SetColumn(termsCard, 0);
            mid.Children.Add(termsCard);

            // Right: Schedule Preview Card (key rows: first 6 months + post-promo/grace transition + last month)
            Border prevCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 12, 12, 10)
            };
            Grid prevGrid = new Grid();
            prevGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            prevGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            prevGrid.Children.Add(new TextBlock
            {
                Text = "DỰ KIẾN LỊCH TRẢ NỢ CÁC KỲ TIÊU BIỂU (ĐƠN VỊ: VNĐ)",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                Margin = new Thickness(2, 0, 0, 8)
            });

            List<ScheduleRow> previewRows = BuildHighlightRows(_result.Schedule);
            DataGrid dg = new DataGrid
            {
                AutoGenerateColumns = false,
                IsReadOnly = true,
                CanUserAddRows = false,
                CanUserSortColumns = false,
                HeadersVisibility = DataGridHeadersVisibility.Column,
                GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
                HorizontalGridLinesBrush = new SolidColorBrush(Color.FromRgb(0xEE, 0xF0, 0xF3)),
                AlternatingRowBackground = new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC)),
                RowBackground = Brushes.White,
                BorderThickness = new Thickness(0),
                Background = Brushes.White,
                RowHeight = 29,
                ColumnHeaderHeight = 32,
                FontSize = 12,
                ItemsSource = previewRows
            };

            Style rCell = new Style(typeof(TextBlock));
            rCell.Setters.Add(new Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right));
            rCell.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
            rCell.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(4, 0, 6, 0)));

            Style lCell = new Style(typeof(TextBlock));
            lCell.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.SemiBold));
            lCell.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
            lCell.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(6, 0, 4, 0)));

            Style totCell = new Style(typeof(TextBlock), rCell);
            totCell.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.Bold));
            totCell.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0))));

            dg.Columns.Add(new DataGridTextColumn { Header = "Kỳ", Binding = new Binding("MonthText"), Width = new DataGridLength(58), ElementStyle = lCell });
            dg.Columns.Add(new DataGridTextColumn { Header = "Ngày trả", Binding = new Binding("DueDateText"), Width = new DataGridLength(80) });
            dg.Columns.Add(new DataGridTextColumn { Header = "Tiền gốc", Binding = new Binding("PrincipalText"), Width = new DataGridLength(1, DataGridLengthUnitType.Star), ElementStyle = rCell });
            dg.Columns.Add(new DataGridTextColumn { Header = "Tiền lãi", Binding = new Binding("InterestText"), Width = new DataGridLength(0.9, DataGridLengthUnitType.Star), ElementStyle = rCell });
            dg.Columns.Add(new DataGridTextColumn { Header = "Tổng trả", Binding = new Binding("TotalText"), Width = new DataGridLength(1.05, DataGridLengthUnitType.Star), ElementStyle = totCell });

            Grid.SetRow(dg, 1);
            prevGrid.Children.Add(dg);
            prevCard.Child = prevGrid;

            Grid.SetColumn(prevCard, 2);
            mid.Children.Add(prevCard);

            Grid.SetRow(mid, 3);
            root.Children.Add(mid);

            // 4. Footer Bar
            DockPanel footer = new DockPanel();
            TextBlock copy = new TextBlock
            {
                Text = "© Bản quyền thuộc về Khánh Trịnh - 0919616090",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(copy, Dock.Left);
            footer.Children.Add(copy);

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

            Button btnFull = CreateBtn("Xem đủ lịch trả nợ", Color.FromRgb(0xE8, 0xF1, 0xFB), new SolidColorBrush(Color.FromRgb(0x00, 0x5A, 0x9E)));
            btnFull.Margin = new Thickness(0, 0, 8, 0);
            btnFull.Click += delegate { if (_openFullSchedule != null) _openFullSchedule(); };

            Button btnZalo = CreateBtn("Chép gửi Zalo", Color.FromRgb(0x02, 0x84, 0xC7), Brushes.White);
            btnZalo.Margin = new Thickness(0, 0, 8, 0);
            btnZalo.Click += delegate
            {
                Clipboard.SetText(AdvisoryExporter.BuildZaloText(_result, _meta));
                MessageBox.Show(this, "Đã sao chép bảng tư vấn chuẩn Zalo cho " + (_customer != null ? _customer.DisplayName : "khách hàng") + "!", "Sao chép thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            };

            Button btnPrint = CreateBtn("In Phiếu Tư Vấn / PDF", Color.FromRgb(0x00, 0x67, 0xC0), Brushes.White);
            btnPrint.Margin = new Thickness(0, 0, 8, 0);
            btnPrint.Click += delegate
            {
                try
                {
                    string filePath = Path.Combine(Path.GetTempPath(), "PhieuTuVanVay_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".html");
                    AdvisoryExporter.ExportPrintableHtml(filePath, _result, _meta);
                    Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Không thể mở phiếu in: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };

            Button btnClose = CreateBtn("Đóng", Colors.White, new SolidColorBrush(Color.FromRgb(0x1F, 0x29, 0x37)));
            btnClose.BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1));
            btnClose.BorderThickness = new Thickness(1);
            btnClose.Click += delegate { Close(); };

            btns.Children.Add(btnFull);
            btns.Children.Add(btnZalo);
            btns.Children.Add(btnPrint);
            btns.Children.Add(btnClose);
            DockPanel.SetDock(btns, Dock.Right);
            footer.Children.Add(btns);

            Grid.SetRow(footer, 4);
            root.Children.Add(footer);

            Content = root;
        }

        private List<ScheduleRow> BuildHighlightRows(List<ScheduleRow> all)
        {
            List<ScheduleRow> list = new List<ScheduleRow>();
            if (all == null || all.Count == 0) return list;
            if (all.Count <= 12) return all;

            HashSet<int> indices = new HashSet<int>();
            for (int i = 0; i < 6 && i < all.Count; i++) indices.Add(i);
            if (_result.EffectiveGraceMonths > 0 && _result.EffectiveGraceMonths < all.Count)
                indices.Add(_result.EffectiveGraceMonths);
            if (_result.EffectivePromoMonths > 0 && _result.EffectivePromoMonths < all.Count)
                indices.Add(_result.EffectivePromoMonths);
            indices.Add(all.Count / 2);
            indices.Add(all.Count - 1);

            List<int> sorted = new List<int>(indices);
            sorted.Sort();
            for (int i = 0; i < sorted.Count; i++)
                list.Add(all[sorted[i]]);
            return list;
        }

        private void AddHeroCard(Grid parent, int col, string title, string bigVal, string sub, Color valColor)
        {
            Border card = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(13, 11, 13, 11),
                Margin = new Thickness(0, 0, col < 3 ? 10 : 0, 0)
            };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 10.2,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B))
            });
            sp.Children.Add(new TextBlock
            {
                Text = bigVal,
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(valColor),
                Margin = new Thickness(0, 4, 0, 3),
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            sp.Children.Add(new TextBlock
            {
                Text = sub,
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            card.Child = sp;
            Grid.SetColumn(card, col);
            parent.Children.Add(card);
        }

        private void AddTermLine(StackPanel parent, string label, string value)
        {
            Grid g = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(132) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBlock l = new TextBlock
            {
                Text = label,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B))
            };
            TextBlock v = new TextBlock
            {
                Text = value,
                FontSize = 12.2,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x11, 0x18, 0x27)),
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(l, 0);
            Grid.SetColumn(v, 1);
            g.Children.Add(l);
            g.Children.Add(v);
            parent.Children.Add(g);
        }

        private Button CreateBtn(string text, Color bg, Brush fg)
        {
            Button b = new Button
            {
                Content = text,
                Padding = new Thickness(13, 7, 13, 7),
                FontSize = 12.2,
                FontWeight = FontWeights.SemiBold,
                Background = new SolidColorBrush(bg),
                Foreground = fg,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            b.Template = tpl;
            return b;
        }
    }
}
