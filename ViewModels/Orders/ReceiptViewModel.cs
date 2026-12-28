using System.Windows.Input;
using MocCafe.Commands;
using MocCafe.Helpers;
using MocCafe.Models;

namespace MocCafe.ViewModels.Orders;

public sealed class ReceiptViewModel : ObservableObject
{
    public ReceiptViewModel(Receipt receipt, Action<ReceiptViewModel> advance)
    {
        Receipt = receipt;
        AdvanceCommand = new RelayCommand(() => advance(this));
        Details = string.Join(Environment.NewLine, receipt.Lines.Select(line =>
            $"{line.Quantity} × {line.Name}  ·  {line.Options}"));
    }

    public Receipt Receipt { get; }
    public string Details { get; }
    public ICommand AdvanceCommand { get; }

    public string Status => Receipt.Status switch
    {
        OrderStatus.Waiting => "Chờ pha",
        OrderStatus.Making => "Đang pha",
        OrderStatus.Ready => "Chờ giao",
        _ => "Đã giao"
    };

    public string NextAction => Receipt.Status switch
    {
        OrderStatus.Waiting => "Bắt đầu pha",
        OrderStatus.Making => "Pha xong",
        OrderStatus.Ready => "Xác nhận giao",
        _ => "Đã giao"
    };

    public void RefreshStatus()
    {
        Notify(nameof(Status));
        Notify(nameof(NextAction));
    }
}
