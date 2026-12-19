using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace TinhLaiSuatVay
{
    public class AccountManagementWindow : Window
    {
        private readonly AccountDatabase _db;
        private readonly UserAccount _currentUser;

        // Admin tab controls
        private ListBox _lstAccounts;
        private UserAccount _editingAccount;
        private bool _isNewAccount = false;
        private bool _suppressListSelect = false;

        private TextBox _txtAdmUsername;
        private PasswordBox _txtAdmPassword;
        private TextBlock _lblAdmPassHint;
        private TextBox _txtAdmFullName;
        private TextBox _txtAdmPhone;
        private TextBox _txtAdmBranch;
        private ComboBox _cboAdmRole;
        private CheckBox _chkAdmActive;
        private TextBlock _lblAdmMeta;

        // My Profile & Password tab controls
        private TextBox _txtMyFullName;
        private TextBox _txtMyPhone;
        private TextBox _txtMyBranch;
        private PasswordBox _txtOldPass;
        private PasswordBox _txtNewPass;
        private PasswordBox _txtConfirmPass;

        public AccountManagementWindow(AccountDatabase db, UserAccount currentUser)
        {
            _db = db;
            _currentUser = currentUser;

            Title = _currentUser.Role == AccountRole.Admin
                ? "Quản lý Tài khoản & Bảo mật (Admin)"
                : "Hồ sơ cá nhân & Đổi mật khẩu";
            Width = _currentUser.Role == AccountRole.Admin ? 820 : 500;
            Height = _currentUser.Role == AccountRole.Admin ? 560 : 510;
            MinWidth = _currentUser.Role == AccountRole.Admin ? 700 : 460;
            MinHeight = 460;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
            FontFamily = new FontFamily("Segoe UI");

            TabControl tabs = new TabControl
            {
                Margin = new Thickness(14),
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0))
            };

            if (_currentUser.Role == AccountRole.Admin)
            {
                tabs.Items.Add(BuildAdminAccountsTab());
            }
            tabs.Items.Add(BuildMyProfileTab());

            Content = tabs;

            if (_currentUser.Role == AccountRole.Admin)
            {
                RefreshAccountList(_currentUser.Id);
                LoadAdminForm(_currentUser, false);
            }
        }

        private TabItem BuildAdminAccountsTab()
        {
            TabItem tab = new TabItem { Header = "  Quản lý tài khoản nhân viên  ", FontSize = 13, FontWeight = FontWeights.SemiBold };

            Grid root = new Grid { Margin = new Thickness(14) };
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(270) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left: Account list
            Grid left = new Grid();
            left.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            left.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            left.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            left.Children.Add(new TextBlock
            {
                Text = "DANH SÁCH TÀI KHOẢN",
                FontSize = 11.2,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                Margin = new Thickness(0, 0, 0, 8)
            });

            _lstAccounts = new ListBox
            {
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                Background = new SolidColorBrush(Color.FromRgb(0xFA, 0xFB, 0xFC)),
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            };
            _lstAccounts.SelectionChanged += OnAccountListSelect;
            Grid.SetRow(_lstAccounts, 1);
            left.Children.Add(_lstAccounts);

            Grid leftBtns = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            leftBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            leftBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            leftBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Button btnAdd = CreateBtn("+ Tạo tài khoản", Color.FromRgb(0x00, 0x67, 0xC0), Brushes.White);
            btnAdd.Click += delegate { StartNewAccount(); };
            Grid.SetColumn(btnAdd, 0);

            Button btnDel = CreateBtn("Xóa", Color.FromRgb(0xFE, 0xE2, 0xE2), new SolidColorBrush(Color.FromRgb(0xB9, 0x1C, 0x1C)));
            btnDel.Click += OnDeleteAccount;
            Grid.SetColumn(btnDel, 2);

            leftBtns.Children.Add(btnAdd);
            leftBtns.Children.Add(btnDel);
            Grid.SetRow(leftBtns, 2);
            left.Children.Add(leftBtns);

            Grid.SetColumn(left, 0);
            root.Children.Add(left);

            // Right: Account details editor
            Border formCard = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xFA, 0xFB, 0xFC)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 14, 16, 14)
            };

            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "THÔNG TIN & PHÂN QUYỀN TÀI KHOẢN",
                FontSize = 11.2,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                Margin = new Thickness(0, 0, 0, 10)
            });

            Grid r1 = CreateTwoCols();
            _txtAdmUsername = CreateTextBox();
            _txtAdmPassword = CreatePasswordBox();
            AddLabeled(r1, 0, "Tên đăng nhập *", _txtAdmUsername);
            AddLabeled(r1, 1, "Mật khẩu (tạo mới / đặt lại)", _txtAdmPassword);
            sp.Children.Add(r1);

            _lblAdmPassHint = new TextBlock
            {
                Text = "Để trống mật khẩu nếu chỉ muốn cập nhật thông tin (không đổi mật khẩu).",
                FontSize = 10.8,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                Margin = new Thickness(0, -4, 0, 8)
            };
            sp.Children.Add(_lblAdmPassHint);

            Grid r2 = CreateTwoCols();
            _txtAdmFullName = CreateTextBox();
            _txtAdmPhone = CreateTextBox();
            AddLabeled(r2, 0, "Họ và tên nhân viên *", _txtAdmFullName);
            AddLabeled(r2, 1, "Số điện thoại liên hệ", _txtAdmPhone);
            sp.Children.Add(r2);

            Grid r3 = CreateTwoCols();
            _txtAdmBranch = CreateTextBox();
            _cboAdmRole = new ComboBox { Height = 32, FontSize = 12.5, VerticalContentAlignment = VerticalAlignment.Center };
            _cboAdmRole.Items.Add("Quản trị viên (Admin)");
            _cboAdmRole.Items.Add("Chuyên viên tín dụng");
            AddLabeled(r3, 0, "Ngân hàng / Chi nhánh", _txtAdmBranch);
            AddLabeled(r3, 1, "Vai trò phân quyền", _cboAdmRole);
            sp.Children.Add(r3);

            _chkAdmActive = new CheckBox
            {
                Content = "Tài khoản đang hoạt động (bỏ chọn để khóa đăng nhập)",
                FontSize = 12.2,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                Margin = new Thickness(0, 4, 0, 10)
            };
            sp.Children.Add(_chkAdmActive);

            _lblAdmMeta = new TextBlock
            {
                Text = "",
                FontSize = 11.2,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                Margin = new Thickness(0, 0, 0, 14)
            };
            sp.Children.Add(_lblAdmMeta);

            StackPanel btnBar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button btnSaveAcc = CreateBtn("Lưu tài khoản", Color.FromRgb(0x00, 0x67, 0xC0), Brushes.White);
            btnSaveAcc.Click += OnSaveAccount;
            btnBar.Children.Add(btnSaveAcc);
            sp.Children.Add(btnBar);

            formCard.Child = sp;
            Grid.SetColumn(formCard, 2);
            root.Children.Add(formCard);

            tab.Content = root;
            return tab;
        }

        private TabItem BuildMyProfileTab()
        {
            TabItem tab = new TabItem { Header = "  Hồ sơ & Đổi mật khẩu của tôi  ", FontSize = 13, FontWeight = FontWeights.SemiBold };
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel { Margin = new Thickness(18) };

            Border infoBanner = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xEF, 0xF6, 0xFF)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xBF, 0xDB, 0xFE)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 9, 12, 9),
                Margin = new Thickness(0, 0, 0, 14),
                Child = new TextBlock
                {
                    Text = string.Format("Đang đăng nhập: {0}  •  Vai trò: {1}", _currentUser.Username, _currentUser.RoleDisplay),
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x40, 0xAF))
                }
            };
            sp.Children.Add(infoBanner);

            // Profile update section
            sp.Children.Add(new TextBlock
            {
                Text = "THÔNG TIN CÁN BỘ (HIỂN THỊ TRÊN PHIẾU TƯ VẤN & ZALO)",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                Margin = new Thickness(0, 0, 0, 8)
            });

            Grid p1 = CreateTwoCols();
            _txtMyFullName = CreateTextBox();
            _txtMyFullName.Text = _currentUser.FullName ?? "";
            _txtMyPhone = CreateTextBox();
            _txtMyPhone.Text = _currentUser.Phone ?? "";
            AddLabeled(p1, 0, "Họ và tên", _txtMyFullName);
            AddLabeled(p1, 1, "Số điện thoại", _txtMyPhone);
            sp.Children.Add(p1);

            sp.Children.Add(new TextBlock { Text = "Ngân hàng / Chi nhánh", FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)), Margin = new Thickness(0, 0, 0, 3) });
            _txtMyBranch = CreateTextBox();
            _txtMyBranch.Text = _currentUser.BankBranch ?? "";
            _txtMyBranch.Margin = new Thickness(0, 0, 0, 10);
            sp.Children.Add(_txtMyBranch);

            Button btnSaveProfile = CreateBtn("Cập nhật thông tin cá nhân", Color.FromRgb(0x0F, 0x76, 0x6E), Brushes.White);
            btnSaveProfile.HorizontalAlignment = HorizontalAlignment.Left;
            btnSaveProfile.Margin = new Thickness(0, 0, 0, 16);
            btnSaveProfile.Click += OnSaveMyProfile;
            sp.Children.Add(btnSaveProfile);

            // Change Password section
            sp.Children.Add(new Separator { Margin = new Thickness(0, 0, 0, 14) });
            sp.Children.Add(new TextBlock
            {
                Text = "ĐỔI MẬT KHẨU ĐĂNG NHẬP",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xC2, 0x41, 0x0C)),
                Margin = new Thickness(0, 0, 0, 8)
            });

            Grid pw1 = CreateTwoCols();
            _txtOldPass = CreatePasswordBox();
            _txtNewPass = CreatePasswordBox();
            AddLabeled(pw1, 0, "Mật khẩu hiện tại *", _txtOldPass);
            AddLabeled(pw1, 1, "Mật khẩu mới (tối thiểu 4 ký tự) *", _txtNewPass);
            sp.Children.Add(pw1);

            sp.Children.Add(new TextBlock { Text = "Nhập lại mật khẩu mới *", FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)), Margin = new Thickness(0, 0, 0, 3) });
            _txtConfirmPass = CreatePasswordBox();
            _txtConfirmPass.Margin = new Thickness(0, 0, 0, 12);
            sp.Children.Add(_txtConfirmPass);

            Button btnChangePass = CreateBtn("Đổi mật khẩu ngay", Color.FromRgb(0x00, 0x67, 0xC0), Brushes.White);
            btnChangePass.HorizontalAlignment = HorizontalAlignment.Left;
            btnChangePass.Click += OnChangeMyPassword;
            sp.Children.Add(btnChangePass);

            sv.Content = sp;
            tab.Content = sv;
            return tab;
        }

        private void StartNewAccount()
        {
            _suppressListSelect = true;
            _lstAccounts.SelectedIndex = -1;
            _suppressListSelect = false;

            UserAccount fresh = new UserAccount { Role = AccountRole.Staff, IsActive = true };
            LoadAdminForm(fresh, true);
            _txtAdmUsername.Focus();
        }

        private void LoadAdminForm(UserAccount acc, bool isNew)
        {
            _editingAccount = acc;
            _isNewAccount = isNew;

            _txtAdmUsername.Text = acc.Username ?? "";
            _txtAdmUsername.IsReadOnly = !isNew;
            _txtAdmUsername.Background = isNew ? Brushes.White : new SolidColorBrush(Color.FromRgb(0xF1, 0xF5, 0xF9));
            _txtAdmPassword.Password = "";
            _lblAdmPassHint.Text = isNew
                ? "Bắt buộc nhập mật khẩu ban đầu (tối thiểu 4 ký tự, khuyến nghị từ 6 ký tự)."
                : "Để trống mật khẩu nếu chỉ muốn cập nhật thông tin (nhập mới để đặt lại mật khẩu cho nhân viên).";

            _txtAdmFullName.Text = acc.FullName ?? "";
            _txtAdmPhone.Text = acc.Phone ?? "";
            _txtAdmBranch.Text = acc.BankBranch ?? "";
            _cboAdmRole.SelectedIndex = acc.Role == AccountRole.Admin ? 0 : 1;
            _chkAdmActive.IsChecked = acc.IsActive;

            if (isNew)
            {
                _lblAdmMeta.Text = "Đang tạo tài khoản mới...";
            }
            else
            {
                string lastLogin = acc.LastLoginAt.HasValue ? acc.LastLoginAt.Value.ToString("dd/MM/yyyy HH:mm") : "Chưa đăng nhập";
                _lblAdmMeta.Text = string.Format("Ngày tạo: {0:dd/MM/yyyy}  •  Đăng nhập gần nhất: {1}", acc.CreatedAt, lastLogin);
            }
        }

        private void OnAccountListSelect(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressListSelect) return;
            ListBoxItem item = _lstAccounts.SelectedItem as ListBoxItem;
            if (item != null && item.Tag is UserAccount)
            {
                LoadAdminForm((UserAccount)item.Tag, false);
            }
        }

        private void RefreshAccountList(string selectId)
        {
            _suppressListSelect = true;
            _lstAccounts.Items.Clear();
            ListBoxItem toSelect = null;

            for (int i = 0; i < _db.Accounts.Count; i++)
            {
                UserAccount a = _db.Accounts[i];
                StackPanel sp = new StackPanel { Margin = new Thickness(4, 4, 4, 4) };

                DockPanel top = new DockPanel();
                Border badge = new Border
                {
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(5, 1, 5, 1),
                    Background = new SolidColorBrush(a.Role == AccountRole.Admin ? Color.FromRgb(0xDB, 0xEA, 0xFE) : Color.FromRgb(0xF1, 0xF5, 0xF9)),
                    Child = new TextBlock
                    {
                        Text = a.Role == AccountRole.Admin ? "ADMIN" : "STAFF",
                        FontSize = 9.5,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(a.Role == AccountRole.Admin ? Color.FromRgb(0x1D, 0x4E, 0xD8) : Color.FromRgb(0x47, 0x55, 0x69))
                    }
                };
                DockPanel.SetDock(badge, Dock.Right);
                top.Children.Add(badge);

                top.Children.Add(new TextBlock
                {
                    Text = a.Username + (a.Id == _currentUser.Id ? " (Bạn)" : ""),
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(a.IsActive ? Color.FromRgb(0x11, 0x18, 0x27) : Color.FromRgb(0x94, 0xA3, 0xB8))
                });
                sp.Children.Add(top);

                sp.Children.Add(new TextBlock
                {
                    Text = (string.IsNullOrWhiteSpace(a.FullName) ? "(Chưa có tên)" : a.FullName) + (a.IsActive ? "" : "  •  [ĐÃ KHÓA]"),
                    FontSize = 11.2,
                    Foreground = new SolidColorBrush(a.IsActive ? Color.FromRgb(0x47, 0x55, 0x69) : Color.FromRgb(0xDC, 0x26, 0x26))
                });

                ListBoxItem lbi = new ListBoxItem { Content = sp, Tag = a };
                _lstAccounts.Items.Add(lbi);
                if (selectId != null && a.Id == selectId) toSelect = lbi;
            }

            if (toSelect != null) _lstAccounts.SelectedItem = toSelect;
            _suppressListSelect = false;
        }

        private void OnSaveAccount(object sender, RoutedEventArgs e)
        {
            string username = (_txtAdmUsername.Text ?? "").Trim();
            string password = _txtAdmPassword.Password ?? "";
            string fullName = (_txtAdmFullName.Text ?? "").Trim();
            AccountRole role = _cboAdmRole.SelectedIndex == 0 ? AccountRole.Admin : AccountRole.Staff;
            bool isActive = _chkAdmActive.IsChecked == true;

            if (string.IsNullOrEmpty(username) || username.Contains(" "))
            {
                MessageBox.Show(this, "Tên đăng nhập không được để trống và không chứa dấu cách.", "Lỗi nhập liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrEmpty(fullName))
            {
                MessageBox.Show(this, "Vui lòng nhập Họ và tên nhân viên.", "Lỗi nhập liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_isNewAccount)
            {
                if (AccountStore.FindByUsername(_db, username) != null)
                {
                    MessageBox.Show(this, "Tên đăng nhập \"" + username + "\" đã tồn tại.", "Trùng tài khoản", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (password.Length < 4)
                {
                    MessageBox.Show(this, "Mật khẩu phải có ít nhất 4 ký tự.", "Mật khẩu quá ngắn", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string hash, salt;
                PasswordSecurity.CreateHash(password, out hash, out salt);
                _editingAccount.Username = username;
                _editingAccount.PasswordHash = hash;
                _editingAccount.PasswordSalt = salt;
                _editingAccount.FullName = fullName;
                _editingAccount.Phone = (_txtAdmPhone.Text ?? "").Trim();
                _editingAccount.BankBranch = (_txtAdmBranch.Text ?? "").Trim();
                _editingAccount.Role = role;
                _editingAccount.IsActive = isActive;
                _editingAccount.IsDefaultPassword = false;
                _editingAccount.CreatedAt = DateTime.Now;
                _db.Accounts.Add(_editingAccount);
            }
            else
            {
                // Safeguards for Admin lockout prevention
                bool wasActiveAdmin = _editingAccount.Role == AccountRole.Admin && _editingAccount.IsActive;
                bool willBeActiveAdmin = role == AccountRole.Admin && isActive;
                if (wasActiveAdmin && !willBeActiveAdmin && AccountStore.CountActiveAdmins(_db) <= 1)
                {
                    MessageBox.Show(this, "Không thể khóa hoặc hạ quyền Quản trị viên hoạt động cuối cùng!", "Bảo vệ hệ thống", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (_editingAccount.Id == _currentUser.Id && !isActive)
                {
                    MessageBox.Show(this, "Không thể tự khóa tài khoản đang đăng nhập!", "Bảo vệ hệ thống", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!string.IsNullOrEmpty(password))
                {
                    if (password.Length < 4)
                    {
                        MessageBox.Show(this, "Mật khẩu mới phải có ít nhất 4 ký tự.", "Mật khẩu quá ngắn", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    string hash, salt;
                    PasswordSecurity.CreateHash(password, out hash, out salt);
                    _editingAccount.PasswordHash = hash;
                    _editingAccount.PasswordSalt = salt;
                    _editingAccount.IsDefaultPassword = false;
                }

                _editingAccount.FullName = fullName;
                _editingAccount.Phone = (_txtAdmPhone.Text ?? "").Trim();
                _editingAccount.BankBranch = (_txtAdmBranch.Text ?? "").Trim();
                _editingAccount.Role = role;
                _editingAccount.IsActive = isActive;
            }

            AccountStore.Save(_db);
            RefreshAccountList(_editingAccount.Id);
            LoadAdminForm(_editingAccount, false);
            MessageBox.Show(this, "Đã lưu thông tin tài khoản \"" + _editingAccount.Username + "\" thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnDeleteAccount(object sender, RoutedEventArgs e)
        {
            if (_isNewAccount || _editingAccount == null) return;
            if (_editingAccount.Id == _currentUser.Id)
            {
                MessageBox.Show(this, "Không thể tự xóa tài khoản đang đăng nhập!", "Bảo vệ hệ thống", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (_editingAccount.Role == AccountRole.Admin && _editingAccount.IsActive && AccountStore.CountActiveAdmins(_db) <= 1)
            {
                MessageBox.Show(this, "Không thể xóa Quản trị viên hoạt động cuối cùng!", "Bảo vệ hệ thống", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MessageBox.Show(this, "Bạn chắc chắn muốn xóa tài khoản \"" + _editingAccount.Username + "\"?", "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _db.Accounts.Remove(_editingAccount);
                AccountStore.Save(_db);
                RefreshAccountList(_currentUser.Id);
                LoadAdminForm(_currentUser, false);
            }
        }

        private void OnSaveMyProfile(object sender, RoutedEventArgs e)
        {
            string name = (_txtMyFullName.Text ?? "").Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show(this, "Họ và tên không được để trống.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _currentUser.FullName = name;
            _currentUser.Phone = (_txtMyPhone.Text ?? "").Trim();
            _currentUser.BankBranch = (_txtMyBranch.Text ?? "").Trim();
            AccountStore.Save(_db);
            if (_lstAccounts != null) RefreshAccountList(_currentUser.Id);
            MessageBox.Show(this, "Đã cập nhật hồ sơ cá nhân thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnChangeMyPassword(object sender, RoutedEventArgs e)
        {
            string oldPw = _txtOldPass.Password ?? "";
            string newPw = _txtNewPass.Password ?? "";
            string confPw = _txtConfirmPass.Password ?? "";

            if (!PasswordSecurity.Verify(oldPw, _currentUser.PasswordHash, _currentUser.PasswordSalt))
            {
                MessageBox.Show(this, "Mật khẩu hiện tại không đúng.", "Sai mật khẩu", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (newPw.Length < 4)
            {
                MessageBox.Show(this, "Mật khẩu mới phải có ít nhất 4 ký tự.", "Mật khẩu quá ngắn", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (newPw != confPw)
            {
                MessageBox.Show(this, "Mật khẩu nhập lại không khớp.", "Không khớp", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string hash, salt;
            PasswordSecurity.CreateHash(newPw, out hash, out salt);
            _currentUser.PasswordHash = hash;
            _currentUser.PasswordSalt = salt;
            _currentUser.IsDefaultPassword = false;
            AccountStore.Save(_db);

            _txtOldPass.Password = "";
            _txtNewPass.Password = "";
            _txtConfirmPass.Password = "";
            MessageBox.Show(this, "Đổi mật khẩu thành công! Mật khẩu mới đã được mã hóa an toàn.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private Grid CreateTwoCols()
        {
            Grid g = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            return g;
        }

        private void AddLabeled(Grid grid, int colIdx, string label, FrameworkElement ctl)
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                Margin = new Thickness(0, 0, 0, 3)
            });
            sp.Children.Add(ctl);
            Grid.SetColumn(sp, colIdx == 0 ? 0 : 2);
            grid.Children.Add(sp);
        }

        private TextBox CreateTextBox()
        {
            return new TextBox
            {
                Height = 32,
                Padding = new Thickness(8, 5, 8, 5),
                FontSize = 12.5,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1))
            };
        }

        private PasswordBox CreatePasswordBox()
        {
            return new PasswordBox
            {
                Height = 32,
                Padding = new Thickness(8, 5, 8, 5),
                FontSize = 12.5,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1))
            };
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
