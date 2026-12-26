using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace TinhLaiSuatVay
{
    public class ContactWindow : Window
    {
        private TextBlock _lblCopyNotice;

        public ContactWindow()
        {
            Title = "Giới thiệu & Liên hệ — Khánh Trịnh";
            Width = 540;
            Height = 520;
            MinWidth = 480;
            MinHeight = 460;
            ResizeMode = ResizeMode.CanMinimize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
            FontFamily = new FontFamily("Segoe UI");

            BuildUi();
        }

        private void BuildUi()
        {
            Grid root = new Grid();
            root.Margin = new Thickness(16);
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Banner
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Content
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Footer

            // 1. Header Banner
            Border banner = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(0, 0, 0, 12)
            };

            DockPanel bannerContent = new DockPanel();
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
            bannerContent.Children.Add(iconBox);

            StackPanel titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = "MÁY TÍNH LÃI SUẤT VAY — BẢN CHUYÊN VIÊN NGÂN HÀNG",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = "Phiên bản 2.1 (Windows Portable)  •  © Bản quyền thuộc về Khánh Trịnh - 0919616090",
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0xDB, 0xEA, 0xFE)),
                Margin = new Thickness(0, 3, 0, 0),
                TextWrapping = TextWrapping.Wrap
            });
            bannerContent.Children.Add(titleStack);
            banner.Child = bannerContent;

            Grid.SetRow(banner, 0);
            root.Children.Add(banner);

            // 2. Scrollable Body
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel body = new StackPanel();

            // Section A: Software Introduction
            Border introCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE5, 0xE9)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 10)
            };

            StackPanel introStack = new StackPanel();
            introStack.Children.Add(new TextBlock
            {
                Text = "GIỚI THIỆU PHẦN MỀM",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                Margin = new Thickness(0, 0, 0, 6)
            });
            introStack.Children.Add(new TextBlock
            {
                Text = "Phần mềm được xây dựng với giao diện trực quan như Máy tính cơ bản Windows 11, gọn nhẹ, chạy trực tiếp không cần cài đặt — giúp cán bộ tín dụng ngân hàng và khách hàng tính toán nhanh, chính xác và chuyên nghiệp:",
                FontSize = 12.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1F, 0x29, 0x37)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            });
            introStack.Children.Add(new TextBlock
            {
                Text = "• Hỗ trợ 3 phương thức: Dư nợ giảm dần, Trả góp đều (EMI) và Lãi phẳng.\n" +
                       "• Tính lãi suất 2 giai đoạn (ưu đãi + thả nổi), ân hạn nợ gốc và chuẩn ngày thực tế /365 (TT14/2017/TT-NHNN).\n" +
                       "• Tích hợp thẩm định DTI & LTV, tính ngược hạn mức vay tối đa và so sánh song song 2 phương án A & B.\n" +
                       "• Mô phỏng tất toán trước hạn, xuất lịch trả nợ Excel (.csv), mẫu tin nhắn Zalo và in Phiếu tư vấn / PDF.",
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                LineHeight = 19,
                TextWrapping = TextWrapping.Wrap
            });
            introCard.Child = introStack;
            body.Children.Add(introCard);

            // Section B: Contact Information
            Border contactCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE5, 0xE9)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 12)
            };

            StackPanel contactStack = new StackPanel();
            contactStack.Children.Add(new TextBlock
            {
                Text = "THÔNG TIN BẢN QUYỀN & LIÊN HỆ",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x67, 0xC0)),
                Margin = new Thickness(0, 0, 0, 8)
            });

            contactStack.Children.Add(CreateContactLine("Bản quyền & Tác giả:", "Khánh Trịnh"));
            contactStack.Children.Add(CreateContactLine("Điện thoại / Zalo:", "0919616090"));
            contactStack.Children.Add(CreateContactLine("Hỗ trợ & Tùy chỉnh:", "Liên hệ trực tiếp qua SĐT / Zalo để góp ý, nâng cấp hoặc tùy biến tính năng theo nhu cầu công việc."));

            StackPanel actionRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 10, 0, 0)
            };

            Button btnCopyPhone = CreateActionButton("Sao chép SĐT (0919616090)", Color.FromRgb(0x00, 0x67, 0xC0), Brushes.White);
            btnCopyPhone.Margin = new Thickness(0, 0, 8, 0);
            btnCopyPhone.Click += delegate
            {
                try
                {
                    Clipboard.SetText("0919616090");
                    _lblCopyNotice.Text = "✓ Đã sao chép số điện thoại 0919616090 vào Clipboard!";
                }
                catch
                {
                    _lblCopyNotice.Text = "Không thể truy cập Clipboard.";
                }
            };

            Button btnZalo = CreateActionButton("Mở Zalo liên hệ", Color.FromRgb(0x02, 0x84, 0xC7), Brushes.White);
            btnZalo.Click += delegate
            {
                try
                {
                    Process.Start(new ProcessStartInfo("https://zalo.me/0919616090") { UseShellExecute = true });
                }
                catch
                {
                    MessageBox.Show(this, "Vui lòng liên hệ Zalo số: 0919616090", "Zalo", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            };

            actionRow.Children.Add(btnCopyPhone);
            actionRow.Children.Add(btnZalo);
            contactStack.Children.Add(actionRow);

            _lblCopyNotice = new TextBlock
            {
                Text = "",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x15, 0x80, 0x3D)),
                Margin = new Thickness(0, 6, 0, 0)
            };
            contactStack.Children.Add(_lblCopyNotice);

            contactCard.Child = contactStack;
            body.Children.Add(contactCard);

            sv.Content = body;
            Grid.SetRow(sv, 1);
            root.Children.Add(sv);

            // 3. Footer
            DockPanel footer = new DockPanel { Margin = new Thickness(0, 12, 0, 0), LastChildFill = false };
            TextBlock copyFooter = new TextBlock
            {
                Text = "© Bản quyền thuộc về Khánh Trịnh - 0919616090",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(copyFooter, Dock.Left);
            footer.Children.Add(copyFooter);

            Button btnClose = CreateActionButton("Đóng", Colors.White, new SolidColorBrush(Color.FromRgb(0x1F, 0x29, 0x37)));
            btnClose.BorderBrush = new SolidColorBrush(Color.FromRgb(0xD1, 0xD5, 0xDB));
            btnClose.BorderThickness = new Thickness(1);
            btnClose.Click += delegate { Close(); };
            DockPanel.SetDock(btnClose, Dock.Right);
            footer.Children.Add(btnClose);

            Grid.SetRow(footer, 2);
            root.Children.Add(footer);

            Content = root;
        }

        private Grid CreateContactLine(string label, string value)
        {
            Grid g = new Grid { Margin = new Thickness(0, 0, 0, 5) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(145) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBlock lbl = new TextBlock
            {
                Text = label,
                FontSize = 12.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B))
            };
            Grid.SetColumn(lbl, 0);

            TextBlock val = new TextBlock
            {
                Text = value,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x11, 0x18, 0x27)),
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(val, 1);

            g.Children.Add(lbl);
            g.Children.Add(val);
            return g;
        }

        private Button CreateActionButton(string text, Color bg, Brush fg)
        {
            Button b = new Button
            {
                Content = text,
                Padding = new Thickness(14, 7, 14, 7),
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
