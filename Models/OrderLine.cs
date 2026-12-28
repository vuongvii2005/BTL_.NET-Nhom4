namespace MocCafe.Models;

public sealed record OrderLine(
    Product Product,
    bool Large,
    int Sugar,
    string Ice,
    bool Pearls,
    int Quantity)
{
    public string Name => Product.Name;

    // Đơn cũ luôn dùng giá đã lưu, kể cả khi giá món hoặc phụ phí thay đổi.
    public decimal? PriceAtSale { get; init; }

    public decimal UnitPrice => PriceAtSale ?? Product.Price
        + (Large ? 5_000m : 0)
        + (Pearls ? 5_000m : 0);

    public decimal Amount => UnitPrice * Quantity;

    public string Options => $"{(Large ? "L" : "M")}, đường {Sugar}%, {Ice}"
        + (Pearls ? ", trân châu" : "");
}
