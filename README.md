# Mộc Café POS

Ứng dụng WPF cho một quán cà phê trên Windows, dùng .NET 8 và MySQL. Mỗi máy phát triển có thể dùng một database riêng. Git chỉ đồng bộ mã nguồn và script.

## Chạy thử ngay

Cài [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) trên Windows và mở PowerShell trong thư mục chứa `MocCafe.csproj`.

```powershell
dotnet restore MocCafe.csproj
dotnet run --project MocCafe.csproj -- --demo
```

Chế độ này dùng SQLite trong bộ nhớ. Mỗi lần chạy có 6 món, 7 nguyên liệu, 6 bàn và 1 topping. Tạo tài khoản quản lý, chọn **Mở ca**, nhập tiền đầu ca và vào **Thu ngân**. Đăng xuất vẫn giữ dữ liệu trong phiên. Thoát ứng dụng sẽ xóa toàn bộ dữ liệu thử. Chế độ thử không đọc thông tin tài khoản ngân hàng.

## Nâng cấp từ bản MySQL cũ

1. Đóng các máy bán hàng và sao lưu database `moccafe` bằng MySQL Workbench → Server → Data Export. Chọn cả cấu trúc và dữ liệu.
2. Mở kết nối quản trị. Dùng **Ctrl + Shift + O** mở [MySql.UpgradeV2.sql](Database/MySql.UpgradeV2.sql) và **Ctrl + Shift + Enter** để chạy toàn bộ. Kiểm tra Action Output trước khi tiếp tục.
3. Chạy [MySql.Grants.sql](Database/MySql.Grants.sql) để cấp quyền cho các bảng mới. Script giữ mật khẩu của tài khoản `moccafe_app` đã tồn tại.
4. Chạy [MySql.KiemTra.sql](Database/MySql.KiemTra.sql). Dòng phiên bản phải là 2 và hai truy vấn đối soát cuối trả về 0 dòng. Giữ nguyên `appsettings.Local.json` nếu kết nối cũ vẫn đúng.

**Không chạy lại Seed trên máy có dữ liệu.** Script nâng cấp đóng ca mẫu cũ, giữ giá bán lịch sử, chuyển các dòng đã thu sang `ChiTietThu` và tạo công thức M/L từ định lượng cũ. Hóa đơn cũ chưa có giá vốn sẽ giữ giá trị trống. Không chạy ứng dụng v1 với database đã nâng cấp.

Có thể chạy lại script nâng cấp đã hoàn tất. MySQL tự commit từng lệnh thay đổi cấu trúc. Nếu nâng cấp dừng giữa chừng, kiểm tra lỗi và phục hồi bản sao lưu trước khi chạy lại.

## Cài MySQL trên máy mới

