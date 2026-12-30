using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace MocCafe.Views;

// Các biểu mẫu ngắn dùng chung khung, phím Enter/Esc và thông báo lỗi tại chỗ.
internal sealed class Editor : Window
{
    private readonly StackPanel _fields = new();
    private readonly TextBlock _error = new() { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap };
    private readonly Button _accept = new() { MinWidth = 104 };

    public Editor(string title, string action = "Lưu", double width = 456)
    {
        Owner = Application.Current.MainWindow;
        Title = "Mộc Café";
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SizeToContent = SizeToContent.Height;
        MaxHeight = SystemParameters.WorkArea.Height - 24;
        Width = width;
        FontSize = 14;
        Language = Owner.Language;
        Foreground = (Brush)FindResource("Ink");
        var root = new DockPanel { Margin = new Thickness(24) };
        var caption = new TextBlock { Text = title, Style = (Style)FindResource("Title"), TextWrapping = TextWrapping.Wrap };
        DockPanel.SetDock(caption, Dock.Top);
        root.Children.Add(caption);
        var footer = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);
        footer.Children.Add(_error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 8, 0, 0) };
        footer.Children.Add(buttons);
        buttons.Children.Add(new Button { Content = "Đóng", IsCancel = true,
            Style = (Style)FindResource("Secondary"), Margin = new Thickness(0, 0, 10, 0), MinWidth = 80 });
        _accept.Content = action;
        _accept.IsDefault = true;
        buttons.Children.Add(_accept);
        root.Children.Add(new ScrollViewer { Content = _fields, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = root;
    }

    public T Field<T>(string label, T control) where T : FrameworkElement
    {
        if (label.Length > 0)
        {
            _fields.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 13, 0, 5),
                TextWrapping = TextWrapping.Wrap, Foreground = (Brush)FindResource("Muted") });
            AutomationProperties.SetName(control, label);
        }
        _fields.Children.Add(control);
        return control;
    }

    public TextBlock Info(string text) => Field("", new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 12, 0, 0) });

    public TextBox Input(string label, object? value = null, int max = 100)
        => Field(label, new TextBox { Text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "", MaxLength = max });

    public MoneyInput ShiftCash(string label)
    {
        _accept.IsDefault = false;
        _accept.MinHeight = 44;
        var cash = Field(label, new MoneyInput { Style = (Style)FindResource(typeof(TextBox)) });
        cash.TextChanged += (_, _) => _error.Text = "";
        ContentRendered += (_, _) => { cash.Focus(); cash.SelectAll(); };
        return cash;
    }

    public PasswordBox Password(string label) => Field(label, new PasswordBox { MaxLength = 128 });

    public CheckBox Check(string label, bool value = false) => Field("", new CheckBox
        { Content = label, IsChecked = value, Margin = new Thickness(0, 14, 0, 0) });

    public ComboBox Select<T>(string label, IEnumerable<T> choices, int index = 0) => Field(label,
        new ComboBox { ItemsSource = choices.ToArray(), SelectedIndex = index, MaxDropDownHeight = 260 });

    public DatePicker Date(string label, DateTime date)
        => Field(label, new DatePicker { SelectedDate = date, Height = 34 });

    public static int Integer(TextBox box)
        => int.TryParse(box.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int value)
            ? value : throw new InvalidOperationException("Vui lòng nhập số nguyên không âm.");

    public static decimal Number(TextBox box)
        => decimal.TryParse(box.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out decimal value)
            ? value : throw new InvalidOperationException("Nhập số tiền bằng chữ số, ví dụ 50000.");

    public static decimal UnitCost(TextBox box)
        => decimal.TryParse(box.Text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out decimal value) && decimal.Round(value, 4) == value ? value
            : throw new InvalidOperationException("Nhập đơn giá không âm, tối đa 4 chữ số thập phân.");

    public static DateTime ReadDate(DatePicker date) => date.SelectedDate
        ?? throw new InvalidOperationException("Vui lòng chọn ngày.");

    public bool Submit(Action save)
    {
        _accept.Click += (_, _) =>
        {
            try
            {
                save();
                DialogResult = true;
            }
            catch (InvalidOperationException ex) { _error.Text = ex.Message; }
        };
        return ShowDialog() == true;
    }
}
