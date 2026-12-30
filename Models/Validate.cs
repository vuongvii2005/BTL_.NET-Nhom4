namespace MocCafe.Models;

internal static class Validate
{
    public static void Money(decimal value)
    {
        if (value is < 0 or > 999_999_999_999 || value != decimal.Truncate(value))
            throw new InvalidOperationException("Số tiền phải là số nguyên không âm, tối đa 12 chữ số.");
    }

    public static void Text(string value, int length)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > length)
            throw new InvalidOperationException($"Vui lòng nhập đủ thông tin, tối đa {length} ký tự.");
    }
}
