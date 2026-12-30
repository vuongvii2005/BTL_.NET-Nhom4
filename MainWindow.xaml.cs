using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using MocCafe.Helpers;
using MocCafe.Repositories;
using MocCafe.Services;
using MocCafe.ViewModels.Dashboard;

namespace MocCafe;

public partial class MainWindow : Window
{
    private CafeDatabase? _database;
    private string? _bin;
    private string? _account;
    private AccountService? _accounts;
    private readonly DispatcherTimer _queueTimer = new() { Interval = TimeSpan.FromSeconds(8) };

    public MainWindow()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("vi-VN");
        InitializeComponent();
        // Khi đang xem pha chế trên MySQL, cứ 8 giây lấy lại danh sách đơn.
        _queueTimer.Tick += (_, _) =>
        {
            if (!KitchenTab.IsSelected || DataContext is not MainViewModel vm || vm.Session.IsDemo) return;
            try { vm.RefreshQueue(); }
            catch (InvalidOperationException ex)
            {
                _queueTimer.Stop();
                MessageBox.Show(this, ex.Message + " Bấm Tải lại để cập nhật hàng chờ.", "Pha chế");
            }
        };
        Connect();
    }

    private void Connect()
    {
        try
        {
            // Muốn xem app kết nối database nào thì vào Helpers/DbConnection.cs.
            (_database, _bin, _account) = DbConnection.OpenStore();
            ShowLogin();
        }
        catch (Exception ex) when (ex is IOException or FormatException or ArgumentException or
            InvalidDataException or UnauthorizedAccessException or InvalidOperationException)
        {
            LoginFields.Visibility = Visibility.Collapsed;
            ConnectionError.Visibility = Visibility.Visible;
            LoginMessage.Text = ex is InvalidOperationException ? ex.Message :
                "Kiểm tra lại appsettings.json và appsettings.Local.json.";
        }
    }

    private void ShowLogin()
    {
        _queueTimer.Stop();
        DataContext = null;
        Sections.Visibility = Visibility.Collapsed;
        LoginPanel.Visibility = Visibility.Visible;
        _accounts = new AccountService(_database!);
        bool first = _accounts.NeedsManager;
        ConnectionError.Visibility = Visibility.Collapsed;
        LoginFields.Visibility = Visibility.Visible;
        SetupFields.Visibility = first ? Visibility.Visible : Visibility.Collapsed;
        LoginTitle.Text = first ? "Tạo tài khoản quản lý" : "Đăng nhập";
        LoginButton.Content = first ? "Tạo tài khoản và đăng nhập" : "Đăng nhập";
        LoginMessage.Text = "";
        LoginSource.Text = _database!.IsDemo ? "Dùng thử · Dữ liệu mất khi thoát ứng dụng" : "MySQL · Mộc Café";
        Password.Clear();
        Login.Clear();
        FullName.Clear();
        if (first) FullName.Focus();
        else Login.Focus();
    }

    private void SignIn(object sender, RoutedEventArgs e)
    {
        try
        {
            if (SetupFields.IsVisible)
            {
                _accounts!.CreateManager(FullName.Text, Login.Text, Password.Password);
                SetupFields.Visibility = Visibility.Collapsed;
                LoginTitle.Text = "Đăng nhập";
                LoginButton.Content = "Đăng nhập";
            }
            // AccountService kiểm tra tài khoản rồi trả về phiên đăng nhập.
            var session = _accounts!.SignIn(Login.Text, Password.Password);
            var main = new MainViewModel(session, _bin, _account);
            // Kết ca xong, MainViewModel gọi SignOut để quay lại màn hình đăng nhập.
            main.SignOut += ShowLogin;
            main.Cashier.TableSelected += () => Sections.SelectedItem = CashierTab;
            // Từ đây, các Binding ở MainWindow.xaml lấy dữ liệu từ main.
            DataContext = main;
            _queueTimer.Start();
            LoginPanel.Visibility = Visibility.Collapsed;
            Sections.Visibility = Visibility.Visible;
            Sections.SelectedItem = session.IsManager ? ReportTab : session.CanSell ? CashierTab : KitchenTab;
            Password.Clear();
            if (main.NeedsOpeningShift)
                main.ChangeShift.Execute(null);
        }
        catch (InvalidOperationException ex) { LoginMessage.Text = ex.Message; }
    }

    private void Retry(object sender, RoutedEventArgs e) => Connect();

    private void ResumeQueue(object sender, RoutedEventArgs e) => _queueTimer.Start();

    private void Demo(object sender, RoutedEventArgs e)
    {
        _database = new CafeDatabase();
        _account = _bin = null;
        ShowLogin();
    }

    private bool CanLeave() => DataContext is not MainViewModel vm || !vm.Cashier.HasDrafts ||
        MessageBox.Show(this, "Các món chưa gửi pha chế sẽ mất. Vẫn thoát?", "Đơn tạm", MessageBoxButton.YesNo,
            MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;

    private void Logout(object sender, RoutedEventArgs e)
    {
        if (!CanLeave()) return;
        try { ShowLogin(); }
        catch (InvalidOperationException) { Connect(); }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = !CanLeave();
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _queueTimer.Stop();
        _database?.Dispose();
        base.OnClosed(e);
    }
}
