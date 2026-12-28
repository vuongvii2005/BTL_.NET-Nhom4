using MocCafe.Models;

namespace MocCafe.Repositories;

public interface ISalesRepository
{
    IReadOnlyList<Receipt> GetSales();
    Receipt SavePayment(Order order, decimal cash, IReadOnlyList<StockDeduction> deductions);
    void UpdateStatus(int orderId, OrderStatus current, OrderStatus next);
}
