using MocCafe.Models;

namespace MocCafe.ViewModels.Reports;

public sealed class ReportViewModel(IReadOnlyList<Receipt> sales)
{
    public SalesReport Sales { get; } = new SalesReport(sales);
    public int Cups => Sales.ByProduct.Sum(item => item.Quantity);
    public decimal Average => Sales.ReceiptCount == 0 ? 0 : Sales.Revenue / Sales.ReceiptCount;
}
