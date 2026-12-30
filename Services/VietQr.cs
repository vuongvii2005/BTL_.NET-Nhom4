using System.Globalization;
using QRCoder;
using MocCafe.Models;

namespace MocCafe.Services;

public static class VietQr
{
    // Tạo ảnh QR cho màn hình thanh toán. Thu ngân vẫn phải kiểm tra tiền về.
    public static byte[] Image(string bin, string account, decimal amount)
    {
        using var qr = QRCodeGenerator.GenerateQrCode(Payload(bin, account, amount), QRCodeGenerator.ECCLevel.M);
        using var png = new PngByteQRCode(qr);
        return png.GetGraphic(6);
    }

    public static string Payload(string bin, string account, decimal amount)
    {
        Validate.Money(amount);
        if (bin.Length != 6 || !bin.All(char.IsAsciiDigit) || account.Length is < 1 or > 19 ||
            !account.All(char.IsAsciiDigit) || amount == 0)
            throw new InvalidOperationException("Kiểm tra BIN, tài khoản và số tiền để tạo VietQR.");
        static string Field(string id, string value) => $"{id}{value.Length:00}{value}";
        string receiver = Field("00", bin) + Field("01", account);
        string bank = Field("00", "A000000727") + Field("01", receiver) + Field("02", "QRIBFTTA");
        string data = "000201010212" + Field("38", bank) + "5303704" +
            Field("54", amount.ToString("0", CultureInfo.InvariantCulture)) + "5802VN6304";
        int crc = 0xffff;
        foreach (char c in data)
        {
            crc ^= c << 8;
            for (int i = 0; i < 8; i++)
                crc = ((crc << 1) ^ ((crc & 0x8000) == 0 ? 0 : 0x1021)) & 0xffff;
        }
        return data + crc.ToString("X4");
    }
}
