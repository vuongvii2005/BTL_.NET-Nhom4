using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Microsoft.Win32;
using MocCafe.Models;

namespace MocCafe.Views;

internal static class Documents
{
    private static void PrintDocument(string title, FlowDocument document)
    {
        try
        {
            var print = new PrintDialog();
            if (print.ShowDialog() != true) return;
            document.PagePadding = new Thickness(16);
            document.ColumnWidth = double.PositiveInfinity;
            document.PageWidth = print.PrintableAreaWidth;
            document.PageHeight = print.PrintableAreaHeight;
            document.FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
            document.FontSize = 13;
            print.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, title);
        }
        catch (System.Printing.PrintSystemException ex)
        {
            throw new InvalidOperationException("Không in được. Kiểm tra máy in.", ex);
        }
    }

    public static void PrintReport(SalesReport report, string period)
    {
        var document = new FlowDocument();
        void Line(string text) => document.Blocks.Add(new Paragraph(new Run(text)));
        Line($"Mộc Café · Báo cáo bán hàng · {period}");
        Line($"{report.Receipts.Count} hóa đơn · {report.Cups} ly · Bình quân {report.Average:N0} đ");
        Line($"Tiền mặt {report.Cash:N0} đ · Chuyển khoản {report.Transfer:N0} đ");
        Line($"Tổng giảm {report.Discount:N0} đ · Thực thu {report.Revenue:N0} đ");
        Line(report.Profit == null ? "Chưa đủ giá vốn." : $"Giá vốn {report.Cost:N0} đ · Lãi gộp {report.Profit:N0} đ");
        Line("Theo món · trước giảm");
        foreach (var product in report.ByProduct) Line($"{product.Name} · {product.Quantity} ly · {product.Amount:N0} đ");
        Line("Thực thu theo nhân viên");
        foreach (var row in report.ByCashier) Line($"{row.Label} · {row.Value:N0} đ");
        PrintDocument("Mộc Café · Báo cáo", document);
    }

    public static void Print(Receipt bill)
    {
        var document = new FlowDocument();
        void Line(string text, bool bold = false) => document.Blocks.Add(new Paragraph(new Run(text))
            { Margin = new Thickness(0, 0, 0, 6), FontWeight = bold ? FontWeights.Bold : FontWeights.Normal });
        Line($"Mộc Café  ·  Phiếu #{bill.Id:000}", true);
        Line($"{bill.Time:dd/MM/yyyy HH:mm} · {bill.Location}\n{bill.Customer} · {bill.Cashier}");
        foreach (var item in bill.Lines)
            Line($"{item.Quantity} × {item.Name}   {item.Amount:N0} đ\n{item.Options}");
        Line($"Tạm tính   {bill.Subtotal:N0} đ\nGiảm {bill.Code}   {bill.Discount:N0} đ\nDùng {bill.PointsUsed} điểm   {bill.PointsUsed * 1000m:N0} đ");
        Line($"Tổng thu   {bill.Total:N0} đ", true);
        Line($"{bill.MethodName}   {bill.Received:N0} đ\nTrả lại   {bill.Change:N0} đ\nCộng {bill.PointsEarned} điểm");
        PrintDocument($"Mộc Café #{bill.Id}", document);
    }

    public static void Export(SalesReport report, string period)
    {
        var file = new SaveFileDialog { FileName = $"MocCafe-{DateTime.Today:yyyyMMdd}", Filter = "Excel CSV|*.csv" };
        if (file.ShowDialog() != true) return;
        try
        {
            using var output = new StreamWriter(file.FileName, false, new UTF8Encoding(true));
            output.WriteLine("sep=;");
            output.WriteLine($"Mộc Café;{period}");
            output.WriteLine("Hóa đơn;Giờ thu;Ca;Thu ngân;Vị trí;Phương thức;Tạm tính;Tổng giảm;Thực thu;Giá vốn;Lãi gộp");
            foreach (var r in report.Receipts)
                output.WriteLine($"{r.Id};{r.Time:dd/MM/yyyy HH:mm};{r.ShiftId};{Cell(r.Cashier)};{Cell(r.Location)};{r.MethodName};{r.Subtotal};{r.Subtotal - r.Total};{r.Total};{r.Cost};{r.Total - r.Cost}");
            output.WriteLine($"Tổng;;;;;;;{report.Discount};{report.Revenue};{report.Cost};{report.Profit}");
            output.WriteLine();
            output.WriteLine("Món;Số ly;Trước giảm");
            foreach (var item in report.ByProduct) output.WriteLine($"{Cell(item.Name)};{item.Quantity};{item.Amount}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException("Không ghi được báo cáo. Hãy đóng file hoặc chọn thư mục khác.", ex);
        }
    }

    private static string Cell(string text)
    {
        text = text.Trim();
        // Thêm dấu nháy để Excel không hiểu nội dung ô là công thức.
        if (text.Length > 0 && "=+-@".Contains(text[0])) text = "'" + text;
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }
}
