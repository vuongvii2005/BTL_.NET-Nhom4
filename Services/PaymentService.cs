using MocCafe.Models;
using MocCafe.Repositories;

namespace MocCafe.Services;

public sealed class PaymentService
{
    private readonly InventoryService _inventory;
    private readonly ISalesRepository? _repository;
    private readonly List<Receipt> _sales;

    public PaymentService(InventoryService inventory, ISalesRepository? repository = null)
    {
        _inventory = inventory;
        _repository = repository;
        _sales = repository?.GetSales().ToList() ?? new List<Receipt>();
        Sales = _sales.AsReadOnly();
    }

    public IReadOnlyList<Receipt> Sales { get; }

    public Receipt Pay(Order order, decimal cash)
    {
        if (order.Lines.Count == 0)
        {
            throw new InvalidOperationException("Đơn chưa có món.");
        }

        if (cash < order.Total)
        {
            string missing = (order.Total - cash).ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
            throw new InvalidOperationException($"Còn thiếu {missing} đ.");
        }

        var deductions = _inventory.PrepareDeductions(order);
        var receipt = _repository?.SavePayment(order, cash, deductions)
            ?? new Receipt(_sales.Count + 1, DateTime.Now, order.Lines, cash);

        // Giữ nguyên đơn và kho trên màn hình khi giao dịch lưu trữ thất bại.
        _inventory.ApplyDeductions(deductions);
        _sales.Add(receipt);
        order.Clear();

        return receipt;
    }

    public void Advance(Receipt receipt)
    {
        if (receipt.Status == OrderStatus.Delivered)
        {
            return;
        }

        var next = receipt.Status + 1;
        _repository?.UpdateStatus(receipt.Id, receipt.Status, next);
        receipt.Status = next;
    }
}
