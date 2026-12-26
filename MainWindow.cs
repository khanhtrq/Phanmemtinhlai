using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace TinhLaiSuatVay
{
    public class MainWindow : Window
    {
        // Input states stored as raw invariant numeric strings
        private string _principalRaw = "500000000";
        private string _rateRaw = "10.5";
        private string _termRaw = "120";
        private string _promoRateRaw = "6.5";
        private string _promoMonthsRaw = "12";
        private string _graceMonthsRaw = "0";

        private bool _principalInMillions = false;
        private bool _rateIsAnnual = true;
        private bool _termIsYears = false;
        private bool _usePromoRate = false;
        private bool _useActual365 = false;
        private DateTime _disbursementDate = DateTime.Today;
        private LoanMethod _method = LoanMethod.ReducingBalance;
        private InputField _activeField = InputField.Principal;

        private bool _replaceOnNextDigit = false;
        private bool _bankingDrawerOpen = false;
        private LoanResult _lastResult;
        private SavedScenario _savedScenarioA;
        private readonly AccountDatabase _accountDb;
        private readonly UserAccount _currentUser;
        private readonly CustomerDatabase _customerDb;
        private CustomerProfile _activeCustomer;
        private readonly PrepaymentPolicy _prepaymentPolicy = new PrepaymentPolicy();
        private readonly LunarAlarmDatabase _lunarDb;
        private DispatcherTimer _lunarTimer;
        private bool _alarmPopupShowing = false;
        private readonly AdvisoryMetadata _sharedMeta = new AdvisoryMetadata();

        public bool RequestedLogout { get; private set; }

        // UI Elements
        private TextBlock _txtLoggedUser;
        private Border _lunarBar;
        private TextBlock _txtLunarStatus;
        private Button _btnLunarAlarm;
        private Border _customerStrip;
        private TextBlock _txtCustomerNameBar;
        private TextBlock _txtCustomerSubBar;
        private Button _btnMethodReducing;
        private Button _btnMethodEqual;
        private Button _btnMethodFlat;
        private Button _btnCompareTop;
        private Button _btnSavePlanA;

        private Border _resultCard;
        private TextBlock _txtResultCaption;
        private TextBlock _txtResultMain;
        private TextBlock _txtResultSub;
        private TextBlock _txtTotalInterest;
        private TextBlock _txtTotalPayment;

        private Border _rowPrincipal, _rowRate, _rowTerm;
        private Border _barPrincipal, _barRate, _barTerm;
        private TextBlock _lblRateTitle;
        private TextBlock _valPrincipal, _valRate, _valTerm;
        private Button _unitPrincipal, _unitRate, _unitTerm;

        // Collapsible banking options drawer
        private Button _btnToggleDrawer;
        private TextBlock _txtDrawerSummary;
        private Border _bankingDrawer;
        private CheckBox _chkPromo;
        private Border _rowPromoRate, _rowPromoMonths, _rowGraceMonths;
        private Border _barPromoRate, _barPromoMonths, _barGraceMonths;
        private TextBlock _valPromoRate, _valPromoMonths, _valGraceMonths;
        private TextBlock _unitPromoRateLbl;
        private Button _btnDayCount;
        private DatePicker _dpDisbursement;

        private TextBlock _txtStatus;

        public MainWindow(AccountDatabase accountDb, UserAccount currentUser)
        {
            _accountDb = accountDb ?? AccountStore.Load();
            _currentUser = currentUser;
            _customerDb = CustomerStore.Load();
            _lunarDb = LunarAlarmStore.Load();
            SyncSharedMetadata();

            Title = "Máy tính lãi suất vay — Bản Chuyên viên Ngân hàng";
            Width = 486;
            Height = 868;
            MinWidth = 456;
            MinHeight = 765;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
            FontFamily = new FontFamily("Segoe UI");
            SnapsToDevicePixels = true;
            UseLayoutRounding = true;

            BuildUi();
            PreviewKeyDown += OnWindowKeyDown;

            UpdateAccountBar();
            UpdateLunarBar();
            UpdateCustomerStrip();
            UpdateMethodButtons();
            UpdateFieldSelection(InputField.Principal, false);
            UpdateBankingDrawerVisuals();
            Recalculate();

            SetupLunarAlarmTimer();
        }

        private void BuildUi()
        {
            Grid root = new Grid();
            root.Margin = new Thickness(12, 10, 12, 10);
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: Header + banking toolbar
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1: Logged-in Account security bar
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 2: Customer executive strip
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 3: Method pills
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 4: Result screen
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 5: 3 Main input rows
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 6: Collapsible banking drawer
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 7: Keypad
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 8: Lunar Alarm strip
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 9: Status bar
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 10: Copyright & Contact bar

            // 0. Header bar with compact banking toolbar
            DockPanel header = new DockPanel { Margin = new Thickness(2, 0, 2, 7) };
            StackPanel titleWrap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Border logoDot = new Border
            {
                Width = 22,
                Height = 22,
                CornerRadius = new CornerRadius(5),
                Background = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                Margin = new Thickness(0, 0, 7, 0),
                Child = new TextBlock
                {
                    Text = "%",
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.Bold,
                    FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            TextBlock lblTitle = new TextBlock
            {
                Text = "Tính lãi vay",
                FontSize = 14.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1B, 0x1B, 0x1B)),
                VerticalAlignment = VerticalAlignment.Center
            };
            titleWrap.Children.Add(logoDot);
            titleWrap.Children.Add(lblTitle);
            DockPanel.SetDock(titleWrap, Dock.Left);
            header.Children.Add(titleWrap);

            StackPanel topTools = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

            Button btnDti = CreateSmallPillButton("DTI/LTV", Color.FromRgb(0xEC, 0xFD, 0xF5), Color.FromRgb(0x04, 0x78, 0x57));
            btnDti.Margin = new Thickness(0, 0, 4, 0);
            btnDti.ToolTip = "Thẩm định khả năng trả nợ (DTI) & tỷ lệ vay trên TSĐB (LTV)";
            btnDti.Click += delegate { OpenBankingTools(0); };

            Button btnReverse = CreateSmallPillButton("Hạn mức", Color.FromRgb(0xFF, 0xF7, 0xED), Color.FromRgb(0xC2, 0x41, 0x0C));
            btnReverse.Margin = new Thickness(0, 0, 4, 0);
            btnReverse.ToolTip = "Tính ngược số tiền vay tối đa từ mức trả hàng tháng";
            btnReverse.Click += delegate { OpenBankingTools(1); };

            _btnCompareTop = CreateSmallPillButton("So sánh", Color.FromRgb(0xF1, 0xF5, 0xF9), Color.FromRgb(0x33, 0x41, 0x55));
            _btnCompareTop.Margin = new Thickness(0, 0, 4, 0);
            _btnCompareTop.ToolTip = "So sánh song song Phương án A (đã lưu) và Phương án B (hiện tại)";
            _btnCompareTop.Click += delegate { OpenBankingTools(2); };

            Button btnPrepay = CreateSmallPillButton("Trả trước", Color.FromRgb(0xFE, 0xF3, 0xC7), Color.FromRgb(0xB4, 0x53, 0x09));
            btnPrepay.Margin = new Thickness(0, 0, 4, 0);
            btnPrepay.ToolTip = "Biểu phí phạt trả nợ trước hạn theo từng năm & mô phỏng trả trước một phần / tất toán";
            btnPrepay.Click += delegate { OpenBankingTools(3); };

            Button btnTopSchedule = CreateSmallPillButton("Lịch trả", Color.FromRgb(0xE8, 0xF1, 0xFB), Color.FromRgb(0x00, 0x5A, 0x9E));
            btnTopSchedule.ToolTip = "Xem lịch trả nợ chi tiết, mô phỏng tất toán sớm & in Phiếu tư vấn";
            btnTopSchedule.Click += delegate { OpenSchedule(); };

            topTools.Children.Add(btnDti);
            topTools.Children.Add(btnReverse);
            topTools.Children.Add(_btnCompareTop);
            topTools.Children.Add(btnPrepay);
            topTools.Children.Add(btnTopSchedule);
            DockPanel.SetDock(topTools, Dock.Right);
            header.Children.Add(topTools);

            Grid.SetRow(header, 0);
            root.Children.Add(header);

            // 1. Logged-in Account Security Bar
            Border accBar = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xE8, 0xEE, 0xF5)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xD5, 0xDF, 0xEB)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(9, 4, 6, 4),
                Margin = new Thickness(0, 0, 0, 5)
            };
            DockPanel accDock = new DockPanel();
            StackPanel accBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            string accBtnLabel = (_currentUser != null && _currentUser.Role == AccountRole.Admin) ? "Quản lý TK" : "Tài khoản";
            Button btnAccount = CreateSmallPillButton(accBtnLabel, Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0x1E, 0x3A, 0x8A));
            btnAccount.FontSize = 10.6;
            btnAccount.Padding = new Thickness(8, 2.5, 8, 2.5);
            btnAccount.Margin = new Thickness(4, 0, 4, 0);
            btnAccount.ToolTip = (_currentUser != null && _currentUser.Role == AccountRole.Admin)
                ? "Quản lý tài khoản nhân viên, phân quyền và đổi mật khẩu"
                : "Cập nhật thông tin cá nhân và đổi mật khẩu";
            btnAccount.Click += delegate { OpenAccountManager(); };

            Button btnLogout = CreateSmallPillButton("Đăng xuất", Color.FromRgb(0xFE, 0xE2, 0xE2), Color.FromRgb(0xB9, 0x1C, 0x1C));
            btnLogout.FontSize = 10.6;
            btnLogout.Padding = new Thickness(8, 2.5, 8, 2.5);
            btnLogout.ToolTip = "Đăng xuất để khóa màn hình hoặc đổi tài khoản khác";
            btnLogout.Click += delegate { DoLogout(); };

            accBtns.Children.Add(btnAccount);
            accBtns.Children.Add(btnLogout);
            DockPanel.SetDock(accBtns, Dock.Right);
            accDock.Children.Add(accBtns);

            _txtLoggedUser = new TextBlock
            {
                Text = "Cán bộ: ...",
                FontSize = 11.2,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            accDock.Children.Add(_txtLoggedUser);
            accBar.Child = accDock;
            Grid.SetRow(accBar, 1);
            root.Children.Add(accBar);

            // 2. Customer Executive Strip
            _customerStrip = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xD8, 0xE2, 0xEE)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(9, 6, 7, 6),
                Margin = new Thickness(0, 0, 0, 7)
            };
            DockPanel custDock = new DockPanel();

            StackPanel custBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Button btnCustomer = CreateSmallPillButton("Khách hàng", Color.FromRgb(0xEF, 0xF6, 0xFF), Color.FromRgb(0x1D, 0x4E, 0xD8));
            btnCustomer.Margin = new Thickness(6, 0, 4, 0);
            btnCustomer.ToolTip = "Thêm, chọn hoặc quản lý hồ sơ khách hàng tư vấn";
            btnCustomer.Click += delegate { OpenCustomerManager(); };

            Button btnPresent = CreateSmallPillButton("Trình bày", Color.FromRgb(0x0F, 0x76, 0x6E), Colors.White);
            btnPresent.ToolTip = "Mở màn hình Trình bày chuyên nghiệp cho khách hàng xem trực tiếp";
            btnPresent.Click += delegate { OpenPresentation(); };

            custBtns.Children.Add(btnCustomer);
            custBtns.Children.Add(btnPresent);
            DockPanel.SetDock(custBtns, Dock.Right);
            custDock.Children.Add(custBtns);

            StackPanel custInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand };
            custInfo.MouseLeftButtonDown += delegate { OpenCustomerManager(); };
            _txtCustomerNameBar = new TextBlock
            {
                Text = "Khách hàng: Chưa chọn hồ sơ",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _txtCustomerSubBar = new TextBlock
            {
                Text = "Bấm để nhập tên khách hàng trình bày & in phiếu chuyên nghiệp",
                FontSize = 10.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            custInfo.Children.Add(_txtCustomerNameBar);
            custInfo.Children.Add(_txtCustomerSubBar);
            custDock.Children.Add(custInfo);

            _customerStrip.Child = custDock;
            Grid.SetRow(_customerStrip, 2);
            root.Children.Add(_customerStrip);

            // 3. Method selector segmented bar
            Border methodContainer = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xE5, 0xE7, 0xEB)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(3),
                Margin = new Thickness(0, 0, 0, 7)
            };
            Grid methodGrid = new Grid();
            for (int i = 0; i < 3; i++)
                methodGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _btnMethodReducing = CreateSegmentButton("Dư nợ giảm dần", "Tiền gốc cố định mỗi tháng, tiền lãi giảm dần theo dư nợ còn lại");
            _btnMethodReducing.Click += delegate { SetMethod(LoanMethod.ReducingBalance); };
            Grid.SetColumn(_btnMethodReducing, 0);

            _btnMethodEqual = CreateSegmentButton("Trả góp đều", "Tổng tiền trả cố định mỗi tháng (công thức niên kim / EMI)");
            _btnMethodEqual.Click += delegate { SetMethod(LoanMethod.EqualInstallment); };
            Grid.SetColumn(_btnMethodEqual, 1);

            _btnMethodFlat = CreateSegmentButton("Lãi phẳng", "Tiền lãi tính cố định trên số tiền vay ban đầu");
            _btnMethodFlat.Click += delegate { SetMethod(LoanMethod.FlatRate); };
            Grid.SetColumn(_btnMethodFlat, 2);

            methodGrid.Children.Add(_btnMethodReducing);
            methodGrid.Children.Add(_btnMethodEqual);
            methodGrid.Children.Add(_btnMethodFlat);
            methodContainer.Child = methodGrid;

            Grid.SetRow(methodContainer, 3);
            root.Children.Add(methodContainer);

            // 4. Calculator LCD Result Card
            _resultCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE0, 0xE3, 0xE7)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(13, 9, 13, 9),
                Margin = new Thickness(0, 0, 0, 7)
            };

            StackPanel resStack = new StackPanel();
            DockPanel capBar = new DockPanel();
            _btnSavePlanA = CreateSmallPillButton("Lưu PA A", Color.FromRgb(0xF1, 0xF5, 0xF9), Color.FromRgb(0x33, 0x41, 0x55));
            _btnSavePlanA.Padding = new Thickness(7, 2, 7, 2);
            _btnSavePlanA.FontSize = 10.5;
            _btnSavePlanA.ToolTip = "Lưu phương án hiện tại làm Phương án A để so sánh với gói vay khác";
            _btnSavePlanA.Click += delegate { SavePlanA(); };
            DockPanel.SetDock(_btnSavePlanA, Dock.Left);
            capBar.Children.Add(_btnSavePlanA);

            _txtResultCaption = new TextBlock
            {
                Text = "Tháng đầu phải trả",
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            capBar.Children.Add(_txtResultCaption);
            resStack.Children.Add(capBar);

            _txtResultMain = new TextBlock
            {
                Text = "0 đ",
                FontSize = 29,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x11, 0x18, 0x27)),
                TextAlignment = TextAlignment.Right,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 1, 0, 1)
            };
            _txtResultSub = new TextBlock
            {
                Text = "",
                FontSize = 11.2,
                Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                TextAlignment = TextAlignment.Right,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 0, 7)
            };

            Border sumStrip = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xEA, 0xEE, 0xF3)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 5, 10, 5)
            };
            Grid sumCols = new Grid();
            sumCols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sumCols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel leftSum = new StackPanel();
            leftSum.Children.Add(new TextBlock { Text = "Tổng tiền lãi", FontSize = 10.5, Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)) });
            _txtTotalInterest = new TextBlock { Text = "0 đ", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0xC2, 0x41, 0x0C)) };
            leftSum.Children.Add(_txtTotalInterest);
            Grid.SetColumn(leftSum, 0);

            StackPanel rightSum = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
            rightSum.Children.Add(new TextBlock { Text = "Tổng gốc + lãi", FontSize = 10.5, Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)), TextAlignment = TextAlignment.Right });
            _txtTotalPayment = new TextBlock { Text = "0 đ", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)), TextAlignment = TextAlignment.Right };
            rightSum.Children.Add(_txtTotalPayment);
            Grid.SetColumn(rightSum, 1);

            sumCols.Children.Add(leftSum);
            sumCols.Children.Add(rightSum);
            sumStrip.Child = sumCols;

            resStack.Children.Add(_txtResultMain);
            resStack.Children.Add(_txtResultSub);
            resStack.Children.Add(sumStrip);
            _resultCard.Child = resStack;

            Grid.SetRow(_resultCard, 4);
            root.Children.Add(_resultCard);

            // 5. Three primary input rows
            StackPanel inputsPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 5) };

            TextBlock dummy1, dummy2;
            _rowPrincipal = CreateInputRow("Số tiền vay", "VNĐ", InputField.Principal, 41, out _barPrincipal, out dummy1, out _valPrincipal, out _unitPrincipal);
            _unitPrincipal.ToolTip = "Bấm để chuyển đơn vị VNĐ / Triệu";
            _unitPrincipal.Click += OnTogglePrincipalUnit;

            _rowRate = CreateInputRow("Lãi suất", "%/năm", InputField.InterestRate, 41, out _barRate, out _lblRateTitle, out _valRate, out _unitRate);
            _unitRate.ToolTip = "Bấm để chuyển đơn vị %/năm / %/tháng";
            _unitRate.Click += OnToggleRateUnit;

            _rowTerm = CreateInputRow("Thời gian vay", "Tháng", InputField.Term, 41, out _barTerm, out dummy2, out _valTerm, out _unitTerm);
            _unitTerm.ToolTip = "Bấm để chuyển đơn vị Tháng / Năm";
            _unitTerm.Click += OnToggleTermUnit;

            inputsPanel.Children.Add(_rowPrincipal);
            inputsPanel.Children.Add(_rowRate);
            inputsPanel.Children.Add(_rowTerm);

            Grid.SetRow(inputsPanel, 5);
            root.Children.Add(inputsPanel);

            // 6. Collapsible Banking Options Drawer (Promo / Grace / Actual 365 / Date)
            StackPanel drawerContainer = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };

            _btnToggleDrawer = new Button
            {
                Cursor = Cursors.Hand,
                Focusable = false,
                Background = new SolidColorBrush(Color.FromRgb(0xEA, 0xEF, 0xF5)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xD5, 0xDF, 0xEB)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 5, 10, 5),
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            };
            ControlTemplate dtpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory dbd = new FrameworkElementFactory(typeof(Border));
            dbd.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            dbd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            dbd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            dbd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            dbd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            FrameworkElementFactory dcp = new FrameworkElementFactory(typeof(ContentPresenter));
            dbd.AppendChild(dcp);
            dtpl.VisualTree = dbd;
            _btnToggleDrawer.Template = dtpl;

            _txtDrawerSummary = new TextBlock
            {
                Text = "▸ Tùy chọn ngân hàng: Ưu đãi / Ân hạn gốc / Ngày thực tế 365",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x3A, 0x8A))
            };
            _btnToggleDrawer.Content = _txtDrawerSummary;
            _btnToggleDrawer.Click += delegate { ToggleBankingDrawer(); };
            drawerContainer.Children.Add(_btnToggleDrawer);

            _bankingDrawer = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xD5, 0xDF, 0xEB)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 7, 8, 7),
                Margin = new Thickness(0, 4, 0, 0),
                Visibility = Visibility.Collapsed
            };

            StackPanel drawerBody = new StackPanel();

            // Row A: Promo toggle + Day count + Date
            DockPanel optTop = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            _chkPromo = new CheckBox
            {
                Content = "Lãi ưu đãi 2 giai đoạn",
                FontSize = 11.8,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                VerticalAlignment = VerticalAlignment.Center,
                Focusable = false
            };
            _chkPromo.Checked += delegate { SetPromoEnabled(true); };
            _chkPromo.Unchecked += delegate { SetPromoEnabled(false); };
            DockPanel.SetDock(_chkPromo, Dock.Left);
            optTop.Children.Add(_chkPromo);

            StackPanel rightOpts = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            _btnDayCount = CreateSmallPillButton("Chuẩn /12", Color.FromRgb(0xE2, 0xE8, 0xF0), Color.FromRgb(0x33, 0x41, 0x55));
            _btnDayCount.FontSize = 11;
            _btnDayCount.Margin = new Thickness(0, 0, 5, 0);
            _btnDayCount.ToolTip = "Bấm để chuyển giữa Chuẩn tháng (/12) và Ngày thực tế /365 (Thông tư 14/2017/TT-NHNN)";
            _btnDayCount.Click += delegate
            {
                _useActual365 = !_useActual365;
                UpdateBankingDrawerVisuals();
                Recalculate();
            };

            _dpDisbursement = new DatePicker
            {
                SelectedDate = _disbursementDate,
                Width = 104,
                Height = 24,
                FontSize = 11,
                VerticalContentAlignment = VerticalAlignment.Center,
                ToolTip = "Ngày giải ngân dự kiến"
            };
            _dpDisbursement.SelectedDateChanged += delegate
            {
                if (_dpDisbursement.SelectedDate.HasValue)
                {
                    _disbursementDate = _dpDisbursement.SelectedDate.Value.Date;
                    Recalculate();
                }
            };
            rightOpts.Children.Add(_btnDayCount);
            rightOpts.Children.Add(_dpDisbursement);
            DockPanel.SetDock(rightOpts, Dock.Right);
            optTop.Children.Add(rightOpts);
            drawerBody.Children.Add(optTop);

            // Row B: 3 compact clickable calculator inputs (Promo Rate | Promo Months | Grace Months)
            Grid subInputs = new Grid();
            subInputs.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            subInputs.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(5) });
            subInputs.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            subInputs.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(5) });
            subInputs.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _rowPromoRate = CreateCompactField("Lãi ưu đãi", "%/năm", InputField.PromoRate, out _barPromoRate, out _valPromoRate, out _unitPromoRateLbl);
            Grid.SetColumn(_rowPromoRate, 0);

            TextBlock dummyUnit1, dummyUnit2;
            _rowPromoMonths = CreateCompactField("TG ưu đãi", "tháng", InputField.PromoMonths, out _barPromoMonths, out _valPromoMonths, out dummyUnit1);
            Grid.SetColumn(_rowPromoMonths, 2);

            _rowGraceMonths = CreateCompactField("Ân hạn gốc", "tháng", InputField.GraceMonths, out _barGraceMonths, out _valGraceMonths, out dummyUnit2);
            Grid.SetColumn(_rowGraceMonths, 4);

            subInputs.Children.Add(_rowPromoRate);
            subInputs.Children.Add(_rowPromoMonths);
            subInputs.Children.Add(_rowGraceMonths);
            drawerBody.Children.Add(subInputs);

            _bankingDrawer.Child = drawerBody;
            drawerContainer.Children.Add(_bankingDrawer);

            Grid.SetRow(drawerContainer, 6);
            root.Children.Add(drawerContainer);

            // 7. Classic 4x5 Calculator Keypad
            Grid keypad = new Grid();
            for (int r = 0; r < 5; r++)
                keypad.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            for (int c = 0; c < 4; c++)
                keypad.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            AddCalcKey(keypad, 0, 0, "AC", KeyStyleKind.Func, "Xóa tất cả về 0", delegate { ClearAll(); });
            AddCalcKey(keypad, 0, 1, "CE", KeyStyleKind.Func, "Xóa ô đang chọn", delegate { ClearCurrentField(); });
            AddCalcKey(keypad, 0, 2, "⌫", KeyStyleKind.Func, "Xóa 1 chữ số (Backspace)", delegate { Backspace(); });
            AddCalcKey(keypad, 0, 3, "↑", KeyStyleKind.Func, "Chuyển lên ô trên", delegate { MoveField(-1); });

            AddCalcKey(keypad, 1, 0, "7", KeyStyleKind.Digit, null, delegate { AppendDigit("7"); });
            AddCalcKey(keypad, 1, 1, "8", KeyStyleKind.Digit, null, delegate { AppendDigit("8"); });
            AddCalcKey(keypad, 1, 2, "9", KeyStyleKind.Digit, null, delegate { AppendDigit("9"); });
            AddCalcKey(keypad, 1, 3, "↓", KeyStyleKind.Func, "Chuyển xuống ô dưới", delegate { MoveField(1); });

            AddCalcKey(keypad, 2, 0, "4", KeyStyleKind.Digit, null, delegate { AppendDigit("4"); });
            AddCalcKey(keypad, 2, 1, "5", KeyStyleKind.Digit, null, delegate { AppendDigit("5"); });
            AddCalcKey(keypad, 2, 2, "6", KeyStyleKind.Digit, null, delegate { AppendDigit("6"); });
            AddCalcKey(keypad, 2, 3, "Zalo", KeyStyleKind.Action, "Sao chép bảng tư vấn chuẩn Zalo (Ctrl+C)", delegate { CopySummary(); });

            AddCalcKey(keypad, 3, 0, "1", KeyStyleKind.Digit, null, delegate { AppendDigit("1"); });
            AddCalcKey(keypad, 3, 1, "2", KeyStyleKind.Digit, null, delegate { AppendDigit("2"); });
            AddCalcKey(keypad, 3, 2, "3", KeyStyleKind.Digit, null, delegate { AppendDigit("3"); });
            AddCalcKey(keypad, 3, 3, "Lịch", KeyStyleKind.Action, "Xem lịch trả nợ, tất toán sớm & in PDF", delegate { OpenSchedule(); });

            AddCalcKey(keypad, 4, 0, "000", KeyStyleKind.Digit, "Nhập nhanh 3 số 0", delegate { AppendTripleZero(); });
            AddCalcKey(keypad, 4, 1, "0", KeyStyleKind.Digit, null, delegate { AppendDigit("0"); });
            AddCalcKey(keypad, 4, 2, ".", KeyStyleKind.Digit, "Dấu thập phân", delegate { AppendDecimalPoint(); });
            AddCalcKey(keypad, 4, 3, "=", KeyStyleKind.Equals, "Tính toán (Enter)", delegate { OnEqualsPressed(); });

            Grid.SetRow(keypad, 7);
            root.Children.Add(keypad);

            // 8. Lunar Repayment Alarm Status Strip
            _lunarBar = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xFB, 0xEB)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xFD, 0xE6, 0x8A)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(9, 4, 6, 4),
                Margin = new Thickness(0, 5, 0, 0)
            };
            DockPanel lunarDock = new DockPanel { LastChildFill = false };
            _txtLunarStatus = new TextBlock
            {
                Text = "Âm lịch: ...",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x92, 0x40, 0x0E)),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(_txtLunarStatus, Dock.Left);
            lunarDock.Children.Add(_txtLunarStatus);

            _btnLunarAlarm = CreateSmallPillButton("Báo động ÂL", Color.FromRgb(0xEA, 0x58, 0x0C), Colors.White);
            _btnLunarAlarm.FontSize = 10.6;
            _btnLunarAlarm.Padding = new Thickness(9, 2.5, 9, 2.5);
            _btnLunarAlarm.ToolTip = "Cài đặt báo động trả nợ đầu tháng Âm lịch (Mùng 1–3 ÂL), xem 12 kỳ sắp tới & xuất lịch .ics";
            _btnLunarAlarm.Click += delegate { OpenLunarAlarmWindow(); };
            DockPanel.SetDock(_btnLunarAlarm, Dock.Right);
            lunarDock.Children.Add(_btnLunarAlarm);
            _lunarBar.Child = lunarDock;
            Grid.SetRow(_lunarBar, 8);
            root.Children.Add(_lunarBar);

            // 9. Status hint
            _txtStatus = new TextBlock
            {
                Text = "Bấm ô cần nhập rồi dùng bàn phím số • Bấm đơn vị để đổi VNĐ/Triệu, %/năm, Tháng/Năm",
                FontSize = 10.3,
                Foreground = new SolidColorBrush(Color.FromRgb(0x6B, 0x72, 0x80)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 4),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetRow(_txtStatus, 9);
            root.Children.Add(_txtStatus);

            // 10. Copyright & Contact Footer Bar
            Border copyBar = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xEA, 0xEE, 0xF4)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xD8, 0xE0, 0xEA)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(9, 4, 6, 4)
            };
            DockPanel copyDock = new DockPanel { LastChildFill = false };
            TextBlock lblCopy = new TextBlock
            {
                Text = "© Bản quyền thuộc về Khánh Trịnh - 0919616090",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(lblCopy, Dock.Left);
            copyDock.Children.Add(lblCopy);

            Button btnContact = CreateSmallPillButton("Liên hệ", Color.FromRgb(0x00, 0x67, 0xC0), Colors.White);
            btnContact.FontSize = 10.8;
            btnContact.Padding = new Thickness(9, 3, 9, 3);
            btnContact.ToolTip = "Xem giới thiệu phần mềm và thông tin liên hệ Khánh Trịnh";
            btnContact.Click += delegate { OpenContact(); };
            DockPanel.SetDock(btnContact, Dock.Right);
            copyDock.Children.Add(btnContact);

            copyBar.Child = copyDock;
            Grid.SetRow(copyBar, 10);
            root.Children.Add(copyBar);

            Content = root;
        }

        private enum KeyStyleKind { Digit, Func, Action, Equals }

        private void AddCalcKey(Grid keypad, int row, int col, string label, KeyStyleKind kind, string tooltip, Action onClick)
        {
            Color bg, hover, pressed, borderCol, fg;
            double fontSize = 18.5;
            FontWeight weight = FontWeights.SemiBold;

            if (kind == KeyStyleKind.Digit)
            {
                bg = Colors.White;
                hover = Color.FromRgb(0xF9, 0xFA, 0xFB);
                pressed = Color.FromRgb(0xEE, 0xF0, 0xF3);
                borderCol = Color.FromRgb(0xE2, 0xE5, 0xE9);
                fg = Color.FromRgb(0x11, 0x18, 0x27);
                if (label == "000") fontSize = 15.5;
            }
            else if (kind == KeyStyleKind.Equals)
            {
                bg = Color.FromRgb(0x00, 0x67, 0xC0);
                hover = Color.FromRgb(0x18, 0x76, 0xC8);
                pressed = Color.FromRgb(0x00, 0x56, 0xA3);
                borderCol = Color.FromRgb(0x00, 0x5A, 0xA8);
                fg = Colors.White;
                fontSize = 23;
            }
            else if (kind == KeyStyleKind.Action)
            {
                bg = Color.FromRgb(0xF1, 0xF5, 0xF9);
                hover = Color.FromRgb(0xE2, 0xE8, 0xF0);
                pressed = Color.FromRgb(0xD5, 0xDF, 0xEB);
                borderCol = Color.FromRgb(0xDC, 0xE2, 0xE9);
                fg = Color.FromRgb(0x00, 0x5A, 0x9E);
                fontSize = 13;
            }
            else
            {
                bg = Color.FromRgb(0xF9, 0xF9, 0xF9);
                hover = Color.FromRgb(0xF0, 0xF1, 0xF3);
                pressed = Color.FromRgb(0xE5, 0xE7, 0xEB);
                borderCol = Color.FromRgb(0xE2, 0xE5, 0xE9);
                fg = Color.FromRgb(0x33, 0x41, 0x55);
                fontSize = (label == "⌫" || label == "↑" || label == "↓") ? 16.5 : 14;
            }

            Button btn = new Button
            {
                Content = label,
                FontSize = fontSize,
                FontWeight = weight,
                Foreground = new SolidColorBrush(fg),
                Margin = new Thickness(3),
                Cursor = Cursors.Hand,
                Focusable = false,
                ToolTip = tooltip
            };

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "bd";
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            bd.SetValue(Border.BackgroundProperty, new SolidColorBrush(bg));
            bd.SetValue(Border.BorderBrushProperty, new SolidColorBrush(borderCol));
            bd.SetValue(Border.BorderThicknessProperty, new Thickness(1, 1, 1, 1.5));

            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;

            Trigger hoverTrig = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrig.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(hover), "bd"));
            tpl.Triggers.Add(hoverTrig);

            Trigger pressTrig = new Trigger { Property = System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty, Value = true };
            pressTrig.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(pressed), "bd"));
            tpl.Triggers.Add(pressTrig);

            btn.Template = tpl;
            btn.Click += delegate { onClick(); };

            Grid.SetRow(btn, row);
            Grid.SetColumn(btn, col);
            keypad.Children.Add(btn);
        }

        private Border CreateInputRow(
            string label,
            string unitText,
            InputField field,
            double height,
            out Border accentBar,
            out TextBlock labelBlock,
            out TextBlock valueText,
            out Button unitButton)
        {
            Border rowBorder = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE5, 0xE9)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Margin = new Thickness(0, 0, 0, 4),
                Cursor = Cursors.Hand
            };

            Grid g = new Grid { Height = height };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            accentBar = new Border
            {
                Width = 4,
                CornerRadius = new CornerRadius(2),
                Margin = new Thickness(4, 6, 8, 6),
                Background = Brushes.Transparent
            };
            Grid.SetColumn(accentBar, 0);

            labelBlock = new TextBlock
            {
                Text = label,
                FontSize = 12.5,
                FontWeight = FontWeights.Medium,
                Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(labelBlock, 1);

            valueText = new TextBlock
            {
                Text = "0",
                FontSize = 16.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x11, 0x18, 0x27)),
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Right,
                Margin = new Thickness(8, 0, 8, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(valueText, 2);

            unitButton = CreateSmallPillButton(unitText, Color.FromRgb(0xF1, 0xF5, 0xF9), Color.FromRgb(0x33, 0x41, 0x55));
            unitButton.MinWidth = 62;
            unitButton.Margin = new Thickness(0, 5, 7, 5);
            Grid.SetColumn(unitButton, 3);

            g.Children.Add(accentBar);
            g.Children.Add(labelBlock);
            g.Children.Add(valueText);
            g.Children.Add(unitButton);

            rowBorder.Child = g;
            rowBorder.MouseLeftButtonDown += delegate { UpdateFieldSelection(field, true); };
            return rowBorder;
        }

        private Border CreateCompactField(
            string label,
            string unit,
            InputField field,
            out Border accentBar,
            out TextBlock valueText,
            out TextBlock unitText)
        {
            Border bd = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xD8, 0xE0, 0xEA)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(6, 4, 7, 4),
                Cursor = Cursors.Hand
            };

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            accentBar = new Border
            {
                Width = 3,
                CornerRadius = new CornerRadius(1.5),
                Margin = new Thickness(0, 1, 5, 1),
                Background = Brushes.Transparent
            };
            Grid.SetColumn(accentBar, 0);

            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 10.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B))
            });

            DockPanel valRow = new DockPanel();
            unitText = new TextBlock
            {
                Text = " " + unit,
                FontSize = 10.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(2, 0, 0, 1)
            };
            DockPanel.SetDock(unitText, Dock.Right);
            valRow.Children.Add(unitText);

            valueText = new TextBlock
            {
                Text = "0",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x11, 0x18, 0x27))
            };
            valRow.Children.Add(valueText);
            sp.Children.Add(valRow);

            Grid.SetColumn(sp, 1);
            g.Children.Add(accentBar);
            g.Children.Add(sp);

            bd.Child = g;
            bd.MouseLeftButtonDown += delegate
            {
                if ((field == InputField.PromoRate || field == InputField.PromoMonths) && !_usePromoRate)
                {
                    _chkPromo.IsChecked = true;
                }
                UpdateFieldSelection(field, true);
            };
            return bd;
        }

        private Button CreateSmallPillButton(string text, Color bg, Color fg)
        {
            Button btn = new Button
            {
                Content = text,
                FontSize = 11.2,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(fg),
                Background = new SolidColorBrush(bg),
                Padding = new Thickness(8, 4, 8, 4),
                Cursor = Cursors.Hand,
                Focusable = false
            };

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "bd";
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;

            Trigger hoverTrig = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrig.Setters.Add(new Setter(UIElement.OpacityProperty, 0.85, "bd"));
            tpl.Triggers.Add(hoverTrig);

            btn.Template = tpl;
            return btn;
        }

        private Button CreateSegmentButton(string text, string tooltip)
        {
            Button btn = new Button
            {
                Content = text,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(4, 5, 4, 5),
                Cursor = Cursors.Hand,
                Focusable = false,
                ToolTip = tooltip
            };

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;

            btn.Template = tpl;
            return btn;
        }

        private void ToggleBankingDrawer()
        {
            _bankingDrawerOpen = !_bankingDrawerOpen;
            _bankingDrawer.Visibility = _bankingDrawerOpen ? Visibility.Visible : Visibility.Collapsed;
            if (_bankingDrawerOpen)
            {
                if (Height < 950) Height = 950;
            }
            else
            {
                if (_activeField == InputField.PromoRate || _activeField == InputField.PromoMonths || _activeField == InputField.GraceMonths)
                    UpdateFieldSelection(InputField.Principal, false);
                if (Height > 868) Height = 868;
            }
            UpdateBankingDrawerVisuals();
        }

        private void SetPromoEnabled(bool enabled)
        {
            _usePromoRate = enabled;
            if (!enabled && (_activeField == InputField.PromoRate || _activeField == InputField.PromoMonths))
                UpdateFieldSelection(InputField.InterestRate, false);
            UpdateBankingDrawerVisuals();
            Recalculate();
        }

        private void UpdateBankingDrawerVisuals()
        {
            _lblRateTitle.Text = _usePromoRate ? "Lãi thả nổi" : "Lãi suất";
            _rowPromoRate.Opacity = _usePromoRate ? 1.0 : 0.45;
            _rowPromoMonths.Opacity = _usePromoRate ? 1.0 : 0.45;
            _unitPromoRateLbl.Text = _rateIsAnnual ? " %/năm" : " %/th";

            _btnDayCount.Content = _useActual365 ? "Thực tế /365" : "Chuẩn /12";
            _btnDayCount.Background = new SolidColorBrush(_useActual365 ? Color.FromRgb(0xDB, 0xEA, 0xFE) : Color.FromRgb(0xE2, 0xE8, 0xF0));
            _btnDayCount.Foreground = new SolidColorBrush(_useActual365 ? Color.FromRgb(0x1D, 0x4E, 0xD8) : Color.FromRgb(0x33, 0x41, 0x55));

            string arrow = _bankingDrawerOpen ? "▾ " : "▸ ";
            int grace = (int)ParseRaw(_graceMonthsRaw);
            if (_usePromoRate || grace > 0 || _useActual365)
            {
                string s = arrow + "Nghiệp vụ: ";
                if (_usePromoRate) s += "ƯĐ " + _promoRateRaw + "% (" + _promoMonthsRaw + "th)  ";
                if (grace > 0) s += "• Ân hạn " + grace + "th  ";
                if (_useActual365) s += "• Chuẩn 365 ngày";
                _txtDrawerSummary.Text = s.Trim();
            }
            else
            {
                _txtDrawerSummary.Text = arrow + "Tùy chọn ngân hàng: Ưu đãi 2 giai đoạn • Ân hạn gốc • Chuẩn 365 ngày";
            }
        }

        private void SetMethod(LoanMethod method)
        {
            _method = method;
            UpdateMethodButtons();
            Recalculate();
        }

        private void UpdateMethodButtons()
        {
            StyleSegment(_btnMethodReducing, _method == LoanMethod.ReducingBalance);
            StyleSegment(_btnMethodEqual, _method == LoanMethod.EqualInstallment);
            StyleSegment(_btnMethodFlat, _method == LoanMethod.FlatRate);
        }

        private void StyleSegment(Button btn, bool active)
        {
            if (active)
            {
                btn.Background = Brushes.White;
                btn.Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0));
            }
            else
            {
                btn.Background = Brushes.Transparent;
                btn.Foreground = new SolidColorBrush(Color.FromRgb(0x4B, 0x55, 0x63));
            }
        }

        private void UpdateFieldSelection(InputField field, bool replaceOnNext)
        {
            _activeField = field;
            _replaceOnNextDigit = replaceOnNext;

            StyleInputRow(_rowPrincipal, _barPrincipal, field == InputField.Principal);
            StyleInputRow(_rowRate, _barRate, field == InputField.InterestRate);
            StyleInputRow(_rowTerm, _barTerm, field == InputField.Term);
            StyleInputRow(_rowPromoRate, _barPromoRate, field == InputField.PromoRate);
            StyleInputRow(_rowPromoMonths, _barPromoMonths, field == InputField.PromoMonths);
            StyleInputRow(_rowGraceMonths, _barGraceMonths, field == InputField.GraceMonths);
        }

        private void StyleInputRow(Border row, Border bar, bool selected)
        {
            if (selected)
            {
                row.Background = new SolidColorBrush(Color.FromRgb(0xEF, 0xF6, 0xFF));
                row.BorderBrush = new SolidColorBrush(Color.FromRgb(0x93, 0xC5, 0xFD));
                bar.Background = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0));
            }
            else
            {
                row.Background = Brushes.White;
                row.BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE5, 0xE9));
                bar.Background = Brushes.Transparent;
            }
        }

        private string GetActiveRaw()
        {
            if (_activeField == InputField.Principal) return _principalRaw;
            if (_activeField == InputField.InterestRate) return _rateRaw;
            if (_activeField == InputField.Term) return _termRaw;
            if (_activeField == InputField.PromoRate) return _promoRateRaw;
            if (_activeField == InputField.PromoMonths) return _promoMonthsRaw;
            return _graceMonthsRaw;
        }

        private void SetActiveRaw(string value)
        {
            if (_activeField == InputField.Principal) _principalRaw = value;
            else if (_activeField == InputField.InterestRate) _rateRaw = value;
            else if (_activeField == InputField.Term) _termRaw = value;
            else if (_activeField == InputField.PromoRate) _promoRateRaw = value;
            else if (_activeField == InputField.PromoMonths) _promoMonthsRaw = value;
            else _graceMonthsRaw = value;
        }

        private void AppendDigit(string digit)
        {
            string cur = _replaceOnNextDigit ? "0" : GetActiveRaw();
            _replaceOnNextDigit = false;
            cur = (cur == "0") ? digit : (cur + digit);

            if (!ValidateRawLength(cur)) return;
            SetActiveRaw(cur);
            UpdateBankingDrawerVisuals();
            Recalculate();
        }

        private void AppendTripleZero()
        {
            if (_activeField == InputField.Principal && !_principalInMillions)
            {
                string cur = _replaceOnNextDigit ? "0" : _principalRaw;
                _replaceOnNextDigit = false;
                if (cur == "0" || cur.IndexOf('.') >= 0) return;

                string next = cur + "000";
                if (!ValidateRawLength(next)) return;
                _principalRaw = next;
                Recalculate();
            }
            else
            {
                AppendDigit("0");
            }
        }

        private void AppendDecimalPoint()
        {
            if (_activeField == InputField.Principal && !_principalInMillions)
            {
                ShowTemporaryStatus("Đơn vị VNĐ nhập số nguyên (bấm chữ VNĐ để đổi sang Triệu nếu cần số lẻ)");
                return;
            }
            if ((_activeField == InputField.Term && !_termIsYears) ||
                _activeField == InputField.PromoMonths ||
                _activeField == InputField.GraceMonths)
            {
                ShowTemporaryStatus("Số tháng là số nguyên");
                return;
            }

            string cur = _replaceOnNextDigit ? "0" : GetActiveRaw();
            _replaceOnNextDigit = false;
            if (cur.IndexOf('.') >= 0) return;
            SetActiveRaw(cur + ".");
            Recalculate();
        }

        private void Backspace()
        {
            _replaceOnNextDigit = false;
            string cur = GetActiveRaw();
            cur = (cur.Length <= 1) ? "0" : cur.Substring(0, cur.Length - 1);
            if (string.IsNullOrEmpty(cur) || cur == "-") cur = "0";
            SetActiveRaw(cur);
            UpdateBankingDrawerVisuals();
            Recalculate();
        }

        private void ClearCurrentField()
        {
            _replaceOnNextDigit = false;
            SetActiveRaw("0");
            UpdateBankingDrawerVisuals();
            Recalculate();
        }

        private void ClearAll()
        {
            _principalRaw = "0";
            _rateRaw = "0";
            _termRaw = "0";
            _promoRateRaw = "0";
            _promoMonthsRaw = "0";
            _graceMonthsRaw = "0";
            _replaceOnNextDigit = false;
            UpdateFieldSelection(InputField.Principal, false);
            UpdateBankingDrawerVisuals();
            Recalculate();
            ShowTemporaryStatus("Đã xóa tất cả về 0");
        }

        private void MoveField(int delta)
        {
            InputField[] order = _bankingDrawerOpen
                ? (_usePromoRate
                    ? new InputField[] { InputField.Principal, InputField.InterestRate, InputField.Term, InputField.PromoRate, InputField.PromoMonths, InputField.GraceMonths }
                    : new InputField[] { InputField.Principal, InputField.InterestRate, InputField.Term, InputField.GraceMonths })
                : new InputField[] { InputField.Principal, InputField.InterestRate, InputField.Term };

            int idx = Array.IndexOf(order, _activeField);
            if (idx < 0) idx = 0;
            int next = (idx + delta + order.Length) % order.Length;
            UpdateFieldSelection(order[next], true);
        }

        private bool ValidateRawLength(string candidate)
        {
            decimal parsed;
            if (!decimal.TryParse(candidate, NumberStyles.Number, CultureInfo.InvariantCulture, out parsed))
                return false;

            if (_activeField == InputField.Principal)
            {
                decimal maxVal = _principalInMillions ? 100000000m : 100000000000000m;
                if (parsed > maxVal) { ShowTemporaryStatus("Số tiền vượt quá giới hạn cho phép"); return false; }
            }
            else if (_activeField == InputField.InterestRate || _activeField == InputField.PromoRate)
            {
                if (parsed > 1000m) { ShowTemporaryStatus("Lãi suất tối đa 1000%"); return false; }
                int dot = candidate.IndexOf('.');
                if (dot >= 0 && candidate.Length - dot - 1 > 4) return false;
            }
            else if (_activeField == InputField.Term)
            {
                decimal maxVal = _termIsYears ? 50m : 600m;
                if (parsed > maxVal) { ShowTemporaryStatus(_termIsYears ? "Tối đa 50 năm" : "Tối đa 600 tháng"); return false; }
            }
            else if (_activeField == InputField.PromoMonths || _activeField == InputField.GraceMonths)
            {
                if (parsed > 600m) { ShowTemporaryStatus("Tối đa 600 tháng"); return false; }
            }
            return true;
        }

        private void OnTogglePrincipalUnit(object sender, RoutedEventArgs e)
        {
            decimal val = ParseRaw(_principalRaw);
            _principalInMillions = !_principalInMillions;
            if (_principalInMillions)
            {
                _principalRaw = FormatCleanDecimal(val / 1000000m, 3);
                _unitPrincipal.Content = "Triệu";
            }
            else
            {
                _principalRaw = Math.Round(val * 1000000m, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
                _unitPrincipal.Content = "VNĐ";
            }
            UpdateFieldSelection(InputField.Principal, false);
            Recalculate();
        }

        private void OnToggleRateUnit(object sender, RoutedEventArgs e)
        {
            decimal val = ParseRaw(_rateRaw);
            decimal pVal = ParseRaw(_promoRateRaw);
            _rateIsAnnual = !_rateIsAnnual;
            if (_rateIsAnnual)
            {
                _rateRaw = FormatCleanDecimal(val * 12m, 2);
                _promoRateRaw = FormatCleanDecimal(pVal * 12m, 2);
                _unitRate.Content = "%/năm";
            }
            else
            {
                _rateRaw = FormatCleanDecimal(val / 12m, 3);
                _promoRateRaw = FormatCleanDecimal(pVal / 12m, 3);
                _unitRate.Content = "%/tháng";
            }
            UpdateFieldSelection(InputField.InterestRate, false);
            UpdateBankingDrawerVisuals();
            Recalculate();
        }

        private void OnToggleTermUnit(object sender, RoutedEventArgs e)
        {
            decimal val = ParseRaw(_termRaw);
            _termIsYears = !_termIsYears;
            if (_termIsYears)
            {
                _termRaw = FormatCleanDecimal(val / 12m, 2);
                _unitTerm.Content = "Năm";
            }
            else
            {
                _termRaw = Math.Round(val * 12m, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
                _unitTerm.Content = "Tháng";
            }
            UpdateFieldSelection(InputField.Term, false);
            Recalculate();
        }

        private string FormatCleanDecimal(decimal val, int maxDecimals)
        {
            decimal rounded = Math.Round(val, maxDecimals, MidpointRounding.AwayFromZero);
            string s = rounded.ToString("0." + new string('#', maxDecimals), CultureInfo.InvariantCulture);
            return string.IsNullOrEmpty(s) ? "0" : s;
        }

        private decimal ParseRaw(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return 0m;
            decimal v;
            return decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out v) ? v : 0m;
        }

        private void Recalculate()
        {
            _valPrincipal.Text = LoanCalculator.FormatDecimalInput(_principalRaw, !_principalInMillions);
            _valRate.Text = LoanCalculator.FormatDecimalInput(_rateRaw, false);
            _valTerm.Text = LoanCalculator.FormatDecimalInput(_termRaw, false);
            _valPromoRate.Text = LoanCalculator.FormatDecimalInput(_promoRateRaw, false);
            _valPromoMonths.Text = LoanCalculator.FormatDecimalInput(_promoMonthsRaw, false);
            _valGraceMonths.Text = LoanCalculator.FormatDecimalInput(_graceMonthsRaw, false);

            decimal principalInput = ParseRaw(_principalRaw);
            LoanRequest req = new LoanRequest
            {
                PrincipalVnd = _principalInMillions ? (principalInput * 1000000m) : principalInput,
                MainRateInput = ParseRaw(_rateRaw),
                RateIsAnnual = _rateIsAnnual,
                TermInput = ParseRaw(_termRaw),
                TermIsYears = _termIsYears,
                Method = _method,
                UsePromoRate = _usePromoRate,
                PromoRateInput = ParseRaw(_promoRateRaw),
                PromoMonths = (int)Math.Round(ParseRaw(_promoMonthsRaw), 0),
                GraceMonths = (int)Math.Round(ParseRaw(_graceMonthsRaw), 0),
                UseActual365 = _useActual365,
                DisbursementDate = _disbursementDate
            };

            _lastResult = LoanCalculator.Calculate(req);

            if (!_lastResult.IsValid)
            {
                _txtResultCaption.Text = _lastResult.ErrorMessage;
                _txtResultMain.Text = "0 đ";
                _txtResultSub.Text = " ";
                _txtTotalInterest.Text = "0 đ";
                _txtTotalPayment.Text = "0 đ";
                return;
            }

            if (_lastResult.EffectiveGraceMonths > 0)
            {
                _txtResultCaption.Text = string.Format("Tháng 1 (Ân hạn gốc {0} tháng — chỉ trả lãi)", _lastResult.EffectiveGraceMonths);
                _txtResultMain.Text = LoanCalculator.FormatVndWithUnit(_lastResult.FirstMonthPayment);
                _txtResultSub.Text = string.Format(
                    "Sau ân hạn (Kỳ {0}): {1}  •  Cao nhất: {2}",
                    _lastResult.EffectiveGraceMonths + 1,
                    LoanCalculator.FormatVndWithUnit(_lastResult.Schedule[_lastResult.EffectiveGraceMonths].TotalPayment),
                    LoanCalculator.FormatVndWithUnit(_lastResult.MaxMonthlyPayment));
            }
            else if (_lastResult.EffectivePromoMonths > 0 && _lastResult.EffectivePromoMonths < _lastResult.TotalMonths)
            {
                _txtResultCaption.Text = string.Format("Tháng đầu ưu đãi ({0} tháng đầu)", _lastResult.EffectivePromoMonths);
                _txtResultMain.Text = LoanCalculator.FormatVndWithUnit(_lastResult.FirstMonthPayment);
                _txtResultSub.Text = string.Format(
                    "Sau ưu đãi (Kỳ {0}): {1}  •  Cao nhất: {2}",
                    _lastResult.EffectivePromoMonths + 1,
                    LoanCalculator.FormatVndWithUnit(_lastResult.PostPromoPayment),
                    LoanCalculator.FormatVndWithUnit(_lastResult.MaxMonthlyPayment));
            }
            else if (_method == LoanMethod.ReducingBalance)
            {
                _txtResultCaption.Text = "Tháng đầu phải trả (giảm dần)";
                _txtResultMain.Text = LoanCalculator.FormatVndWithUnit(_lastResult.FirstMonthPayment);
                _txtResultSub.Text = string.Format(
                    "Tháng cuối: {0}  •  Gốc/tháng: {1}",
                    LoanCalculator.FormatVndWithUnit(_lastResult.LastMonthPayment),
                    LoanCalculator.FormatVndWithUnit(_lastResult.FixedMonthlyPrincipal));
            }
            else if (_method == LoanMethod.EqualInstallment)
            {
                _txtResultCaption.Text = "Phải trả đều mỗi tháng (EMI)";
                _txtResultMain.Text = LoanCalculator.FormatVndWithUnit(_lastResult.FirstMonthPayment);
                _txtResultSub.Text = string.Format(
                    "Kỳ hạn: {0} tháng  •  {1}",
                    _lastResult.TotalMonths,
                    _useActual365 ? "Quy ước thực tế /365" : "Quy ước chuẩn tháng /12");
            }
            else
            {
                _txtResultCaption.Text = "Phải trả mỗi tháng (Lãi phẳng)";
                _txtResultMain.Text = LoanCalculator.FormatVndWithUnit(_lastResult.FirstMonthPayment);
                _txtResultSub.Text = string.Format(
                    "Gốc: {0}  •  Lãi: {1}/tháng",
                    LoanCalculator.FormatVndWithUnit(_lastResult.FixedMonthlyPrincipal),
                    LoanCalculator.FormatVndWithUnit(_lastResult.Schedule[0].InterestPaid));
            }

            if (_txtResultMain.Text.Length > 17) _txtResultMain.FontSize = 22;
            else if (_txtResultMain.Text.Length > 14) _txtResultMain.FontSize = 25;
            else _txtResultMain.FontSize = 29;

            _txtTotalInterest.Text = LoanCalculator.FormatVndWithUnit(_lastResult.TotalInterest);
            _txtTotalPayment.Text = LoanCalculator.FormatVndWithUnit(_lastResult.TotalPayment);
        }

        private void OnEqualsPressed()
        {
            Recalculate();
            ColorAnimation anim = new ColorAnimation
            {
                From = Color.FromRgb(0xDB, 0xEA, 0xFE),
                To = Colors.White,
                Duration = TimeSpan.FromMilliseconds(320)
            };
            SolidColorBrush brush = new SolidColorBrush(Colors.White);
            _resultCard.Background = brush;
            brush.BeginAnimation(SolidColorBrush.ColorProperty, anim);
            _replaceOnNextDigit = true;
            ShowTemporaryStatus("Đã cập nhật kết quả tính toán!");
        }

        private void SavePlanA()
        {
            if (_lastResult == null || !_lastResult.IsValid)
            {
                ShowTemporaryStatus("Nhập phương án vay hợp lệ trước khi lưu Phương án A");
                return;
            }
            _savedScenarioA = new SavedScenario
            {
                Name = "Phương án A",
                SavedAt = DateTime.Now,
                Result = _lastResult
            };
            _btnSavePlanA.Content = "✓ Đã lưu PA A";
            _btnSavePlanA.Background = new SolidColorBrush(Color.FromRgb(0xDC, 0xFC, 0xE7));
            _btnSavePlanA.Foreground = new SolidColorBrush(Color.FromRgb(0x15, 0x80, 0x3D));
            _btnCompareTop.Background = new SolidColorBrush(Color.FromRgb(0xDC, 0xFC, 0xE7));
            _btnCompareTop.Foreground = new SolidColorBrush(Color.FromRgb(0x15, 0x80, 0x3D));
            ShowTemporaryStatus("Đã lưu Phương án A! Giờ hãy thay đổi thông số rồi bấm [So sánh]");
        }

        private void CopySummary()
        {
            if (_lastResult == null || !_lastResult.IsValid)
            {
                ShowTemporaryStatus("Chưa có kết quả hợp lệ để sao chép");
                return;
            }
            try
            {
                Clipboard.SetText(AdvisoryExporter.BuildZaloText(_lastResult, _sharedMeta));
                ShowTemporaryStatus("Đã sao chép mẫu tư vấn chuẩn Zalo vào Clipboard!");
            }
            catch
            {
                ShowTemporaryStatus("Không thể truy cập Clipboard");
            }
        }

        private void OpenSchedule()
        {
            if (_lastResult == null || !_lastResult.IsValid)
            {
                MessageBox.Show(this, "Vui lòng nhập đầy đủ số tiền vay và thời gian vay hợp lệ trước khi xem lịch trả nợ.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            SyncSharedMetadata();
            ScheduleWindow win = new ScheduleWindow(_lastResult, _sharedMeta, _prepaymentPolicy);
            win.Owner = this;
            win.ShowDialog();
        }

        private void OpenContact()
        {
            ContactWindow win = new ContactWindow();
            win.Owner = this;
            win.ShowDialog();
        }

        private void SetupLunarAlarmTimer()
        {
            _lunarTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
            _lunarTimer.Tick += delegate
            {
                UpdateLunarBar();
                CheckAndShowLunarAlert();
            };
            Loaded += delegate
            {
                _lunarTimer.Start();
                CheckAndShowLunarAlert();
            };
            Closed += delegate
            {
                if (_lunarTimer != null) _lunarTimer.Stop();
            };
        }

        private void UpdateLunarBar()
        {
            if (_txtLunarStatus == null) return;
            LunarDateVi todayLunar = LunarCalendarVi.SolarToLunar(DateTime.Today);
            DateTime nextSolar;
            LunarDateVi nextLunar;
            int daysLeft = LunarCalendarVi.DaysUntilNextLunarFirst(DateTime.Today, out nextSolar, out nextLunar);

            string reason;
            bool alertActive = LunarAlarmStore.ShouldTriggerAlert(_lunarDb, DateTime.Now, out reason);

            if (alertActive)
            {
                _lunarBar.Background = new SolidColorBrush(Color.FromRgb(0xFE, 0xE2, 0xE2));
                _lunarBar.BorderBrush = new SolidColorBrush(Color.FromRgb(0xFC, 0xA5, 0xA5));
                _txtLunarStatus.Foreground = new SolidColorBrush(Color.FromRgb(0xB9, 0x1C, 0x1C));
                _btnLunarAlarm.Background = new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26));
                _txtLunarStatus.Text = string.Format("BÁO ĐỘNG: {0} ({1})", todayLunar.ShortText, daysLeft == 0 ? "Mùng 1 ÂL!" : ("còn " + daysLeft + " ngày tới Mùng 1"));
            }
            else
            {
                _lunarBar.Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xFB, 0xEB));
                _lunarBar.BorderBrush = new SolidColorBrush(Color.FromRgb(0xFD, 0xE6, 0x8A));
                _txtLunarStatus.Foreground = new SolidColorBrush(Color.FromRgb(0x92, 0x40, 0x0E));
                _btnLunarAlarm.Background = new SolidColorBrush(_lunarDb.IsAlarmEnabled ? Color.FromRgb(0xEA, 0x58, 0x0C) : Color.FromRgb(0x64, 0x74, 0x8B));
                _txtLunarStatus.Text = string.Format("ÂL: {0} • Còn {1} ngày tới Mùng 1 ({2:dd/MM})",
                    todayLunar.ShortText, daysLeft, nextSolar);
            }
        }

        private void CheckAndShowLunarAlert()
        {
            if (_alarmPopupShowing) return;
            string reason;
            if (!LunarAlarmStore.IsDueNowForPopup(_lunarDb, DateTime.Now, out reason))
                return;

            _alarmPopupShowing = true;
            try
            {
                List<RepaymentReminderItem> visible = new List<RepaymentReminderItem>();
                for (int i = 0; i < _lunarDb.Reminders.Count; i++)
                {
                    RepaymentReminderItem r = _lunarDb.Reminders[i];
                    if (!r.IsEnabled) continue;
                    if (_currentUser == null || _currentUser.Role == AccountRole.Admin ||
                        string.IsNullOrWhiteSpace(r.OwnerUsername) ||
                        string.Equals(r.OwnerUsername, _currentUser.Username, StringComparison.OrdinalIgnoreCase))
                    {
                        visible.Add(r);
                    }
                }

                LunarAlertPopupWindow popup = new LunarAlertPopupWindow(_lunarDb, visible, reason, false);
                popup.Owner = this;
                popup.ShowDialog();
                if (popup.RequestedOpenSettings)
                    OpenLunarAlarmWindow();
            }
            finally
            {
                _alarmPopupShowing = false;
                UpdateLunarBar();
            }
        }

        private void OpenLunarAlarmWindow()
        {
            LunarAlarmWindow win = new LunarAlarmWindow(_lunarDb, _currentUser, _activeCustomer, _lastResult);
            win.Owner = this;
            win.ShowDialog();
            UpdateLunarBar();
        }

        private void OpenBankingTools(int tabIndex)
        {
            BankingToolsWindow win = new BankingToolsWindow(
                _lastResult,
                _savedScenarioA,
                _activeCustomer,
                _prepaymentPolicy,
                tabIndex,
                ApplyReverseCalculation);
            win.Owner = this;
            win.ShowDialog();
            SyncSharedMetadata();
        }

        private void SyncSharedMetadata()
        {
            _sharedMeta.PrepaymentPolicy = _prepaymentPolicy;
            if (_currentUser != null)
            {
                _sharedMeta.BankName = !string.IsNullOrWhiteSpace(_currentUser.BankBranch)
                    ? _currentUser.BankBranch
                    : (_customerDb != null && _customerDb.Officer != null ? _customerDb.Officer.BankName : "");
                _sharedMeta.OfficerName = !string.IsNullOrWhiteSpace(_currentUser.FullName)
                    ? _currentUser.FullName
                    : _currentUser.Username;
                _sharedMeta.OfficerPhone = !string.IsNullOrWhiteSpace(_currentUser.Phone)
                    ? _currentUser.Phone
                    : (_customerDb != null && _customerDb.Officer != null ? _customerDb.Officer.OfficerPhone : "");
            }
            else if (_customerDb != null && _customerDb.Officer != null)
            {
                _sharedMeta.BankName = _customerDb.Officer.BankName;
                _sharedMeta.OfficerName = _customerDb.Officer.OfficerName;
                _sharedMeta.OfficerPhone = _customerDb.Officer.OfficerPhone;
            }

            if (_activeCustomer != null)
            {
                _sharedMeta.CustomerName = _activeCustomer.DisplayName;
                _sharedMeta.CustomerPhone = _activeCustomer.Phone;
                _sharedMeta.LoanPurpose = _activeCustomer.LoanPurpose;
                _sharedMeta.Notes = _activeCustomer.Notes;
            }
            else
            {
                _sharedMeta.CustomerName = "";
                _sharedMeta.CustomerPhone = "";
                _sharedMeta.LoanPurpose = "";
                _sharedMeta.Notes = "";
            }
        }

        private void UpdateAccountBar()
        {
            if (_txtLoggedUser == null || _currentUser == null) return;
            string roleTag = _currentUser.Role == AccountRole.Admin ? "Admin" : "Chuyên viên";
            string name = string.IsNullOrWhiteSpace(_currentUser.FullName) ? _currentUser.Username : _currentUser.FullName;
            _txtLoggedUser.Text = string.Format("Tài khoản: {0} ({1})", name, roleTag);
        }

        private void OpenAccountManager()
        {
            AccountManagementWindow win = new AccountManagementWindow(_accountDb, _currentUser);
            win.Owner = this;
            win.ShowDialog();
            SyncSharedMetadata();
            UpdateAccountBar();
        }

        private void DoLogout()
        {
            if (MessageBox.Show(this, "Bạn muốn đăng xuất khỏi tài khoản \"" + _currentUser.Username + "\"?", "Đăng xuất", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                RequestedLogout = true;
                Close();
            }
        }

        private void UpdateCustomerStrip()
        {
            if (_activeCustomer != null)
            {
                _customerStrip.Background = new SolidColorBrush(Color.FromRgb(0xF0, 0xF9, 0xFF));
                _customerStrip.BorderBrush = new SolidColorBrush(Color.FromRgb(0x93, 0xC5, 0xFD));
                _txtCustomerNameBar.Text = "KH: " + _activeCustomer.DisplayName;
                _txtCustomerNameBar.Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x5A, 0x9E));

                string sub = "";
                if (!string.IsNullOrWhiteSpace(_activeCustomer.Phone)) sub += _activeCustomer.Phone;
                if (!string.IsNullOrWhiteSpace(_activeCustomer.LoanPurpose))
                    sub += (sub.Length > 0 ? "  •  " : "") + _activeCustomer.LoanPurpose;
                _txtCustomerSubBar.Text = string.IsNullOrEmpty(sub) ? "Đã chọn hồ sơ khách hàng" : sub;
            }
            else
            {
                _customerStrip.Background = Brushes.White;
                _customerStrip.BorderBrush = new SolidColorBrush(Color.FromRgb(0xD8, 0xE2, 0xEE));
                _txtCustomerNameBar.Text = "Khách hàng: Chưa chọn hồ sơ";
                _txtCustomerNameBar.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55));
                _txtCustomerSubBar.Text = "Bấm để nhập hồ sơ khách hàng trình bày & đồng bộ DTI/LTV";
            }
        }

        private void OpenCustomerManager()
        {
            LoanRequest curReq = (_lastResult != null && _lastResult.Request != null) ? _lastResult.Request : null;
            CustomerWindow win = new CustomerWindow(_customerDb, _currentUser, _activeCustomer, curReq);
            win.Owner = this;
            if (win.ShowDialog() == true)
            {
                _activeCustomer = win.SelectedCustomer;
                SyncSharedMetadata();
                UpdateCustomerStrip();

                if (_activeCustomer != null && win.ShouldRestoreSavedLoan && _activeCustomer.HasSavedLoan && _activeCustomer.SavedPrincipalVnd > 0m)
                {
                    RestoreCustomerLoan(_activeCustomer);
                }

                if (_activeCustomer != null)
                    ShowTemporaryStatus("Đang tư vấn cho khách hàng: " + _activeCustomer.DisplayName);
                else
                    ShowTemporaryStatus("Đã bỏ chọn hồ sơ khách hàng");

                if (win.ShouldOpenPresentation)
                    OpenPresentation();
            }
            else
            {
                SyncSharedMetadata();
                UpdateCustomerStrip();
            }
        }

        private void RestoreCustomerLoan(CustomerProfile c)
        {
            _principalInMillions = false;
            _unitPrincipal.Content = "VNĐ";
            _principalRaw = Math.Round(c.SavedPrincipalVnd, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);

            _rateIsAnnual = c.SavedRateIsAnnual;
            _unitRate.Content = _rateIsAnnual ? "%/năm" : "%/tháng";
            _rateRaw = FormatCleanDecimal(c.SavedMainRate, 3);

            _termIsYears = c.SavedTermIsYears;
            _unitTerm.Content = _termIsYears ? "Năm" : "Tháng";
            _termRaw = FormatCleanDecimal(c.SavedTerm, 2);

            _method = (LoanMethod)c.SavedMethod;
            _usePromoRate = c.SavedUsePromo;
            _chkPromo.IsChecked = _usePromoRate;
            _promoRateRaw = FormatCleanDecimal(c.SavedPromoRate, 3);
            _promoMonthsRaw = c.SavedPromoMonths.ToString(CultureInfo.InvariantCulture);
            _graceMonthsRaw = c.SavedGraceMonths.ToString(CultureInfo.InvariantCulture);
            _useActual365 = c.SavedUseActual365;

            UpdateMethodButtons();
            UpdateBankingDrawerVisuals();
            Recalculate();
            ShowTemporaryStatus("Đã nạp lại gói vay đã lưu của " + c.DisplayName + "!");
        }

        private void OpenPresentation()
        {
            if (_lastResult == null || !_lastResult.IsValid)
            {
                MessageBox.Show(this, "Vui lòng nhập đầy đủ số tiền vay và thời gian vay hợp lệ trước khi mở màn hình trình bày.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            SyncSharedMetadata();
            PresentationWindow win = new PresentationWindow(_lastResult, _activeCustomer, _sharedMeta, OpenSchedule);
            win.Owner = this;
            win.ShowDialog();
        }

        private void ApplyReverseCalculation(decimal principalVnd, decimal annualRate, int totalMonths, LoanMethod method)
        {
            _principalInMillions = false;
            _unitPrincipal.Content = "VNĐ";
            _principalRaw = Math.Round(principalVnd, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);

            _rateIsAnnual = true;
            _unitRate.Content = "%/năm";
            _rateRaw = FormatCleanDecimal(annualRate, 2);

            _termIsYears = false;
            _unitTerm.Content = "Tháng";
            _termRaw = totalMonths.ToString(CultureInfo.InvariantCulture);

            _usePromoRate = false;
            _chkPromo.IsChecked = false;
            _graceMonthsRaw = "0";
            _method = method;

            UpdateMethodButtons();
            UpdateBankingDrawerVisuals();
            UpdateFieldSelection(InputField.Principal, false);
            Recalculate();
            ShowTemporaryStatus("Đã áp dụng hạn mức tối đa từ công cụ tính ngược!");
        }

        private void ShowTemporaryStatus(string message)
        {
            _txtStatus.Text = message;
            _txtStatus.Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0));
        }

        private void OnWindowKeyDown(object sender, KeyEventArgs e)
        {
            // Do not hijack typing inside DatePicker
            if (Keyboard.FocusedElement is TextBox)
                return;

            if (e.Key >= Key.D0 && e.Key <= Key.D9)
            {
                AppendDigit(((int)(e.Key - Key.D0)).ToString(CultureInfo.InvariantCulture));
                e.Handled = true;
            }
            else if (e.Key >= Key.NumPad0 && e.Key <= Key.NumPad9)
            {
                AppendDigit(((int)(e.Key - Key.NumPad0)).ToString(CultureInfo.InvariantCulture));
                e.Handled = true;
            }
            else if (e.Key == Key.OemPeriod || e.Key == Key.Decimal || e.Key == Key.OemComma)
            {
                AppendDecimalPoint();
                e.Handled = true;
            }
            else if (e.Key == Key.Back)
            {
                Backspace();
                e.Handled = true;
            }
            else if (e.Key == Key.Delete)
            {
                ClearCurrentField();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                ClearAll();
                e.Handled = true;
            }
            else if (e.Key == Key.Up)
            {
                MoveField(-1);
                e.Handled = true;
            }
            else if (e.Key == Key.Down || e.Key == Key.Tab)
            {
                MoveField(1);
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                OnEqualsPressed();
                e.Handled = true;
            }
            else if (e.Key == Key.C && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                CopySummary();
                e.Handled = true;
            }
        }
    }
}
