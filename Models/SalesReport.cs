namespace MocCafe.Models;

public sealed class SalesReport
{
    public SalesReport(IReadOnlyList<Receipt> sales)
    {
        ReceiptCount = sales.Count;
        Revenue = sales.Sum(receipt => receipt.Total);
        ByProduct = sales
            .SelectMany(receipt => receipt.Lines)
            .GroupBy(line => line.Name)
            .Select(group => new ProductSales(
                group.Key,
                group.Sum(line => line.Quantity),
                group.Sum(line => line.Amount)))
            .ToList();
    }

    public int ReceiptCount { get; }
    public decimal Revenue { get; }
    public IReadOnlyList<ProductSales> ByProduct { get; }
}
