using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace TinhLaiSuatVay
{
    public class CustomerWindow : Window
    {
        private readonly CustomerDatabase _db;
        private readonly UserAccount _currentUser;
        private readonly LoanRequest _currentLoanReq;
        private CustomerProfile _editing;
        private bool _suppressListSelect = false;

        public CustomerProfile SelectedCustomer { get; private set; }
        public bool ShouldRestoreSavedLoan { get; private set; }
        public bool ShouldOpenPresentation { get; private set; }

        private TextBox _txtSearch;
        private ListBox _lstCustomers;

        private ComboBox _cboSalutation;
        private TextBox _txtFullName;
        private TextBox _txtPhone;
        private TextBox _txtIdNumber;
        private ComboBox _cboPurpose;
        private TextBox _txtIncome;
        private TextBox _txtOtherDebt;
        private TextBox _txtCollateralDesc;
        private TextBox _txtCollateralVal;
        private TextBox _txtNotes;
        private CheckBox _chkSaveLoanSnapshot;
        private TextBlock _lblSavedLoanInfo;
        private Button _btnRestoreLoan;

        private TextBox _txtBankName;
        private TextBox _txtOfficerName;
        private TextBox _txtOfficerPhone;

        public CustomerWindow(CustomerDatabase db, UserAccount currentUser, CustomerProfile activeCustomer, LoanRequest currentLoanReq)
        {
            _db = db ?? new CustomerDatabase();
            _currentUser = currentUser;
            _currentLoanReq = currentLoanReq;

            Title = "Quản lý Hồ sơ Khách hàng — Tư vấn Tín dụng";
            Width = 900;
            Height = 640;
            MinWidth = 780;
            MinHeight = 560;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
            FontFamily = new FontFamily("Segoe UI");

            BuildUi();
            LoadOfficerFields();
            RefreshList(activeCustomer != null ? activeCustomer.Id : null);

            if (activeCustomer != null && CanViewCustomer(activeCustomer))
            {
                LoadForm(activeCustomer);
            }
            else
            {
                CustomerProfile first = FindFirstVisibleCustomer();
                if (first != null) LoadForm(first);
                else StartNewCustomer();
            }
        }

        private bool CanViewCustomer(CustomerProfile c)
        {
            if (_currentUser == null || _currentUser.Role == AccountRole.Admin)
                return true;
            if (string.IsNullOrWhiteSpace(c.OwnerUsername))
                return true;
            return string.Equals(c.OwnerUsername, _currentUser.Username, StringComparison.OrdinalIgnoreCase);
        }

        private CustomerProfile FindFirstVisibleCustomer()
        {
            for (int i = 0; i < _db.Customers.Count; i++)
            {
                if (CanViewCustomer(_db.Customers[i])) return _db.Customers[i];
            }
            return null;
        }

        private void BuildUi()
        {
            Grid root = new Grid { Margin = new Thickness(14) };
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(280) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // LEFT PANEL: Search + Saved Customers List
            Border leftCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE5, 0xE9)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10)
            };

            Grid leftGrid = new Grid();
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            TextBlock lblListTitle = new TextBlock
            {
                Text = "DANH SÁCH KHÁCH HÀNG",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                Margin = new Thickness(2, 0, 0, 8)
            };
            Grid.SetRow(lblListTitle, 0);
            leftGrid.Children.Add(lblListTitle);

            _txtSearch = new TextBox
            {
                Height = 30,
                Padding = new Thickness(8, 4, 8, 4),
                FontSize = 12.5,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1)),
                Margin = new Thickness(0, 0, 0, 8),
                ToolTip = "Tìm khách hàng theo họ tên hoặc số điện thoại"
            };
            _txtSearch.TextChanged += delegate { RefreshList(_editing != null ? _editing.Id : null); };
            Grid.SetRow(_txtSearch, 1);
            leftGrid.Children.Add(_txtSearch);

            _lstCustomers = new ListBox
            {
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE5, 0xE7, 0xEB)),
                BorderThickness = new Thickness(1),
                Background = new SolidColorBrush(Color.FromRgb(0xFA, 0xFB, 0xFC)),
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            };
            _lstCustomers.SelectionChanged += OnCustomerSelectedInList;
            Grid.SetRow(_lstCustomers, 2);
            leftGrid.Children.Add(_lstCustomers);

            Grid leftBtns = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            leftBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            leftBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            leftBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Button btnNew = CreateBtn("+ Thêm KH mới", Color.FromRgb(0x00, 0x67, 0xC0), Brushes.White);
            btnNew.Click += delegate { StartNewCustomer(); };
            Grid.SetColumn(btnNew, 0);

            Button btnDel = CreateBtn("Xóa", Color.FromRgb(0xFE, 0xE2, 0xE2), new SolidColorBrush(Color.FromRgb(0xB9, 0x1C, 0x1C)));
            btnDel.Click += OnDeleteCustomer;
            Grid.SetColumn(btnDel, 2);

            leftBtns.Children.Add(btnNew);
            leftBtns.Children.Add(btnDel);
            Grid.SetRow(leftBtns, 3);
            leftGrid.Children.Add(leftBtns);

            leftCard.Child = leftGrid;
            Grid.SetColumn(leftCard, 0);
            root.Children.Add(leftCard);

            // RIGHT PANEL: Customer Details + Officer Info + Actions
            Grid rightWrap = new Grid();
            rightWrap.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            rightWrap.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rightWrap.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Customer Form Card
            Border formCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE5, 0xE9)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 10)
            };

            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel form = new StackPanel();

            form.Children.Add(new TextBlock
            {
                Text = "THÔNG TIN HỒ SƠ KHÁCH HÀNG",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                Margin = new Thickness(0, 0, 0, 10)
            });

            // Row 1: Salutation + FullName + Phone
            Grid r1 = CreateCols(0.65, 1.8, 1.15);
            _cboSalutation = new ComboBox { Height = 30, FontSize = 12.5, VerticalContentAlignment = VerticalAlignment.Center };
            _cboSalutation.Items.Add("Anh");
            _cboSalutation.Items.Add("Chị");
            _cboSalutation.Items.Add("Ông");
            _cboSalutation.Items.Add("Bà");
            _cboSalutation.Items.Add("Công ty");
            _cboSalutation.SelectedIndex = 0;
            AddField(r1, 0, "Danh xưng", _cboSalutation);

            _txtFullName = CreateTextBox();
            AddField(r1, 1, "Họ và tên khách hàng *", _txtFullName);

            _txtPhone = CreateTextBox();
            AddField(r1, 2, "Số điện thoại / Zalo", _txtPhone);
            form.Children.Add(r1);

            // Row 2: Loan Purpose + CCCD
            Grid r2 = CreateCols(1.9, 1.1);
            _cboPurpose = new ComboBox { Height = 30, FontSize = 12.5, IsEditable = true, VerticalContentAlignment = VerticalAlignment.Center };
            _cboPurpose.Items.Add("Vay mua nhà / Bất động sản");
            _cboPurpose.Items.Add("Vay mua ô tô");
            _cboPurpose.Items.Add("Vay xây dựng / Sửa chữa nhà");
            _cboPurpose.Items.Add("Vay sản xuất kinh doanh");
            _cboPurpose.Items.Add("Vay tiêu dùng cá nhân");
            _cboPurpose.Items.Add("Vay đầu tư / Bổ sung vốn lưu động");
            _cboPurpose.SelectedIndex = 0;
            AddField(r2, 0, "Mục đích vay vốn", _cboPurpose);

            _txtIdNumber = CreateTextBox();
            AddField(r2, 1, "Số CCCD / CMND (tùy chọn)", _txtIdNumber);
            form.Children.Add(r2);

            // Row 3: Income + Other Debt (auto-feeds DTI)
            Grid r3 = CreateCols(1.0, 1.0);
            _txtIncome = CreateTextBox();
            AddField(r3, 0, "Thu nhập hàng tháng (VNĐ) — tự đồng bộ DTI", _txtIncome);

            _txtOtherDebt = CreateTextBox();
            AddField(r3, 1, "Nghĩa vụ trả nợ khác / tháng (VNĐ)", _txtOtherDebt);
            form.Children.Add(r3);

            // Row 4: Collateral Desc + Value (auto-feeds LTV)
            Grid r4 = CreateCols(1.3, 1.0);
            _txtCollateralDesc = CreateTextBox();
            AddField(r4, 0, "Tài sản đảm bảo (VD: Sổ đỏ nhà đất / Xe...)", _txtCollateralDesc);

            _txtCollateralVal = CreateTextBox();
            AddField(r4, 1, "Giá trị định giá TSĐB (VNĐ) — tự đồng bộ LTV", _txtCollateralVal);
            form.Children.Add(r4);

            // Row 5: Notes
            _txtNotes = new TextBox
            {
                Height = 46,
                Padding = new Thickness(7, 4, 7, 4),
                FontSize = 12.2,
                TextWrapping = TextWrapping.Wrap,
                AcceptsReturn = true,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1)),
                Margin = new Thickness(0, 0, 0, 8)
            };
            form.Children.Add(new TextBlock { Text = "Ghi chú tư vấn", FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)), Margin = new Thickness(0, 0, 0, 3) });
            form.Children.Add(_txtNotes);

            // Saved Loan Snapshot bar
            Border snapBox = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xF0, 0xF9, 0xFF)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xBA, 0xE6, 0xFD)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(10, 7, 10, 7)
            };
            DockPanel snapDock = new DockPanel();
            _btnRestoreLoan = CreateBtn("Nạp lại gói vay đã lưu", Color.FromRgb(0x02, 0x84, 0xC7), Brushes.White);
            _btnRestoreLoan.Padding = new Thickness(10, 5, 10, 5);
            _btnRestoreLoan.FontSize = 11.5;
            _btnRestoreLoan.Click += delegate
            {
                if (SaveCurrentForm(false))
                {
                    SelectedCustomer = _editing;
                    ShouldRestoreSavedLoan = true;
                    ShouldOpenPresentation = false;
                    DialogResult = true;
                    Close();
                }
            };
            DockPanel.SetDock(_btnRestoreLoan, Dock.Right);
            snapDock.Children.Add(_btnRestoreLoan);

            StackPanel snapLeft = new StackPanel();
            _chkSaveLoanSnapshot = new CheckBox
            {
                Content = "Lưu kèm phương án vay hiện tại trên máy tính vào hồ sơ khách hàng này",
                IsChecked = true,
                FontSize = 11.8,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x03, 0x69, 0xA1))
            };
            _lblSavedLoanInfo = new TextBlock
            {
                Text = "Chưa có phương án vay lưu trước đó",
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                Margin = new Thickness(18, 2, 0, 0)
            };
            snapLeft.Children.Add(_chkSaveLoanSnapshot);
            snapLeft.Children.Add(_lblSavedLoanInfo);
            snapDock.Children.Add(snapLeft);
            snapBox.Child = snapDock;
            form.Children.Add(snapBox);

            sv.Content = form;
            formCard.Child = sv;
            Grid.SetRow(formCard, 0);
            rightWrap.Children.Add(formCard);

            // Officer Info Card (shared across all customers)
            Border offCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE5, 0xE9)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 9, 14, 9),
                Margin = new Thickness(0, 0, 0, 10)
            };
            StackPanel offStack = new StackPanel();
            offStack.Children.Add(new TextBlock
            {
                Text = "THÔNG TIN NGÂN HÀNG & CÁN BỘ TƯ VẤN (TỰ ĐỘNG GHI NHỚ CHO MỌI PHIẾU TƯ VẤN)",
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                Margin = new Thickness(0, 0, 0, 6)
            });
            Grid offGrid = CreateCols(1.2, 1.1, 0.9);
            offGrid.Margin = new Thickness(0);
            _txtBankName = CreateTextBox();
            _txtOfficerName = CreateTextBox();
            _txtOfficerPhone = CreateTextBox();
            AddField(offGrid, 0, "Ngân hàng / Chi nhánh", _txtBankName);
            AddField(offGrid, 1, "Cán bộ tín dụng", _txtOfficerName);
            AddField(offGrid, 2, "SĐT cán bộ", _txtOfficerPhone);
            offStack.Children.Add(offGrid);
            offCard.Child = offStack;
            Grid.SetRow(offCard, 1);
            rightWrap.Children.Add(offCard);

            // Footer action buttons
            DockPanel bottomBar = new DockPanel();
            Button btnClearActive = CreateBtn("Bỏ chọn KH", Colors.White, new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)));
            btnClearActive.BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1));
            btnClearActive.BorderThickness = new Thickness(1);
            btnClearActive.Click += delegate
            {
                SaveOfficerFields();
                CustomerStore.Save(_db);
                SelectedCustomer = null;
                DialogResult = true;
                Close();
            };
            DockPanel.SetDock(btnClearActive, Dock.Left);
            bottomBar.Children.Add(btnClearActive);

            StackPanel rightBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

            Button btnSaveOnly = CreateBtn("Lưu hồ sơ", Color.FromRgb(0xF1, 0xF5, 0xF9), new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)));
            btnSaveOnly.BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1));
            btnSaveOnly.BorderThickness = new Thickness(1);
            btnSaveOnly.Margin = new Thickness(0, 0, 8, 0);
            btnSaveOnly.Click += delegate
            {
                if (SaveCurrentForm(true))
                {
                    MessageBox.Show(this, "Đã lưu hồ sơ khách hàng " + _editing.DisplayName + "!", "Lưu thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            };

            Button btnSelect = CreateBtn("Chọn để tư vấn", Color.FromRgb(0x00, 0x67, 0xC0), Brushes.White);
            btnSelect.Margin = new Thickness(0, 0, 8, 0);
            btnSelect.Click += delegate
            {
                if (SaveCurrentForm(true))
                {
                    SelectedCustomer = _editing;
                    ShouldRestoreSavedLoan = false;
                    ShouldOpenPresentation = false;
                    DialogResult = true;
                    Close();
                }
            };

            Button btnPresent = CreateBtn("Chọn & Trình bày ngay", Color.FromRgb(0x0F, 0x76, 0x6E), Brushes.White);
            btnPresent.Click += delegate
            {
                if (SaveCurrentForm(true))
                {
                    SelectedCustomer = _editing;
                    ShouldRestoreSavedLoan = false;
                    ShouldOpenPresentation = true;
                    DialogResult = true;
                    Close();
                }
            };

            rightBtns.Children.Add(btnSaveOnly);
            rightBtns.Children.Add(btnSelect);
            rightBtns.Children.Add(btnPresent);
            DockPanel.SetDock(rightBtns, Dock.Right);
            bottomBar.Children.Add(rightBtns);

            Grid.SetRow(bottomBar, 2);
            rightWrap.Children.Add(bottomBar);

            Grid.SetColumn(rightWrap, 2);
            root.Children.Add(rightWrap);

            Content = root;
        }

        private void LoadOfficerFields()
        {
            if (_db.Officer == null) _db.Officer = new OfficerProfile();
            _txtBankName.Text = !string.IsNullOrWhiteSpace(_currentUser != null ? _currentUser.BankBranch : null)
                ? _currentUser.BankBranch
                : (_db.Officer.BankName ?? "");
            _txtOfficerName.Text = !string.IsNullOrWhiteSpace(_currentUser != null ? _currentUser.FullName : null)
                ? _currentUser.FullName
                : (_db.Officer.OfficerName ?? "");
            _txtOfficerPhone.Text = !string.IsNullOrWhiteSpace(_currentUser != null ? _currentUser.Phone : null)
                ? _currentUser.Phone
                : (_db.Officer.OfficerPhone ?? "");
        }

        private void SaveOfficerFields()
        {
            if (_db.Officer == null) _db.Officer = new OfficerProfile();
            _db.Officer.BankName = (_txtBankName.Text ?? "").Trim();
            _db.Officer.OfficerName = (_txtOfficerName.Text ?? "").Trim();
            _db.Officer.OfficerPhone = (_txtOfficerPhone.Text ?? "").Trim();
        }

        private void StartNewCustomer()
        {
            _editing = new CustomerProfile();
            _suppressListSelect = true;
            _lstCustomers.SelectedIndex = -1;
            _suppressListSelect = false;
            LoadForm(_editing);
            _txtFullName.Focus();
        }

        private void LoadForm(CustomerProfile c)
        {
            _editing = c;
            _cboSalutation.Text = string.IsNullOrWhiteSpace(c.Salutation) ? "Anh" : c.Salutation;
            _txtFullName.Text = c.FullName ?? "";
            _txtPhone.Text = c.Phone ?? "";
            _txtIdNumber.Text = c.IdNumber ?? "";
            _cboPurpose.Text = string.IsNullOrWhiteSpace(c.LoanPurpose) ? "Vay mua nhà / Bất động sản" : c.LoanPurpose;
            _txtIncome.Text = c.MonthlyIncomeVnd > 0 ? Math.Round(c.MonthlyIncomeVnd, 0).ToString(CultureInfo.InvariantCulture) : "";
            _txtOtherDebt.Text = c.OtherMonthlyDebtVnd > 0 ? Math.Round(c.OtherMonthlyDebtVnd, 0).ToString(CultureInfo.InvariantCulture) : "0";
            _txtCollateralDesc.Text = c.CollateralDesc ?? "";
            _txtCollateralVal.Text = c.CollateralValueVnd > 0 ? Math.Round(c.CollateralValueVnd, 0).ToString(CultureInfo.InvariantCulture) : "";
            _txtNotes.Text = c.Notes ?? "";

            if (c.HasSavedLoan && c.SavedPrincipalVnd > 0m)
            {
                _lblSavedLoanInfo.Text = "Đã lưu gói vay: " + c.LoanBadgeText;
                _btnRestoreLoan.IsEnabled = true;
                _btnRestoreLoan.Opacity = 1.0;
            }
            else
            {
                _lblSavedLoanInfo.Text = "Chưa có phương án vay lưu trước đó";
                _btnRestoreLoan.IsEnabled = false;
                _btnRestoreLoan.Opacity = 0.45;
            }
        }

        private bool SaveCurrentForm(bool allowSnapshotOverwrite)
        {
            string name = (_txtFullName.Text ?? "").Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show(this, "Vui lòng nhập Họ và tên khách hàng.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                _txtFullName.Focus();
                return false;
            }

            if (_editing == null) _editing = new CustomerProfile();
            if (string.IsNullOrWhiteSpace(_editing.OwnerUsername) && _currentUser != null)
                _editing.OwnerUsername = _currentUser.Username;
            _editing.Salutation = string.IsNullOrWhiteSpace(_cboSalutation.Text) ? "Anh" : _cboSalutation.Text.Trim();
            _editing.FullName = name;
            _editing.Phone = (_txtPhone.Text ?? "").Trim();
            _editing.IdNumber = (_txtIdNumber.Text ?? "").Trim();
            _editing.LoanPurpose = (_cboPurpose.Text ?? "").Trim();
            _editing.MonthlyIncomeVnd = ParseMoney(_txtIncome.Text);
            _editing.OtherMonthlyDebtVnd = ParseMoney(_txtOtherDebt.Text);
            _editing.CollateralDesc = (_txtCollateralDesc.Text ?? "").Trim();
            _editing.CollateralValueVnd = ParseMoney(_txtCollateralVal.Text);
            _editing.Notes = (_txtNotes.Text ?? "").Trim();
            _editing.UpdatedAt = DateTime.Now;

            if (allowSnapshotOverwrite && _chkSaveLoanSnapshot.IsChecked == true && _currentLoanReq != null && _currentLoanReq.PrincipalVnd > 0m)
            {
                _editing.HasSavedLoan = true;
                _editing.SavedPrincipalVnd = _currentLoanReq.PrincipalVnd;
                _editing.SavedMainRate = _currentLoanReq.MainRateInput;
                _editing.SavedRateIsAnnual = _currentLoanReq.RateIsAnnual;
                _editing.SavedTerm = _currentLoanReq.TermInput;
                _editing.SavedTermIsYears = _currentLoanReq.TermIsYears;
                _editing.SavedMethod = (int)_currentLoanReq.Method;
                _editing.SavedUsePromo = _currentLoanReq.UsePromoRate;
                _editing.SavedPromoRate = _currentLoanReq.PromoRateInput;
                _editing.SavedPromoMonths = _currentLoanReq.PromoMonths;
                _editing.SavedGraceMonths = _currentLoanReq.GraceMonths;
                _editing.SavedUseActual365 = _currentLoanReq.UseActual365;
            }

            bool exists = false;
            for (int i = 0; i < _db.Customers.Count; i++)
            {
                if (_db.Customers[i].Id == _editing.Id)
                {
                    _db.Customers[i] = _editing;
                    exists = true;
                    break;
                }
            }
            if (!exists)
                _db.Customers.Insert(0, _editing);

            SaveOfficerFields();
            CustomerStore.Save(_db);
            RefreshList(_editing.Id);
            LoadForm(_editing);
            return true;
        }

        private void OnDeleteCustomer(object sender, RoutedEventArgs e)
        {
            if (_editing == null) return;
            int idx = -1;
            for (int i = 0; i < _db.Customers.Count; i++)
            {
                if (_db.Customers[i].Id == _editing.Id) { idx = i; break; }
            }
            if (idx < 0) return;

            if (MessageBox.Show(this, "Xóa hồ sơ khách hàng \"" + _editing.DisplayName + "\"?", "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _db.Customers.RemoveAt(idx);
                CustomerStore.Save(_db);
                RefreshList(null);
                CustomerProfile next = FindFirstVisibleCustomer();
                if (next != null) LoadForm(next);
                else StartNewCustomer();
            }
        }

        private void RefreshList(string selectId)
        {
            string q = (_txtSearch != null ? (_txtSearch.Text ?? "") : "").Trim().ToLowerInvariant();
            _suppressListSelect = true;
            _lstCustomers.Items.Clear();

            ListBoxItem itemToSelect = null;
            for (int i = 0; i < _db.Customers.Count; i++)
            {
                CustomerProfile c = _db.Customers[i];
                if (!CanViewCustomer(c)) continue;
                if (!string.IsNullOrEmpty(q))
                {
                    string hay = ((c.FullName ?? "") + " " + (c.Phone ?? "") + " " + (c.LoanPurpose ?? "")).ToLowerInvariant();
                    if (!hay.Contains(q)) continue;
                }

                StackPanel sp = new StackPanel { Margin = new Thickness(4, 4, 4, 4) };
                string ownerBadge = (_currentUser != null && _currentUser.Role == AccountRole.Admin && !string.IsNullOrWhiteSpace(c.OwnerUsername))
                    ? (" [" + c.OwnerUsername + "]")
                    : "";
                sp.Children.Add(new TextBlock
                {
                    Text = c.DisplayName + ownerBadge,
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x11, 0x18, 0x27))
                });
                sp.Children.Add(new TextBlock
                {
                    Text = (string.IsNullOrWhiteSpace(c.Phone) ? "Chưa có SĐT" : c.Phone) + " • " + (c.LoanPurpose ?? ""),
                    FontSize = 11,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                if (c.HasSavedLoan && c.SavedPrincipalVnd > 0m)
                {
                    sp.Children.Add(new TextBlock
                    {
                        Text = c.LoanBadgeText,
                        FontSize = 10.8,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                        Margin = new Thickness(0, 1, 0, 0)
                    });
                }

                ListBoxItem lbi = new ListBoxItem { Content = sp, Tag = c };
                _lstCustomers.Items.Add(lbi);
                if (selectId != null && c.Id == selectId)
                    itemToSelect = lbi;
            }

            if (itemToSelect != null)
                _lstCustomers.SelectedItem = itemToSelect;
            _suppressListSelect = false;
        }

        private void OnCustomerSelectedInList(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressListSelect) return;
            ListBoxItem lbi = _lstCustomers.SelectedItem as ListBoxItem;
            if (lbi != null && lbi.Tag is CustomerProfile)
            {
                LoadForm((CustomerProfile)lbi.Tag);
            }
        }

        private Grid CreateCols(params double[] weights)
        {
            Grid g = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            for (int i = 0; i < weights.Length; i++)
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(weights[i], GridUnitType.Star) });
            return g;
        }

        private void AddField(Grid grid, int col, string label, FrameworkElement control)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, col < grid.ColumnDefinitions.Count - 1 ? 8 : 0, 0) };
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 11.2,
                Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                Margin = new Thickness(0, 0, 0, 3)
            });
            sp.Children.Add(control);
            Grid.SetColumn(sp, col);
            grid.Children.Add(sp);
        }

        private TextBox CreateTextBox()
        {
            return new TextBox
            {
                Height = 30,
                Padding = new Thickness(7, 4, 7, 4),
                FontSize = 12.5,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1))
            };
        }

        private Button CreateBtn(string text, Color bg, Brush fg)
        {
            Button b = new Button
            {
                Content = text,
                Padding = new Thickness(12, 7, 12, 7),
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

        private decimal ParseMoney(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 0m;
            string cleaned = s.Replace(".", "").Replace(",", "").Replace(" ", "").Trim();
            decimal v;
            return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out v) && v > 0m ? v : 0m;
        }
    }
}
