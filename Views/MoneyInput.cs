using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MocCafe.Views;

public sealed class MoneyInput : TextBox
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    public MoneyInput()
    {
        TextAlignment = TextAlignment.Right;
        Height = 44;
        DataObject.AddPastingHandler(this, (sender, e) =>
        {
            var pasted = e.DataObject.GetData(DataFormats.UnicodeText) as string;
            if (pasted == null || !TryRead(pasted, out _)) e.CancelCommand();
        });
    }

    public decimal? Amount => TryRead(Text, out var amount) ? amount : null;
    public decimal Value => Amount ??
        throw new InvalidOperationException("Nhập số tiền từ 0 đến 999.999.999.999 đ bằng chữ số.");

    protected override void OnPreviewTextInput(TextCompositionEventArgs e)
    {
        if (!e.Text.All(char.IsAsciiDigit)) e.Handled = true;
        base.OnPreviewTextInput(e);
    }

    private static bool TryRead(string text, out decimal amount)
        => decimal.TryParse(text.Replace(".", ""), NumberStyles.None, CultureInfo.InvariantCulture, out amount)
            && amount <= 999_999_999_999m && (!text.Contains('.') || text == amount.ToString("N0", Vietnamese));

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (SelectionLength == 0 && Keyboard.Modifiers == ModifierKeys.None)
        {
            if (e.Key == Key.Back && CaretIndex > 0 && Text[CaretIndex - 1] == '.') CaretIndex--;
            if (e.Key == Key.Delete && CaretIndex < Text.Length && Text[CaretIndex] == '.') CaretIndex++;
        }
        base.OnPreviewKeyDown(e);
    }

    protected override void OnTextChanged(TextChangedEventArgs e)
    {
        string digits = Text.Replace(".", "");
        if (digits.Length <= 12 && decimal.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var amount))
        {
            string formatted = amount.ToString("N0", Vietnamese);
            if (Text != formatted)
            {
                // Đếm số chữ số bên phải để thêm dấu chấm xong con trỏ vẫn ở chỗ đang sửa.
                int remaining = Text[CaretIndex..].Count(char.IsAsciiDigit);
                Text = formatted;
                int position = formatted.Length;
                while (position > 0 && remaining > 0)
                    if (char.IsAsciiDigit(formatted[--position])) remaining--;
                CaretIndex = position;
            }
        }
        base.OnTextChanged(e);
    }
}
