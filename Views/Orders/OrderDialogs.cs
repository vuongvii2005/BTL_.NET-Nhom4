using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MocCafe.Models;
using MocCafe.Services;

namespace MocCafe.Views.Orders;

internal static class OrderDialogs
{
    public static OrderLine? Customize(OrderLine line, Catalog catalog, IEnumerable<OrderLine> other)
    {
        var inventory = new InventoryService(catalog);
        var reserved = inventory.CalculateRequirements(other);
        var form = new Editor(line.Product.Name, "Xác nhận");
        var sizes = form.Select("Cỡ ly", new[] { $"M · {line.Product.Price:N0} đ", $"L · {line.Product.LargePrice:N0} đ" },
            line.Large ? 1 : 0);
        int[] levels = [0, 50, 100];
        var sugar = form.Select("Đường", levels.Select(n => n + "%"), Array.IndexOf(levels, line.Sugar));
        string[] iceLevels = ["Đá thường", "Ít đá", "Không đá"];
        var ice = form.Select("Đá", iceLevels, Array.IndexOf(iceLevels, line.Ice));
        var extras = catalog.Toppings.Where(t => t.Active).ToList();
        var topping = form.Select("Topping", extras.Select(t => t.ToString()).Prepend("Không thêm"),
            extras.FindIndex(t => t.Id == line.Topping?.Id) + 1);
        var note = form.Input("Ghi chú pha chế", line.Note, 150);
        var qty = form.Input("Số ly", line.Quantity, 2);
        var total = form.Info("");
        total.FontWeight = FontWeights.SemiBold;
        OrderLine Read() => new(line.Product, sizes.SelectedIndex == 1, levels[sugar.SelectedIndex],
            iceLevels[ice.SelectedIndex], topping.SelectedIndex == 0 ? null : extras[topping.SelectedIndex - 1],
            Editor.Integer(qty), note.Text.Trim());
        void Update()
        {
            try
            {
                var item = Read();
                int left = inventory.Available(item, reserved);
                total.Text = $"{item.Amount:N0} đ    ·    {(left == 0 ? "Hết nguyên liệu" : $"Còn pha được {left} ly")}";
            }
            catch (InvalidOperationException ex) { total.Text = ex.Message; }
        }
        foreach (var box in new[] { sizes, sugar, topping }) box.SelectionChanged += (_, _) => Update();
        qty.TextChanged += (_, _) => Update();
        Update();
        OrderLine? result = null;
        return form.Submit(() =>
        {
            var item = Read();
            inventory.CalculateRequirements(other.Append(item));
            result = item;
        }) ? result : null;
    }

    public static List<SoldLine>? Split(IEnumerable<SoldLine> lines)
    {
        var form = new Editor("Tách hóa đơn", "Tiếp tục");
        form.Info("Chọn số ly cần thu ở mỗi dòng. Phần còn lại sẽ giữ trên bàn.");
        var rows = lines.Select(l => (Line: l, Box: form.Input($"#{l.TicketId} · {l.Description}", 0, 2))).ToList();
        List<SoldLine> selected = [];
        return form.Submit(() =>
        {
            selected.Clear();
            foreach (var (line, box) in rows)
            {
                int qty = Editor.Integer(box);
                if (qty > line.Quantity) throw new InvalidOperationException("Số ly vượt quá số còn trên bàn.");
                if (qty != 0) selected.Add(line with { Quantity = qty });
            }
            if (selected.Count == 0) throw new InvalidOperationException("Chọn ít nhất một ly.");
        }) ? selected : null;
    }

