using System.Windows;
using System.Windows.Input;

namespace MocCafe.Commands;

public sealed class RelayCommand(Action<object?> execute) : ICommand
{
    public RelayCommand(Action execute) : this(_ => execute()) { }

    public bool CanExecute(object? parameter) => true;
    public void Execute(object? parameter)
    {
        // Bấm nút thì CommandParameter trong XAML được truyền vào hàm bên ViewModel.
        try { execute(parameter); }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Mộc Café", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }
}