Cài [MySQL Community Server](https://dev.mysql.com/downloads/mysql/) từ 8.0.18 và [MySQL Workbench](https://dev.mysql.com/downloads/workbench/). Kiểm tra dịch vụ bằng `Get-Service -Name 'MySQL*'`. Mặc định ứng dụng kết nối tới `127.0.0.1:3306`. Dùng tài khoản quản trị để chạy lần lượt từng file SQL.

| Bước | File | Kết quả |
|---|---|---|
| 1 | [MySql.Schema.sql](Database/MySql.Schema.sql) | Tạo cấu trúc nền trên database mới |
| 2 | [MySql.Seed.sql](Database/MySql.Seed.sql) | Nạp danh mục một lần khi các bảng còn trống |
| 3 | [MySql.UpgradeV2.sql](Database/MySql.UpgradeV2.sql) | Tạo các bảng và ràng buộc V2 |
| 4 | [MySql.Grants.sql](Database/MySql.Grants.sql) | Tạo tài khoản ứng dụng và cấp quyền |

Sao chép mật khẩu trong cột **generated password** ở bước 4. Nếu tài khoản đã có, dùng mật khẩu cũ. File `SqlServer.Schema.sql` là bản tham khảo cũ.

```powershell
if (!(Test-Path -LiteralPath .\appsettings.Local.json)) {
    Copy-Item -LiteralPath .\appsettings.Local.example.json -Destination .\appsettings.Local.json
}
```

Điền mật khẩu vào `MySqlPassword` trong `appsettings.Local.json`. Dùng `moccafe_app` để bán hàng. Chỉ sử dụng tài khoản quản trị khi cài đặt hoặc nâng cấp. Nếu cần đổi host hoặc cổng, sao chép mục `ConnectionStrings` từ `appsettings.json` sang file local và chỉnh kết nối `MocCafe`. Giữ `UseMySqlCatalog` là `true`. Không commit mật khẩu, thông tin nhận tiền hoặc file local.

## Chạy hằng ngày

```powershell
dotnet build MocCafe.csproj
dotnet run --project MocCafe.csproj
```

Khi kết nối lỗi, ứng dụng đưa ra hai lựa chọn **Thử kết nối lại** và **Dùng thử riêng**. Kiểm tra chữ **MySQL** trước khi bán thật. Sau khi publish, đặt `appsettings.Local.json` cạnh file exe trên máy đích.

### Tài khoản và ca

Lần đầu chủ quán tự tạo tài khoản quản lý với mật khẩu từ 8 đến 128 ký tự. Thực hiện bước này trước khi bàn giao máy cho nhân viên. Không có mật khẩu mặc định. Quản lý mở mục **Nhân viên** để tạo tài khoản, cấp vai trò, khóa hoặc đổi mật khẩu. Đóng ca của nhân viên trước khi sửa tài khoản.

| Vai trò | Thao tác |
|---|---|
| Quản lý | Toàn bộ chức năng, báo cáo, giá vốn và phân quyền |
| Thu ngân | 4 tab **Thu ngân**, **Phòng bàn**, **Pha chế** (chỉ xem) và **Hóa đơn** (tìm và in lại trong ca đang mở). Chọn **Ca của tôi** để xem tiền trong ca. |
| Pha chế | Một màn hình gồm 3 cột **Chờ pha**, **Đang pha**, **Chờ giao**. Chọn **Đã giao khách** để đưa đơn ra khỏi hàng chờ. |

Mỗi thu ngân có một ca mở. Đăng xuất không đóng ca. Tiền mặt dự kiến bằng tiền đầu ca cộng tiền bán hàng thu bằng tiền mặt sau giảm giá. Khoản chuyển khoản được đối soát riêng. Khi kết ca, nhập tiền đếm thực tế và ghi chú chênh lệch. Đơn chưa thu vẫn ở bàn và tính doanh thu vào ca nhận tiền.

### Gọi món và thanh toán

- **Mang đi** cho phép tạo nhiều đơn tạm. Các món chưa gửi chỉ nằm trong phiên đăng nhập. Chọn đồ uống để đổi cỡ, đường, đá, topping, ghi chú và số ly. Danh sách ước tính số ly M còn pha được sau khi trừ giỏ hiện tại. Mở từng món để xem mức tương ứng với tùy chọn thực tế.
- **Phòng bàn** cho phép chọn bàn, gọi thêm và **Gửi pha chế** trước khi thu. Mỗi lượt gửi tạo một phiếu, lưu giá, giá vốn và trừ kho trong cùng giao dịch. Màn hình pha chế MySQL cập nhật mỗi 8 giây khi đang xem. Các màn hình khác có nút **Tải lại**.
- **Chuyển / ghép** chuyển các món chưa thanh toán sang bàn khác. **Tách hóa đơn** cho phép thu một phần số ly của từng dòng. Gửi hết các món mới trước khi tách hoặc chuyển bàn. Khi đã thu hết, bàn tự trống. Thanh toán phần đã gửi không trừ kho lần hai.
- **Thanh toán** có thể gửi món mới và thu tiền cùng lúc. Nhập tiền mặt để xem tiền thừa hoặc kiểm tra giao dịch chuyển khoản rồi xác nhận đã nhận tiền. Vào **Hóa đơn** để in phiếu hoặc chọn Microsoft Print to PDF nếu máy có hỗ trợ.
- **Khách hàng** dùng số điện thoại duy nhất. Tại **Thu ngân**, nhập đủ số điện thoại để chọn khách hoặc dùng **Thêm khách** để tạo mới. Kiểm tra tên khách trước khi thu tiền. Chỉ quản lý được sửa hồ sơ khách hàng.
- Mỗi hóa đơn tích 1 điểm cho mỗi 10.000 đ thực thu, làm tròn xuống. Mỗi điểm dùng đổi 1.000 đ. Mỗi hóa đơn áp dụng tối đa một khuyến mãi còn hiệu lực và đủ mức tối thiểu. Hệ thống giảm theo phần trăm trước khi trừ điểm.

Để hiện VietQR, điền BIN ngân hàng 6 chữ số và số tài khoản nhận tiền trong file local. Giữ nguyên các số 0 đầu và kiểm tra bằng ứng dụng ngân hàng trước khi sử dụng. Mã được tạo tại máy cho số tiền cuối cùng. Phần mềm chưa tự xác nhận giao dịch ngân hàng.

```json
{
  "MySqlPassword": "MAT_KHAU_RIENG",
  "VietQR": {
    "Bin": "",
    "Account": ""
  }
}
```

### Kho, thực đơn và báo cáo

1. Trong **Kho nguyên liệu**, đặt giá vốn theo từng g, ml hoặc cái cho tồn đầu. Khi còn tồn nhưng chưa biết giá vốn, cần bổ sung trước khi nhập hàng. Tạo **Nhà cung cấp**, chọn nguyên liệu và ghi phiếu nhập để tính giá vốn bình quân. Kiểm kho ghi số lượng thực tế. Xuất hủy ghi số lượng bỏ đi. **Thẻ kho** hiển thị từng biến động.
2. Trong **Thực đơn**, thêm hoặc sửa tên, nhóm, ảnh, giá và công thức cho từng cỡ. Tính cả cốc và lượng đường chuẩn. Nguyên liệu đánh dấu điều chỉnh theo % đường được làm tròn lên cho từng ly. Mỗi ly chọn được một topping trong danh sách đang bán.
3. **Tổng quan** tổng hợp doanh thu theo ngày, ca, nhân viên, phương thức và món. Báo cáo mặc định là hôm nay, lọc tối đa 366 ngày. Số tiền từng món là trước giảm. Doanh thu và lãi gộp tính sau giảm. Nếu thiếu giá vốn của bất kỳ dòng nào, báo cáo giữ trống lãi gộp. Xuất CSV để mở bằng Excel, hoặc chọn **In / PDF**.

### Kiểm thử

```powershell
dotnet run --project Tests/MocCafe.Checks.csproj
```

Mặc định bộ kiểm tra dùng SQLite trong bộ nhớ. Để kiểm tra MySQL, chỉ định `MOCCAFE_TEST_DB` trỏ tới một schema thử mới có tiền tố `moccafe_test_`, đã chạy các script theo thứ tự trên với tên database và quyền riêng. Bộ kiểm tra tạo tài khoản, hóa đơn và biến động kho thật trên schema thử. Dùng schema mới cho mỗi lượt chạy.

### Lưu ý triển khai

- Quyền vai trò được kiểm tra trong ứng dụng. Đây là mô hình desktop kết nối MySQL trực tiếp bằng một tài khoản chung. Chỉ triển khai trên các máy và mạng tin cậy.
- Khi gặp lỗi trong lúc thu, kiểm tra hóa đơn và thẻ kho trước khi thực hiện lại. Phiếu đã gửi được giữ trong lịch sử. Bản này chưa hỗ trợ hủy món đã gửi hay hoàn tiền.
- Lỗi kết nối thường gặp gồm dịch vụ MySQL chưa chạy, sai mật khẩu, sai cổng hoặc chưa chạy đủ script nâng cấp và cấp quyền. Dùng [MySql.KiemTra.sql](Database/MySql.KiemTra.sql) để kiểm tra dữ liệu.

## Cấu trúc

| Thư mục | Trách nhiệm |
|---|---|
| `Models/` | Công thức, món, đơn, hóa đơn, khuyến mãi, báo cáo |
| `Repositories/` | Truy vấn tham số hóa và giao dịch dùng chung cho MySQL và phiên thử |
| `Services/` | Xác thực, ca làm, tính tiêu hao, giá vốn và VietQR |
| `ViewModels/` | Trạng thái quầy, lệnh và bộ lọc |
| `Views/`, `Resources/` | Giao diện WPF, biểu mẫu, in và xuất báo cáo |
| `Database/`, `Tests/` | Cài đặt, nâng cấp và kiểm tra nghiệp vụ |