    public static bool Pay(Checkout order, IReadOnlyList<Customer> customers, IEnumerable<Promotion> promotions,
        string? bin, string? account, Action<Checkout> submit)
    {
        var form = new Editor("Thanh toán", "Xác nhận thu tiền", 490);
        decimal subtotal = order.Served.Sum(l => l.Amount) + order.NewLines.Sum(l => l.Amount);
        form.Info($"Tạm tính    {subtotal:N0} đ   ·   {order.Served.Sum(l => l.Quantity) + order.NewLines.Sum(l => l.Quantity)} ly");
        var customer = form.Select("Khách hàng", customers.Select(c => c.ToString()).Prepend("Khách lẻ"));
        var promos = promotions.Where(p => p.Current && p.Minimum <= subtotal).ToList();
        var promotion = form.Select("Khuyến mãi đủ điều kiện", promos.Select(p => p.ToString()).Prepend("Không áp dụng"));
        var points = form.Input("Dùng điểm · 1 điểm = 1.000 đ", 0, 9);
        var method = form.Select("Hình thức", new[] { "Tiền mặt", "Chuyển khoản" });
        var summary = form.Info("");
        summary.FontWeight = FontWeights.SemiBold;
        var cash = form.Input("Tiền khách đưa (đ)", "", 12);
        var quick = form.Field("", new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 });
        var change = form.Info("");
        var qr = form.Field("", new Image { Height = 210 });
        var confirmed = form.Check("Đã kiểm tra tiền về đúng tài khoản và số tiền");
        Payment Quote(out Customer? member, out Promotion? promo)
        {
            member = customer.SelectedIndex > 0 ? customers[customer.SelectedIndex - 1] : null;
            promo = promotion.SelectedIndex > 0 ? promos[promotion.SelectedIndex - 1] : null;
            return Payment.Quote(subtotal, promo, member, Editor.Integer(points));
        }
        foreach (int value in new[] { 0, 50000, 100000, 200000 })
        {
            var button = new Button { Content = value == 0 ? "Vừa đủ" : value.ToString("N0"),
                Style = (Style)form.FindResource("Secondary"), Margin = new Thickness(2, 6, 2, 0) };
            button.Click += (_, _) =>
            {
                try { cash.Text = (value == 0 ? Quote(out _, out _).Total : value).ToString("0"); }
                catch (InvalidOperationException ex) { change.Text = ex.Message; }
            };
            quick.Children.Add(button);
        }
        void Update()
        {
            bool transfer = method.SelectedIndex == 1;
            cash.IsEnabled = !transfer;
            quick.Visibility = transfer ? Visibility.Collapsed : Visibility.Visible;
            confirmed.Visibility = transfer ? Visibility.Visible : Visibility.Collapsed;
            confirmed.IsChecked = false;
            qr.Visibility = Visibility.Collapsed;
            summary.Text = "";
            try
            {
                var quote = Quote(out _, out _);
                summary.Text = $"Giảm {subtotal - quote.Total:N0} đ   ·   Cộng {quote.PointsEarned} điểm   ·   Cần thu {quote.Total:N0} đ";
                if (!transfer)
                {
                    if (cash.Text.Length == 0) { change.Text = "Chọn mệnh giá hoặc nhập số tiền khách đưa."; return; }
                    decimal diff = Editor.Number(cash) - quote.Total;
                    change.Text = diff >= 0 ? $"Trả lại {diff:N0} đ" : $"Còn thiếu {-diff:N0} đ";
                }
                else if (!string.IsNullOrWhiteSpace(bin) && !string.IsNullOrWhiteSpace(account) && quote.Total > 0)
                {
                    change.Text = $"BIN {bin} · Tài khoản {account}";
                    qr.Source = (ImageSource)new ImageSourceConverter().ConvertFrom(VietQr.Image(bin, account, quote.Total))!;
                    qr.Visibility = Visibility.Visible;
                }
                else change.Text = "Không có mã QR. Kiểm tra chuyển khoản thủ công.";
            }
            catch (InvalidOperationException ex) { change.Text = ex.Message; }
        }
        foreach (var box in new[] { customer, promotion, method }) box.SelectionChanged += (_, _) => Update();
        points.TextChanged += (_, _) => Update();
        cash.TextChanged += (_, _) => Update();
        Update();
        return form.Submit(() =>
        {
            var quote = Quote(out var member, out var promo);
            bool transfer = method.SelectedIndex == 1;
            if (transfer && confirmed.IsChecked != true)
                throw new InvalidOperationException("Cần xác nhận đã nhận được chuyển khoản.");
            submit(order with { Customer = member, Promotion = promo, Points = quote.PointsUsed,
                Method = transfer ? PaymentMethod.Transfer : PaymentMethod.Cash,
                Received = transfer ? quote.Total : Editor.Number(cash), ExpectedTotal = quote.Total });
        });
    }
}
