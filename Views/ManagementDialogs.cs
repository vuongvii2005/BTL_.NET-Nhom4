using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using MocCafe.Models;
using MocCafe.Repositories;
using MocCafe.Services;

namespace MocCafe.Views;

internal sealed class ManagementDialogs(Session session, ICatalogRepository catalog, ISalesRepository sales,
    CustomerRepository members)
{
    public bool Employee(Employee? person)
    {
        var form = new Editor(person == null ? "Thêm nhân viên" : "Cập nhật nhân viên");
        var name = form.Input("Họ tên", person?.Name);
        var login = form.Input("Tên đăng nhập", person?.Login, 50);
        var roles = Enum.GetValues<Role>();
        var role = form.Select("Vai trò", roles.Select(Models.Employee.Title), (int)(person?.Role ?? Role.NhanVien));
        var password = form.Password(person == null ? "Mật khẩu · 8–128 ký tự" : "Mật khẩu mới · để trống nếu giữ nguyên");
        var locked = form.Check("Khóa tài khoản", person?.Locked == true);
        if (person?.Id == session.User.Id)
            form.Info("Sau khi lưu, hãy đăng nhập lại bằng thông tin mới.");
        return form.Submit(() => session.SaveEmployee(person?.Id ?? 0, name.Text, login.Text, roles[role.SelectedIndex],
            locked.IsChecked == true, password.Password));
    }

    public static void ShowShift(Shift shift)
    {
        var form = new Editor($"Ca của tôi · #{shift.Id}");
        form.Info($"{shift.Name} · Mở lúc {shift.Opened:HH:mm dd/MM/yyyy}");
        ShiftAmounts(form, shift);
        form.ShowInfo();
    }

    private static void ShiftAmounts(Editor form, Shift shift)
    {
        form.Info($"Đầu ca {shift.Opening:N0} đ    ·    Bán tiền mặt {shift.Cash:N0} đ\nChuyển khoản {shift.Transfer:N0} đ");
        form.Info($"Tiền mặt dự kiến trong két   {shift.Expected:N0} đ").FontWeight = FontWeights.SemiBold;
    }

    public bool Shift(Shift? shift)
    {
        var form = new Editor(shift == null ? "Mở ca bán hàng" : $"Bàn giao ca #{shift.Id}",
            shift == null ? "Mở ca" : "Kết ca");
        // Chưa có ca thì nhập tiền đầu ca. Có ca rồi thì nhập tiền đếm được lúc kết ca.
        if (shift == null)
        {
            var opening = form.CashInput("Tiền mặt đầu ca (đ)");
            opening.Text = "0";
            return form.Submit(() => session.OpenShift(opening.Value));
        }
        ShiftAmounts(form, shift);
        var cash = form.CashInput("Tiền kiểm đếm thực tế (đ)");
        var diff = form.Info("");
        // Nhập tới đâu tính chênh lệch tới đó. Bấm Kết ca mới lưu.
        cash.TextChanged += (_, _) => diff.Text = cash.Amount is decimal value
            ? $"Chênh lệch   {value - shift.Expected:N0} đ" : "";
        var note = form.Input("Ghi chú bàn giao", "", 255);
        return form.Submit(() => session.CloseShift(shift.Id, cash.Value, note.Text.Trim()));
    }

    public bool Table(CafeTable? table)
    {
        var form = new Editor("Phòng bàn");
        var area = form.Input("Khu vực", table?.Area, 50);
        var name = form.Input("Tên bàn", table?.Name, 50);
        return form.Submit(() => sales.SaveTable(table?.Id ?? 0, area.Text.Trim(), name.Text.Trim()));
    }

    public string? Customer(Customer? customer, string? initialPhone = null)
    {
        var form = new Editor(customer == null ? "Thêm khách hàng" : "Cập nhật khách hàng");
        var name = form.Input("Họ tên", customer?.Name);
        var phone = form.Input("Số điện thoại", customer?.Phone ?? initialPhone, 15);
        return form.Submit(() => members.SaveCustomer(customer?.Id ?? 0, name.Text.Trim(), phone.Text.Trim()))
            ? phone.Text.Trim() : null;
    }

    public bool Promotion(Promotion? promo)
    {
        var form = new Editor("Khuyến mãi");
        var code = form.Input("Mã áp dụng", promo?.Code, 30);
        var percent = form.Input("Mức giảm (%)", promo?.Percent, 3);
        var minimum = form.Input("Giá trị tối thiểu (đ)", promo?.Minimum ?? 0, 12);
        var from = form.Date("Từ ngày", promo?.From ?? DateTime.Today);
        var to = form.Date("Đến hết ngày", promo?.To ?? DateTime.Today);
        var enabled = form.Check("Cho phép áp dụng", promo?.Active ?? true);
        return form.Submit(() => members.SavePromotion(new Promotion(promo?.Id ?? 0, code.Text.Trim(),
            Editor.Integer(percent), Editor.Number(minimum), Editor.ReadDate(from), Editor.ReadDate(to), enabled.IsChecked == true)));
    }

    public bool Ingredient(Ingredient? item)
    {
        var form = new Editor("Nguyên liệu");
        var name = form.Input("Tên nguyên liệu", item?.Name);
        var unit = form.Input("Đơn vị cơ sở (g, ml, cái…)", item?.Unit, 10);
        unit.IsEnabled = item == null;
        var warning = form.Input("Cảnh báo khi tồn còn", item?.WarningLevel ?? 0, 9);
        var cost = form.Input("Giá vốn mỗi đơn vị (đ) · để trống nếu chưa biết", item?.Cost, 14);
        var sugar = form.Check("Điều chỉnh định lượng theo % đường", item?.IsSugar ?? false);
        return form.Submit(() => catalog.SaveIngredient(new Ingredient(item?.Id ?? 0, name.Text.Trim(), unit.Text.Trim(),
            item?.Stock ?? 0, Editor.Integer(warning), cost.Text.Length == 0 ? null : Editor.UnitCost(cost), sugar.IsChecked == true)));
    }

    public bool Supplier(Supplier? supplier)
    {
        var form = new Editor("Nhà cung cấp");
        var name = form.Input("Tên nhà cung cấp", supplier?.Name);
        var phone = form.Input("Số điện thoại", supplier?.Phone, 20);
        var active = form.Check("Đang giao dịch", supplier?.Active ?? true);
        return form.Submit(() => catalog.SaveSupplier(new Supplier(supplier?.Id ?? 0, name.Text.Trim(),
            phone.Text.Trim(), active.IsChecked == true)));
    }

    public bool AdjustStock(Ingredient item, MovementType type)
    {
        string title = type switch { MovementType.Receive => "Nhập hàng", MovementType.Count => "Kiểm kho", _ => "Xuất hủy" };
        var form = new Editor(title, "Ghi phiếu");
        form.Info($"{item.Name} · Tồn hiện tại {item.Stock:N0} {item.Unit}");
        var qty = form.Input(type == MovementType.Count ? "Số lượng thực tế" : "Số lượng", "", 9);
        TextBox? price = null;
        ComboBox? supplier = null;
        if (type == MovementType.Receive)
        {
            var choices = catalog.Suppliers().Where(s => s.Active).ToArray();
            if (choices.Length == 0)
                throw new InvalidOperationException("Thêm nhà cung cấp trước khi nhập hàng.");
            supplier = form.Select("Nhà cung cấp", choices);
            price = form.Input($"Đơn giá mỗi {item.Unit} (đ)", item.Cost, 14);
        }
        var note = form.Input("Ghi chú", "", 110);
        // Bấm Ghi phiếu thì chuyển số lượng và tồn lúc mở form sang CatalogRepository.AdjustStock.
        return form.Submit(() => catalog.AdjustStock(item.Id, type, Editor.Integer(qty), price == null ? 0 : Editor.UnitCost(price),
            (supplier?.SelectedItem as Supplier)?.Id, note.Text.Trim(), item.Stock));
    }

    public void Ledger(Ingredient item)
    {
        var form = new Editor($"Thẻ kho · {item.Name}", "Xong", 680);
        // Thẻ kho lấy lịch sử nhập, bán, kiểm và xuất hủy của nguyên liệu đang chọn.
        var moves = catalog.Movements(item.Id);
        if (moves.Count == 0) form.Info("Chưa phát sinh biến động.");
        foreach (var move in moves)
        {
            string source = move.TicketId == null ? move.Supplier : $"Đơn #{move.TicketId}";
            string cost = move.UnitPrice == null ? "" : $"  ·  {move.UnitPrice:0.####} đ/{move.Unit}";
            form.Info($"{move.Time:dd/MM/yy HH:mm}   {move.Quantity:+#;-#;0} {move.Unit}   {move.Reason}  {source}{cost}  {move.Operator}");
        }
        form.Submit(() => { });
    }

    public bool Topping(Topping? topping, IReadOnlyList<Ingredient> ingredients)
    {
        var form = new Editor("Topping");
        var name = form.Input("Tên topping", topping?.Name, 80);
        var price = form.Input("Giá bán (đ)", topping?.Price, 12);
        var ingredient = form.Select("Nguyên liệu", ingredients, Math.Max(0, ingredients.ToList().FindIndex(i => i.Id == topping?.IngredientId)));
        var amount = form.Input("Lượng dùng mỗi ly", topping?.Amount, 7);
        var active = form.Check("Đang bán", topping?.Active ?? true);
        return form.Submit(() => catalog.SaveTopping(new Topping(topping?.Id ?? 0, name.Text.Trim(), Editor.Number(price),
            ((Ingredient)ingredient.SelectedItem).Id, Editor.Integer(amount), active.IsChecked == true)));
    }

    public bool Product(Product? product, IReadOnlyList<Ingredient> ingredients)
    {
        var form = new Editor(product == null ? "Thêm món" : "Món và công thức", "Lưu món", 540);
        var name = form.Input("Tên đồ uống", product?.Name);
        var group = form.Input("Nhóm món", product?.Group, 50);
        var small = form.Input("Giá cỡ M (đ)", product?.Price, 12);
        var large = form.Input("Giá cỡ L (đ)", product?.LargePrice, 12);
        var active = form.Check("Đang bán", product?.Active ?? true);
        byte[]? image = product?.Image;
        var picture = form.Field("", new Button { Content = image == null ? "Chọn ảnh" : "Đổi ảnh",
            Style = (Style)form.FindResource("Secondary"), Margin = new Thickness(0, 12, 0, 0) });
        picture.Click += (_, _) =>
        {
            var file = new OpenFileDialog { Filter = "Ảnh PNG, JPEG|*.jpg;*.jpeg;*.png" };
            if (file.ShowDialog(form) != true) return;
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = 320;
                bitmap.UriSource = new Uri(file.FileName);
                bitmap.EndInit();
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var buffer = new MemoryStream();
                encoder.Save(buffer);
                image = buffer.ToArray();
                picture.Content = file.SafeFileName;
            }
            catch (Exception ex) when (ex is IOException or NotSupportedException or UnauthorizedAccessException or ArgumentException or FormatException)
            {
                MessageBox.Show(form, "Không đọc được ảnh. Hãy chọn ảnh PNG hoặc JPEG khác.");
            }
        };
        form.Info("Định lượng từng cỡ ly · nhập 0 nếu không dùng").FontWeight = FontWeights.SemiBold;
        var rows = new List<(int Id, TextBox M, TextBox L)>();
        foreach (var item in ingredients)
        {
            // Tìm đúng nguyên liệu trong công thức để điền định lượng cỡ M và L.
            var part = product?.Recipe.SingleOrDefault(p => p.IngredientId == item.Id);
            var row = form.Field("", new DockPanel { Margin = new Thickness(0, 8, 0, 0) });
            TextBox Amount(string size, int value)
            {
                var input = new TextBox { Text = value.ToString(), Width = 85, MaxLength = 7 };
                System.Windows.Automation.AutomationProperties.SetName(input, $"{item.Name} cỡ {size}");
                DockPanel.SetDock(input, Dock.Right);
                row.Children.Add(input);
                var label = new TextBlock { Text = size, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8) };
                DockPanel.SetDock(label, Dock.Right);
                row.Children.Add(label);
                return input;
            }
            var l = Amount("L", part?.Large ?? 0);
            rows.Add((item.Id, Amount("M", part?.Medium ?? 0), l));
            row.Children.Add(new TextBlock { Text = item.ToString(), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
        }
        return form.Submit(() => catalog.SaveProduct(new Product(product?.Id ?? 0, name.Text.Trim(), group.Text.Trim(),
            Editor.Number(small), Editor.Number(large), active.IsChecked == true,
            rows.Select(r => new Portion(r.Id, Editor.Integer(r.M), Editor.Integer(r.L))).ToList(), image)));
    }
}
