using System;
using System.Collections.Generic;
using System.Globalization;
using System.Media;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace TinhLaiSuatVay
{
    public static class AlarmSoundPlayer
    {
        public static void PlayChimeAsync()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    SystemSounds.Exclamation.Play();
                    Thread.Sleep(240);
                    Console.Beep(880, 140);
                    Thread.Sleep(60);
                    Console.Beep(1046, 140);
                    Thread.Sleep(60);
                    Console.Beep(1318, 220);
                }
                catch
                {
                    try { SystemSounds.Beep.Play(); } catch { }
                }
            });
        }
    }

    public class LunarAlertPopupWindow : Window
    {
        private readonly LunarAlarmDatabase _db;
        private readonly List<RepaymentReminderItem> _items;
        private readonly string _reason;
        private readonly bool _isTestPreview;
        public bool RequestedOpenSettings { get; private set; }

        public LunarAlertPopupWindow(
            LunarAlarmDatabase db,
            List<RepaymentReminderItem> activeItems,
            string reason,
            bool isTestPreview)
        {
            _db = db;
            _items = activeItems ?? new List<RepaymentReminderItem>();
            _reason = reason;
            _isTestPreview = isTestPreview;

            Title = isTestPreview
                ? "Báo động Trả nợ Đầu tháng Âm lịch (Chế độ Chạy thử)"
                : "BÁO ĐỘNG TRẢ NỢ ĐẦU THÁNG ÂM LỊCH";
            Width = 600;
            Height = 460;
            ResizeMode = ResizeMode.CanMinimize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Topmost = true;
            Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xFB, 0xEB));
            FontFamily = new FontFamily("Segoe UI");

            BuildUi();
            Loaded += delegate
            {
                if (_db != null && _db.PlaySound)
                    AlarmSoundPlayer.PlayChimeAsync();
            };
        }

        private void BuildUi()
        {
            Grid root = new Grid { Margin = new Thickness(16) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Alert header banner
            LinearGradientBrush redGrad = new LinearGradientBrush(
                Color.FromRgb(0xB9, 0x1C, 0x1C),
                Color.FromRgb(0xEA, 0x58, 0x0C),
                new Point(0, 0),
                new Point(1, 1));
            Border banner = new Border
            {
                Background = redGrad,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 13, 16, 13),
                Margin = new Thickness(0, 0, 0, 12)
            };

            StackPanel bStack = new StackPanel();
            LunarDateVi todayLunar = LunarCalendarVi.SolarToLunar(DateTime.Today);
            bStack.Children.Add(new TextBlock
            {
                Text = _isTestPreview ? "BÁO ĐỘNG TRẢ NỢ ĐẦU THÁNG ÂM LỊCH (THỬ NGHIỆM)" : "BÁO ĐỘNG TRẢ NỢ ĐẦU THÁNG ÂM LỊCH",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            });
            bStack.Children.Add(new TextBlock
            {
                Text = _reason,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xFE, 0xF3, 0xC7)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 2)
            });
            bStack.Children.Add(new TextBlock
            {
                Text = string.Format("Hôm nay: {0}, {1:dd/MM/yyyy}  •  Âm lịch: {2}",
                    LunarCalendarVi.GetVietnameseWeekday(DateTime.Today.DayOfWeek),
                    DateTime.Today,
                    todayLunar.FullText),
                FontSize = 11.5,
                Foreground = Brushes.White
            });
            banner.Child = bStack;
            Grid.SetRow(banner, 0);
            root.Children.Add(banner);

            // Body: list of due reminders
            Border card = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xFD, 0xE6, 0x8A)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 12)
            };

            Grid bodyGrid = new Grid();
            bodyGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            bodyGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            decimal totalDue = 0m;
            for (int i = 0; i < _items.Count; i++) totalDue += _items[i].MonthlyAmountVnd;

            string sumLine = _items.Count > 0
                ? string.Format("Có {0} khoản vay cần nhắc trả nợ  •  Tổng dự kiến: {1}", _items.Count, LoanCalculator.FormatVndWithUnit(totalDue))
                : "Chưa thêm khoản vay cụ thể vào danh sách nhắc (vẫn phát báo động đầu tháng Âm lịch theo lịch cài đặt).";

            bodyGrid.Children.Add(new TextBlock
            {
                Text = sumLine,
                FontSize = 12.2,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            });

            if (_items.Count > 0)
            {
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
                    BorderThickness = new Thickness(1),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                    RowHeight = 28,
                    FontSize = 12,
                    ItemsSource = _items
                };
                dg.Columns.Add(new DataGridTextColumn { Header = "Khách hàng", Binding = new Binding("CustomerName"), Width = new DataGridLength(1.2, DataGridLengthUnitType.Star) });
                dg.Columns.Add(new DataGridTextColumn { Header = "SĐT", Binding = new Binding("Phone"), Width = new DataGridLength(95) });
                dg.Columns.Add(new DataGridTextColumn { Header = "Số tiền trả/tháng", Binding = new Binding("AmountText"), Width = new DataGridLength(125) });
                dg.Columns.Add(new DataGridTextColumn { Header = "Ghi chú", Binding = new Binding("Note"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
                Grid.SetRow(dg, 1);
                bodyGrid.Children.Add(dg);
            }
            else
            {
                TextBlock emptyHint = new TextBlock
                {
                    Text = "Mẹo: Bạn có thể bấm nút [Mở Cài đặt Báo động] bên dưới để thêm danh sách khách hàng / khoản vay cần nhắc trả nợ vào mỗi dịp Mùng 1 Âm lịch.",
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetRow(emptyHint, 1);
                bodyGrid.Children.Add(emptyHint);
            }

            card.Child = bodyGrid;
            Grid.SetRow(card, 1);
            root.Children.Add(card);

            // Footer action buttons
            DockPanel footer = new DockPanel { LastChildFill = false };

            Button btnSettings = CreateFlatBtn("Mở Cài đặt Báo động", Colors.White, new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)));
            btnSettings.BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1));
            btnSettings.BorderThickness = new Thickness(1);
            btnSettings.Click += delegate
            {
                RequestedOpenSettings = true;
                Close();
            };
            DockPanel.SetDock(btnSettings, Dock.Left);
            footer.Children.Add(btnSettings);

            StackPanel rightBtns = new StackPanel { Orientation = Orientation.Horizontal };
            Button btnCopyZalo = CreateFlatBtn("Chép nhắc nợ Zalo", Color.FromRgb(0x02, 0x84, 0xC7), Brushes.White);
            btnCopyZalo.Margin = new Thickness(0, 0, 8, 0);
            btnCopyZalo.Click += delegate
            {
                Clipboard.SetText(LunarAlarmWindow.BuildLunarZaloReminderText(_items));
                MessageBox.Show(this, "Đã sao chép mẫu tin nhắn nhắc nợ đầu tháng Âm lịch vào Clipboard!", "Zalo", MessageBoxButton.OK, MessageBoxImage.Information);
            };

            Button btnAck = CreateFlatBtn(_isTestPreview ? "Đóng thử nghiệm" : "Đã xác nhận (Tắt hôm nay)", Color.FromRgb(0x00, 0x67, 0xC0), Brushes.White);
            btnAck.Click += delegate
            {
                if (!_isTestPreview && _db != null)
                {
                    _db.LastDismissedSolarDate = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    LunarAlarmStore.Save(_db);
                }
                Close();
            };

            rightBtns.Children.Add(btnCopyZalo);
            rightBtns.Children.Add(btnAck);
            DockPanel.SetDock(rightBtns, Dock.Right);
            footer.Children.Add(rightBtns);

            Grid.SetRow(footer, 2);
            root.Children.Add(footer);
            Content = root;
        }

        private Button CreateFlatBtn(string text, Color bg, Brush fg)
        {
            Button b = new Button
            {
                Content = text,
                Padding = new Thickness(13, 7, 13, 7),
                FontSize = 12,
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

    public class LunarAlarmWindow : Window
    {
        private readonly LunarAlarmDatabase _db;
        private readonly UserAccount _currentUser;
        private readonly CustomerProfile _activeCustomer;
        private readonly LoanResult _currentLoan;

        private CheckBox _chkEnabled;
        private CheckBox _chkDay1, _chkDay2, _chkDay3;
        private ComboBox _cboDaysBefore;
        private ComboBox _cboHour, _cboMinute;
        private CheckBox _chkSound;

        private DataGrid _dgReminders;
        private DataGrid _dgUpcoming;
        private TextBox _txtRemName, _txtRemPhone, _txtRemAmount, _txtRemNote;

        public LunarAlarmWindow(
            LunarAlarmDatabase db,
            UserAccount currentUser,
            CustomerProfile activeCustomer,
            LoanResult currentLoan)
        {
            _db = db ?? new LunarAlarmDatabase();
            _currentUser = currentUser;
            _activeCustomer = activeCustomer;
            _currentLoan = currentLoan;

            Title = "Báo động Trả nợ Đầu tháng Âm lịch (Chuẩn Âm lịch Việt Nam GMT+7)";
            Width = 900;
            Height = 660;
            MinWidth = 760;
            MinHeight = 560;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
            FontFamily = new FontFamily("Segoe UI");

            BuildUi();
            LoadConfigToUi();
            RefreshTables();
        }

        private void BuildUi()
        {
            Grid root = new Grid { Margin = new Thickness(14) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: Today Lunar Banner
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1: Alarm Config Card
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 2: Tabs (Reminders / 12 Upcoming)
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 3: Footer

            // 0. Today Lunar Status Banner
            LunarDateVi todayLunar = LunarCalendarVi.SolarToLunar(DateTime.Today);
            DateTime nextSolar;
            LunarDateVi nextLunar;
            int daysLeft = LunarCalendarVi.DaysUntilNextLunarFirst(DateTime.Today, out nextSolar, out nextLunar);

            bool isAlertDay = todayLunar.Day <= 3 || daysLeft <= _db.RemindDaysBeforeDay1;
            LinearGradientBrush grad = isAlertDay
                ? new LinearGradientBrush(Color.FromRgb(0xB4, 0x53, 0x09), Color.FromRgb(0xEA, 0x58, 0x0C), new Point(0, 0), new Point(1, 1))
                : new LinearGradientBrush(Color.FromRgb(0x00, 0x4E, 0x92), Color.FromRgb(0x0F, 0x76, 0x6E), new Point(0, 0), new Point(1, 1));

            Border banner = new Border
            {
                Background = grad,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 10)
            };
            DockPanel bDock = new DockPanel();

            Border badge = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(45, 255, 255, 255)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 7, 12, 7),
                VerticalAlignment = VerticalAlignment.Center
            };
            StackPanel badgeSp = new StackPanel();
            badgeSp.Children.Add(new TextBlock
            {
                Text = daysLeft == 0 ? "HÔM NAY LÀ MÙNG 1 ÂM LỊCH!" : ("CÒN " + daysLeft + " NGÀY TỚI MÙNG 1 ÂL"),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Right
            });
            badgeSp.Children.Add(new TextBlock
            {
                Text = string.Format("{0} ({1:dd/MM/yyyy})", nextLunar.FullText, nextSolar),
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(0xE0, 0xF2, 0xFE)),
                TextAlignment = TextAlignment.Right
            });
            badge.Child = badgeSp;
            DockPanel.SetDock(badge, Dock.Right);
            bDock.Children.Add(badge);

            StackPanel leftSp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            leftSp.Children.Add(new TextBlock
            {
                Text = "BÁO ĐỘNG TRẢ NỢ ĐẦU THÁNG ÂM LỊCH",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            });
            leftSp.Children.Add(new TextBlock
            {
                Text = string.Format("Hôm nay: {0}, {1:dd/MM/yyyy}  •  Âm lịch Việt Nam (GMT+7): {2}",
                    LunarCalendarVi.GetVietnameseWeekday(DateTime.Today.DayOfWeek),
                    DateTime.Today,
                    todayLunar.FullText),
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(0xE0, 0xF2, 0xFE)),
                Margin = new Thickness(0, 2, 0, 0)
            });
            bDock.Children.Add(leftSp);
            banner.Child = bDock;
            Grid.SetRow(banner, 0);
            root.Children.Add(banner);

            // 1. Alarm Settings Card
            Border cfgCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 0, 0, 10)
            };

            StackPanel cfgStack = new StackPanel();
            DockPanel cfgRow1 = new DockPanel { Margin = new Thickness(0, 0, 0, 8), LastChildFill = false };
            _chkEnabled = new CheckBox
            {
                Content = "Bật báo động tự động nhắc trả nợ vào các ngày đầu tháng Âm lịch",
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(_chkEnabled, Dock.Left);
            cfgRow1.Children.Add(_chkEnabled);

            Button btnTest = CreateBtn("Thử chuông & báo động ngay", Color.FromRgb(0xEA, 0x58, 0x0C), Brushes.White);
            btnTest.Padding = new Thickness(11, 5, 11, 5);
            btnTest.FontSize = 11.5;
            btnTest.Click += OnTestAlarmNow;
            DockPanel.SetDock(btnTest, Dock.Right);
            cfgRow1.Children.Add(btnTest);
            cfgStack.Children.Add(cfgRow1);

            WrapPanel cfgRow2 = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            cfgRow2.Children.Add(new TextBlock { Text = "Ngày báo trong tháng ÂL:", FontSize = 12, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });

            _chkDay1 = new CheckBox { Content = "Mùng 1 ÂL", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            _chkDay2 = new CheckBox { Content = "Mùng 2 ÂL", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            _chkDay3 = new CheckBox { Content = "Mùng 3 ÂL", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
            cfgRow2.Children.Add(_chkDay1);
            cfgRow2.Children.Add(_chkDay2);
            cfgRow2.Children.Add(_chkDay3);

            cfgRow2.Children.Add(new TextBlock { Text = "Nhắc trước Mùng 1:", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) });
            _cboDaysBefore = new ComboBox { Width = 96, Height = 26, FontSize = 12, Margin = new Thickness(0, 0, 14, 0) };
            _cboDaysBefore.Items.Add("Đúng ngày");
            _cboDaysBefore.Items.Add("Trước 1 ngày");
            _cboDaysBefore.Items.Add("Trước 2 ngày");
            _cboDaysBefore.Items.Add("Trước 3 ngày");
            cfgRow2.Children.Add(_cboDaysBefore);

            cfgRow2.Children.Add(new TextBlock { Text = "Giờ báo:", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) });
            _cboHour = new ComboBox { Width = 52, Height = 26, FontSize = 12 };
            for (int h = 0; h < 24; h++) _cboHour.Items.Add(h.ToString("00"));
            cfgRow2.Children.Add(_cboHour);
            cfgRow2.Children.Add(new TextBlock { Text = ":", FontSize = 12, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0, 3, 0) });
            _cboMinute = new ComboBox { Width = 52, Height = 26, FontSize = 12, Margin = new Thickness(0, 0, 14, 0) };
            for (int m = 0; m < 60; m += 5) _cboMinute.Items.Add(m.ToString("00"));
            cfgRow2.Children.Add(_cboMinute);

            _chkSound = new CheckBox { Content = "Phát chuông", FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
            cfgRow2.Children.Add(_chkSound);

            cfgStack.Children.Add(cfgRow2);
            cfgCard.Child = cfgStack;
            Grid.SetRow(cfgCard, 1);
            root.Children.Add(cfgCard);

            // 2. Tabs: Reminders List + 12 Upcoming Lunar Firsts
            TabControl tabs = new TabControl
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                Margin = new Thickness(0, 0, 0, 10)
            };

            tabs.Items.Add(BuildRemindersTab());
            tabs.Items.Add(BuildUpcomingScheduleTab());
            Grid.SetRow(tabs, 2);
            root.Children.Add(tabs);

            // 3. Footer Bar
            DockPanel footer = new DockPanel { LastChildFill = false };
            TextBlock note = new TextBlock
            {
                Text = "Cài đặt tự động lưu cục bộ (lunar_alerts.xml) • Báo động tự kiểm tra mỗi phút khi mở phần mềm",
                FontSize = 11.2,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(note, Dock.Left);
            footer.Children.Add(note);

            StackPanel rBtns = new StackPanel { Orientation = Orientation.Horizontal };
            Button btnSave = CreateBtn("Lưu cài đặt báo động", Color.FromRgb(0x00, 0x67, 0xC0), Brushes.White);
            btnSave.Margin = new Thickness(0, 0, 8, 0);
            btnSave.Click += delegate
            {
                SaveConfigFromUi();
                MessageBox.Show(this, "Đã lưu cài đặt báo động trả nợ đầu tháng Âm lịch!", "Lưu thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            };

            Button btnClose = CreateBtn("Đóng", Colors.White, new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)));
            btnClose.BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1));
            btnClose.BorderThickness = new Thickness(1);
            btnClose.Click += delegate { SaveConfigFromUi(); Close(); };

            rBtns.Children.Add(btnSave);
            rBtns.Children.Add(btnClose);
            DockPanel.SetDock(rBtns, Dock.Right);
            footer.Children.Add(rBtns);

            Grid.SetRow(footer, 3);
            root.Children.Add(footer);

            Content = root;
        }

        private TabItem BuildRemindersTab()
        {
            TabItem tab = new TabItem { Header = "  1. Danh sách khoản vay cần nhắc đầu tháng ÂL  ", FontSize = 12.8, FontWeight = FontWeights.SemiBold };
            Grid g = new Grid { Margin = new Thickness(12) };
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Add reminder bar
            Border addBar = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 8)
            };
            Grid ag = new Grid();
            ag.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
            ag.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.85, GridUnitType.Star) });
            ag.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.95, GridUnitType.Star) });
            ag.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });
            ag.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _txtRemName = AddMiniInput(ag, 0, "Tên khách hàng / Khoản vay", _activeCustomer != null ? _activeCustomer.DisplayName : "");
            _txtRemPhone = AddMiniInput(ag, 1, "Số điện thoại", _activeCustomer != null ? (_activeCustomer.Phone ?? "") : "");
            decimal defPay = (_currentLoan != null && _currentLoan.IsValid) ? Math.Round(_currentLoan.FirstMonthPayment, 0) : 0m;
            _txtRemAmount = AddMiniInput(ag, 2, "Tiền trả hàng tháng (VNĐ)", defPay > 0m ? defPay.ToString(CultureInfo.InvariantCulture) : "");
            _txtRemNote = AddMiniInput(ag, 3, "Ghi chú nhắc nợ", _activeCustomer != null ? (_activeCustomer.LoanPurpose ?? "Nhắc trả nợ Mùng 1 ÂL") : "Nhắc trả nợ Mùng 1 ÂL");

            Button btnAddRem = CreateBtn("+ Thêm nhắc", Color.FromRgb(0x0F, 0x76, 0x6E), Brushes.White);
            btnAddRem.VerticalAlignment = VerticalAlignment.Bottom;
            btnAddRem.Height = 29;
            btnAddRem.Click += OnAddReminder;
            Grid.SetColumn(btnAddRem, 4);
            ag.Children.Add(btnAddRem);

            addBar.Child = ag;
            Grid.SetRow(addBar, 0);
            g.Children.Add(addBar);

            // Reminders DataGrid
            _dgReminders = new DataGrid
            {
                AutoGenerateColumns = false,
                IsReadOnly = true,
                CanUserAddRows = false,
                CanUserSortColumns = false,
                SelectionMode = DataGridSelectionMode.Single,
                HeadersVisibility = DataGridHeadersVisibility.Column,
                GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
                HorizontalGridLinesBrush = new SolidColorBrush(Color.FromRgb(0xEE, 0xF0, 0xF3)),
                AlternatingRowBackground = new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                BorderThickness = new Thickness(1),
                RowHeight = 30,
                FontSize = 12.2
            };
            _dgReminders.Columns.Add(new DataGridTextColumn { Header = "Khách hàng / Khoản vay", Binding = new Binding("CustomerName"), Width = new DataGridLength(1.25, DataGridLengthUnitType.Star) });
            _dgReminders.Columns.Add(new DataGridTextColumn { Header = "SĐT", Binding = new Binding("Phone"), Width = new DataGridLength(100) });
            _dgReminders.Columns.Add(new DataGridTextColumn { Header = "Số tiền trả/tháng", Binding = new Binding("AmountText"), Width = new DataGridLength(130) });
            _dgReminders.Columns.Add(new DataGridTextColumn { Header = "Ghi chú", Binding = new Binding("Note"), Width = new DataGridLength(1.2, DataGridLengthUnitType.Star) });
            _dgReminders.Columns.Add(new DataGridTextColumn { Header = "Trạng thái tháng ÂL", Binding = new Binding("StatusText"), Width = new DataGridLength(145) });
            Grid.SetRow(_dgReminders, 1);
            g.Children.Add(_dgReminders);

            // Action strip under reminders
            DockPanel actBar = new DockPanel { Margin = new Thickness(0, 8, 0, 0), LastChildFill = false };
            StackPanel leftActs = new StackPanel { Orientation = Orientation.Horizontal };

            Button btnMarkDone = CreateBtn("Đánh dấu Đã nhắc tháng này", Color.FromRgb(0xEC, 0xFD, 0xF5), new SolidColorBrush(Color.FromRgb(0x04, 0x78, 0x57)));
            btnMarkDone.Margin = new Thickness(0, 0, 6, 0);
            btnMarkDone.Click += OnMarkReminded;

            Button btnDelRem = CreateBtn("Xóa dòng chọn", Color.FromRgb(0xFE, 0xE2, 0xE2), new SolidColorBrush(Color.FromRgb(0xB9, 0x1C, 0x1C)));
            btnDelRem.Click += OnDeleteReminder;

            leftActs.Children.Add(btnMarkDone);
            leftActs.Children.Add(btnDelRem);
            DockPanel.SetDock(leftActs, Dock.Left);
            actBar.Children.Add(leftActs);

            Button btnCopyZalo = CreateBtn("Chép mẫu nhắc nợ đầu tháng ÂL gửi Zalo", Color.FromRgb(0x02, 0x84, 0xC7), Brushes.White);
            btnCopyZalo.Click += delegate
            {
                Clipboard.SetText(BuildLunarZaloReminderText(GetVisibleReminders()));
                MessageBox.Show(this, "Đã sao chép mẫu tin nhắn nhắc nợ đầu tháng Âm lịch vào Clipboard!", "Zalo", MessageBoxButton.OK, MessageBoxImage.Information);
            };
            DockPanel.SetDock(btnCopyZalo, Dock.Right);
            actBar.Children.Add(btnCopyZalo);

            Grid.SetRow(actBar, 2);
            g.Children.Add(actBar);

            tab.Content = g;
            return tab;
        }

        private TabItem BuildUpcomingScheduleTab()
        {
            TabItem tab = new TabItem { Header = "  2. Lịch 12 kỳ Mùng 1 Âm lịch sắp tới (Dương lịch ↔ Âm lịch)  ", FontSize = 12.8, FontWeight = FontWeights.SemiBold };
            Grid g = new Grid { Margin = new Thickness(12) };
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            _dgUpcoming = new DataGrid
            {
                AutoGenerateColumns = false,
                IsReadOnly = true,
                CanUserAddRows = false,
                CanUserSortColumns = false,
                HeadersVisibility = DataGridHeadersVisibility.Column,
                GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
                HorizontalGridLinesBrush = new SolidColorBrush(Color.FromRgb(0xEE, 0xF0, 0xF3)),
                AlternatingRowBackground = new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                BorderThickness = new Thickness(1),
                RowHeight = 30,
                FontSize = 12.2
            };

            Style boldBlue = new Style(typeof(TextBlock));
            boldBlue.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.Bold));
            boldBlue.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0))));
            boldBlue.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
            boldBlue.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(6, 0, 6, 0)));

            Style orangeCell = new Style(typeof(TextBlock));
            orangeCell.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.SemiBold));
            orangeCell.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(0xC2, 0x41, 0x0C))));
            orangeCell.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
            orangeCell.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(6, 0, 6, 0)));

            _dgUpcoming.Columns.Add(new DataGridTextColumn { Header = "Ngày Âm lịch (Mùng 1)", Binding = new Binding("LunarLabel"), Width = new DataGridLength(1.45, DataGridLengthUnitType.Star), ElementStyle = boldBlue });
            _dgUpcoming.Columns.Add(new DataGridTextColumn { Header = "Ngày Dương lịch", Binding = new Binding("SolarText"), Width = new DataGridLength(105) });
            _dgUpcoming.Columns.Add(new DataGridTextColumn { Header = "Thứ", Binding = new Binding("WeekdayText"), Width = new DataGridLength(85) });
            _dgUpcoming.Columns.Add(new DataGridTextColumn { Header = "Đếm ngược", Binding = new Binding("CountdownText"), Width = new DataGridLength(115), ElementStyle = orangeCell });
            _dgUpcoming.Columns.Add(new DataGridTextColumn { Header = "Tổng tiền nhắc", Binding = new Binding("AmountDueText"), Width = new DataGridLength(125) });
            _dgUpcoming.Columns.Add(new DataGridTextColumn { Header = "Ghi chú lịch", Binding = new Binding("Note"), Width = new DataGridLength(1.2, DataGridLengthUnitType.Star) });

            Grid.SetRow(_dgUpcoming, 0);
            g.Children.Add(_dgUpcoming);

            DockPanel bot = new DockPanel { Margin = new Thickness(0, 8, 0, 0), LastChildFill = false };
            TextBlock hint = new TextBlock
            {
                Text = "Xuất file .ics để nạp trực tiếp vào Outlook / Google Calendar / Điện thoại — tự đổ chuông kể cả khi tắt máy tính!",
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(hint, Dock.Left);
            bot.Children.Add(hint);

            Button btnExportIcs = CreateBtn("Xuất lịch nhắc (.ics)", Color.FromRgb(0x0F, 0x76, 0x6E), Brushes.White);
            btnExportIcs.Click += OnExportIcs;
            DockPanel.SetDock(btnExportIcs, Dock.Right);
            bot.Children.Add(btnExportIcs);

            Grid.SetRow(bot, 1);
            g.Children.Add(bot);

            tab.Content = g;
            return tab;
        }

        private void LoadConfigToUi()
        {
            _chkEnabled.IsChecked = _db.IsAlarmEnabled;
            _chkDay1.IsChecked = _db.AlertOnDay1;
            _chkDay2.IsChecked = _db.AlertOnDay2;
            _chkDay3.IsChecked = _db.AlertOnDay3;
            _cboDaysBefore.SelectedIndex = Math.Max(0, Math.Min(3, _db.RemindDaysBeforeDay1));
            _cboHour.SelectedIndex = Math.Max(0, Math.Min(23, _db.AlarmHour));
            _cboMinute.SelectedIndex = Math.Max(0, Math.Min(11, _db.AlarmMinute / 5));
            _chkSound.IsChecked = _db.PlaySound;
        }

        private void SaveConfigFromUi()
        {
            _db.IsAlarmEnabled = _chkEnabled.IsChecked == true;
            _db.AlertOnDay1 = _chkDay1.IsChecked == true;
            _db.AlertOnDay2 = _chkDay2.IsChecked == true;
            _db.AlertOnDay3 = _chkDay3.IsChecked == true;
            _db.RemindDaysBeforeDay1 = Math.Max(0, _cboDaysBefore.SelectedIndex);
            _db.AlarmHour = Math.Max(0, _cboHour.SelectedIndex);
            _db.AlarmMinute = Math.Max(0, _cboMinute.SelectedIndex) * 5;
            _db.PlaySound = _chkSound.IsChecked == true;
            LunarAlarmStore.Save(_db);
        }

        private List<RepaymentReminderItem> GetVisibleReminders()
        {
            List<RepaymentReminderItem> list = new List<RepaymentReminderItem>();
            for (int i = 0; i < _db.Reminders.Count; i++)
            {
                RepaymentReminderItem r = _db.Reminders[i];
                if (_currentUser == null || _currentUser.Role == AccountRole.Admin ||
                    string.IsNullOrWhiteSpace(r.OwnerUsername) ||
                    string.Equals(r.OwnerUsername, _currentUser.Username, StringComparison.OrdinalIgnoreCase))
                {
                    list.Add(r);
                }
            }
            return list;
        }

        private void RefreshTables()
        {
            List<RepaymentReminderItem> visible = GetVisibleReminders();
            _dgReminders.ItemsSource = null;
            _dgReminders.ItemsSource = visible;

            decimal sum = 0m;
            for (int i = 0; i < visible.Count; i++)
                if (visible[i].IsEnabled) sum += visible[i].MonthlyAmountVnd;

            List<UpcomingLunarFirstItem> upcoming = LunarCalendarVi.GetUpcomingLunarFirstDays(DateTime.Today, 12, sum);
            _dgUpcoming.ItemsSource = upcoming;
        }

        private void OnAddReminder(object sender, RoutedEventArgs e)
        {
            string name = (_txtRemName.Text ?? "").Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show(this, "Vui lòng nhập tên khách hàng hoặc tên khoản vay cần nhắc.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string rawAmt = (_txtRemAmount.Text ?? "").Replace(".", "").Replace(",", "").Replace(" ", "").Trim();
            decimal amt;
            decimal.TryParse(rawAmt, NumberStyles.Number, CultureInfo.InvariantCulture, out amt);

            RepaymentReminderItem item = new RepaymentReminderItem
            {
                OwnerUsername = _currentUser != null ? _currentUser.Username : "",
                CustomerName = name,
                Phone = (_txtRemPhone.Text ?? "").Trim(),
                MonthlyAmountVnd = Math.Max(0m, amt),
                Note = (_txtRemNote.Text ?? "").Trim(),
                IsEnabled = true
            };
            _db.Reminders.Insert(0, item);
            SaveConfigFromUi();
            RefreshTables();

            _txtRemName.Text = "";
            _txtRemPhone.Text = "";
            _txtRemAmount.Text = "";
        }

        private void OnMarkReminded(object sender, RoutedEventArgs e)
        {
            RepaymentReminderItem sel = _dgReminders.SelectedItem as RepaymentReminderItem;
            if (sel == null) return;
            sel.LastRemindedLunarMonthKey = LunarCalendarVi.SolarToLunar(DateTime.Today).MonthKey;
            LunarAlarmStore.Save(_db);
            RefreshTables();
        }

        private void OnDeleteReminder(object sender, RoutedEventArgs e)
        {
            RepaymentReminderItem sel = _dgReminders.SelectedItem as RepaymentReminderItem;
            if (sel == null) return;
            _db.Reminders.Remove(sel);
            LunarAlarmStore.Save(_db);
            RefreshTables();
        }

        private void OnTestAlarmNow(object sender, RoutedEventArgs e)
        {
            SaveConfigFromUi();
            DateTime nextSolar;
            LunarDateVi nextLunar;
            int daysLeft = LunarCalendarVi.DaysUntilNextLunarFirst(DateTime.Today, out nextSolar, out nextLunar);
            string reason = string.Format(
                "CHẠY THỬ BÁO ĐỘNG ĐẦU THÁNG ÂM LỊCH — Kỳ Mùng 1 tiếp theo: {0} ({1:dd/MM/yyyy}, còn {2} ngày).",
                nextLunar.FullText, nextSolar, daysLeft);
            LunarAlertPopupWindow popup = new LunarAlertPopupWindow(_db, GetVisibleReminders(), reason, true);
            popup.Owner = this;
            popup.ShowDialog();
        }

        private void OnExportIcs(object sender, RoutedEventArgs e)
        {
            SaveConfigFromUi();
            SaveFileDialog dlg = new SaveFileDialog
            {
                Title = "Xuất lịch báo động 12 kỳ Mùng 1 Âm lịch (.ics)",
                Filter = "Lịch chuẩn iCalendar (*.ics)|*.ics",
                FileName = "LichBaoDongTraNo_AmLich_" + DateTime.Today.Year + ".ics"
            };
            if (dlg.ShowDialog(this) == true)
            {
                try
                {
                    List<RepaymentReminderItem> visible = GetVisibleReminders();
                    decimal sum = 0m;
                    for (int i = 0; i < visible.Count; i++)
                        if (visible[i].IsEnabled) sum += visible[i].MonthlyAmountVnd;
                    List<UpcomingLunarFirstItem> upcoming = LunarCalendarVi.GetUpcomingLunarFirstDays(DateTime.Today, 12, sum);
                    string officer = _currentUser != null ? ("CBTD: " + _currentUser.FullName + " - " + _currentUser.Phone) : "";
                    LunarAlarmStore.ExportIcsCalendar(dlg.FileName, _db, upcoming, officer);
                    MessageBox.Show(this, "Đã xuất lịch 12 kỳ Mùng 1 Âm lịch (.ics) thành công!\nBạn có thể mở file để thêm vào Outlook / Google Calendar / Điện thoại.", "Xuất lịch thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Lỗi xuất file .ics: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        public static string BuildLunarZaloReminderText(List<RepaymentReminderItem> items)
        {
            LunarDateVi todayLunar = LunarCalendarVi.SolarToLunar(DateTime.Today);
            DateTime nextSolar;
            LunarDateVi nextLunar;
            LunarCalendarVi.DaysUntilNextLunarFirst(DateTime.Today, out nextSolar, out nextLunar);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("🌙 NHẮC LỊCH THANH TOÁN ĐẦU THÁNG ÂM LỊCH");
            sb.AppendLine("Nhân dịp đầu tháng " + (todayLunar.Day <= 3 ? todayLunar.Month : nextLunar.Month) + " Âm lịch, kính chúc Quý Khách hàng tháng mới nhiều sức khỏe, hanh thông và tài lộc!");
            sb.AppendLine("Xin trân trọng nhắc Quý Khách hàng chuẩn bị số dư tài khoản thanh toán kỳ trả nợ ngân hàng đúng hạn:");
            sb.AppendLine("──────────────────────");
            if (items != null && items.Count > 0)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    RepaymentReminderItem it = items[i];
                    sb.AppendLine(string.Format("• {0}: {1}{2}",
                        it.CustomerName,
                        LoanCalculator.FormatVndWithUnit(it.MonthlyAmountVnd),
                        string.IsNullOrWhiteSpace(it.Note) ? "" : (" (" + it.Note + ")")));
                }
            }
            else
            {
                sb.AppendLine("• Kỳ Mùng 1 Âm lịch: " + nextLunar.FullText + " (" + nextSolar.ToString("dd/MM/yyyy") + ")");
            }
            sb.AppendLine("──────────────────────");
            sb.AppendLine("Cảm ơn Quý Khách hàng đã luôn đồng hành!");
            return sb.ToString();
        }

        private TextBox AddMiniInput(Grid grid, int col, string label, string val)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, 7, 0) };
            sp.Children.Add(new TextBlock { Text = label, FontSize = 10.5, Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)), Margin = new Thickness(0, 0, 0, 2) });
            TextBox tb = new TextBox
            {
                Text = val,
                Height = 29,
                Padding = new Thickness(6, 4, 6, 4),
                FontSize = 12,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1))
            };
            sp.Children.Add(tb);
            Grid.SetColumn(sp, col);
            grid.Children.Add(sp);
            return tb;
        }

        private Button CreateBtn(string text, Color bg, Brush fg)
        {
            Button b = new Button
            {
                Content = text,
                Padding = new Thickness(12, 6, 12, 6),
                FontSize = 12,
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
