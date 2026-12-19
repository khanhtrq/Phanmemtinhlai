using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace TinhLaiSuatVay
{
    public class LoginWindow : Window
    {
        private readonly AccountDatabase _db;
        private TextBox _txtUsername;
        private PasswordBox _txtPassword;
        private Border _errBox;
        private TextBlock _lblError;
        private int _failedAttempts = 0;

        public UserAccount AuthenticatedUser { get; private set; }
        public AccountDatabase Database { get { return _db; } }

        public LoginWindow()
        {
            _db = AccountStore.Load();

            Title = "Đăng nhập — Máy tính Lãi suất Vay";
            Width = 420;
            Height = 475;
            ResizeMode = ResizeMode.CanMinimize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
            FontFamily = new FontFamily("Segoe UI");

            BuildUi();
            Loaded += delegate
            {
                if (!string.IsNullOrWhiteSpace(_txtUsername.Text))
                    _txtPassword.Focus();
                else
                    _txtUsername.Focus();
            };
        }

        private void BuildUi()
        {
            Grid root = new Grid { Margin = new Thickness(18) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Banner
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Card
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Footer

            // 1. Header Banner
            LinearGradientBrush grad = new LinearGradientBrush(
                Color.FromRgb(0x00, 0x4E, 0x92),
                Color.FromRgb(0x00, 0x72, 0xCE),
                new Point(0, 0),
                new Point(1, 1));

            Border banner = new Border
            {
                Background = grad,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 16, 18, 16),
                Margin = new Thickness(0, 0, 0, 14)
            };

            DockPanel bd = new DockPanel();
            Border iconBox = new Border
            {
                Width = 44,
                Height = 44,
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
                Margin = new Thickness(0, 0, 14, 0),
                Child = new TextBlock
                {
                    Text = "%",
                    FontSize = 22,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            DockPanel.SetDock(iconBox, Dock.Left);
            bd.Children.Add(iconBox);

            StackPanel titles = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titles.Children.Add(new TextBlock
            {
                Text = "MÁY TÍNH LÃI SUẤT VAY",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            });
            titles.Children.Add(new TextBlock
            {
                Text = "Đăng nhập hệ thống Chuyên viên Ngân hàng",
                FontSize = 11.8,
                Foreground = new SolidColorBrush(Color.FromRgb(0xDB, 0xEA, 0xFE)),
                Margin = new Thickness(0, 2, 0, 0)
            });
            bd.Children.Add(titles);
            banner.Child = bd;

            Grid.SetRow(banner, 0);
            root.Children.Add(banner);

            // 2. Login Form Card
            Border card = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(20, 18, 20, 18)
            };

            StackPanel form = new StackPanel();

            form.Children.Add(new TextBlock
            {
                Text = "Tên đăng nhập",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                Margin = new Thickness(0, 0, 0, 5)
            });
            _txtUsername = new TextBox
            {
                Text = string.IsNullOrWhiteSpace(_db.LastUsername) ? AccountStore.DefaultAdminUsername : _db.LastUsername,
                Height = 36,
                Padding = new Thickness(10, 7, 10, 7),
                FontSize = 13.5,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1)),
                Margin = new Thickness(0, 0, 0, 12)
            };
            _txtUsername.KeyDown += OnFieldKeyDown;
            form.Children.Add(_txtUsername);

            form.Children.Add(new TextBlock
            {
                Text = "Mật khẩu",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                Margin = new Thickness(0, 0, 0, 5)
            });
            _txtPassword = new PasswordBox
            {
                Height = 36,
                Padding = new Thickness(10, 7, 10, 7),
                FontSize = 13.5,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1)),
                Margin = new Thickness(0, 0, 0, 10)
            };
            _txtPassword.KeyDown += OnFieldKeyDown;
            form.Children.Add(_txtPassword);

            // Inline error box
            _errBox = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xFE, 0xE2, 0xE2)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xFC, 0xA5, 0xA5)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 0, 10),
                Visibility = Visibility.Collapsed
            };
            _lblError = new TextBlock
            {
                FontSize = 11.8,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xB9, 0x1C, 0x1C)),
                TextWrapping = TextWrapping.Wrap
            };
            _errBox.Child = _lblError;
            form.Children.Add(_errBox);

            // Buttons
            Grid btnRow = new Grid { Margin = new Thickness(0, 4, 0, 0) };
            btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(95) });

            Button btnLogin = CreateBtn("Đăng nhập", Color.FromRgb(0x00, 0x67, 0xC0), Brushes.White);
            btnLogin.Height = 38;
            btnLogin.Click += delegate { AttemptLogin(); };
            Grid.SetColumn(btnLogin, 0);

            Button btnExit = CreateBtn("Thoát", Color.FromRgb(0xF1, 0xF5, 0xF9), new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)));
            btnExit.Height = 38;
            btnExit.BorderBrush = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1));
            btnExit.BorderThickness = new Thickness(1);
            btnExit.Click += delegate { DialogResult = false; Close(); };
            Grid.SetColumn(btnExit, 2);

            btnRow.Children.Add(btnLogin);
            btnRow.Children.Add(btnExit);
            form.Children.Add(btnRow);

            // First-run default admin hint (disappears once admin changes password)
            if (AccountStore.HasDefaultAdminCredentials(_db))
            {
                Border hint = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(0xF0, 0xF9, 0xFF)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(0xBA, 0xE6, 0xFD)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(10, 7, 10, 7),
                    Margin = new Thickness(0, 14, 0, 0),
                    Child = new TextBlock
                    {
                        Text = "Tài khoản quản trị mặc định: admin / 123456\n(Nên đổi mật khẩu ngay sau khi đăng nhập trong mục Tài khoản)",
                        FontSize = 11.2,
                        Foreground = new SolidColorBrush(Color.FromRgb(0x03, 0x69, 0xA1)),
                        TextWrapping = TextWrapping.Wrap
                    }
                };
                form.Children.Add(hint);
            }

            card.Child = form;
            Grid.SetRow(card, 1);
            root.Children.Add(card);

            // 3. Footer
            TextBlock footer = new TextBlock
            {
                Text = "© Bản quyền thuộc về Khánh Trịnh - 0919616090",
                FontSize = 11.2,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 12, 0, 0)
            };
            Grid.SetRow(footer, 2);
            root.Children.Add(footer);

            Content = root;
        }

        private void OnFieldKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AttemptLogin();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                DialogResult = false;
                Close();
            }
        }

        private void AttemptLogin()
        {
            string err;
            UserAccount user = AccountStore.Authenticate(_db, _txtUsername.Text, _txtPassword.Password, out err);
            if (user == null)
            {
                _failedAttempts++;
                if (_failedAttempts >= 5)
                    err += string.Format(" (Đã nhập sai {0} lần)", _failedAttempts);
                _lblError.Text = err;
                _errBox.Visibility = Visibility.Visible;
                _txtPassword.SelectAll();
                _txtPassword.Focus();
                return;
            }

            AccountStore.Save(_db);
            AuthenticatedUser = user;
            DialogResult = true;
            Close();
        }

        private Button CreateBtn(string text, Color bg, Brush fg)
        {
            Button b = new Button
            {
                Content = text,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Background = new SolidColorBrush(bg),
                Foreground = fg,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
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
