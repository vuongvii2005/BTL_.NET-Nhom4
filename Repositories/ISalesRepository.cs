using MocCafe.Models;

namespace MocCafe.Repositories;

public interface ISalesRepository
{
    List<CafeTable> Tables();
    List<(int TableId, SoldLine Line)> OpenLines();
    List<Ticket> Pending();
    List<Receipt> Sales(DateTime from, DateTime to, int? shiftId = null);
    void SaveTable(int id, string area, string name);
    void Move(int from, int to, IReadOnlyList<SoldLine> expected);
    void Send(int tableId, IReadOnlyList<OrderLine> lines);
    int Pay(Checkout checkout);
    void Advance(Ticket ticket);
}
