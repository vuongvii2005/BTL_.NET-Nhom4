# Mộc Café — Cài đặt và chạy trên Windows

Mỗi thành viên dùng một database MySQL riêng trên máy mình. GitHub lưu mã nguồn và các script SQL. Đơn hàng, tồn kho và mật khẩu của từng máy không đồng bộ qua GitHub.

**Đã cài xong?** Xem [Cách chạy hằng ngày](#cách-chạy-hằng-ngày).

## 1. Cài công cụ

| Công cụ | Cách cài |
|---|---|
| [Git for Windows](https://git-scm.com/install/windows) | Chạy bộ cài để dùng lệnh `git clone`. |
| [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) | Chọn **SDK** cho Windows, thường là x64. Chỉ cài Runtime thì chưa đủ để build. |
| [MySQL Community Server](https://dev.mysql.com/downloads/mysql/) | Dùng MySQL 8.0.18 trở lên, có thể chọn 8.4 LTS. Khi cấu hình, bật TCP/IP, dùng cổng `3306`, đặt mật khẩu `root` và chọn chạy dưới dạng Windows Service. |
| [MySQL Workbench](https://dev.mysql.com/downloads/workbench/) | Dùng để chạy file SQL và quản lý bảng. Máy cần có MySQL Server đang chạy. |

Mở PowerShell mới và kiểm tra công cụ đã cài.

```powershell
git --version
dotnet --list-sdks
Get-Service -Name 'MySQL*'
```

Nếu dịch vụ MySQL hiện `Stopped`, nhấn **Win + R**, nhập `services.msc`, tìm dịch vụ MySQL rồi chọn **Start**. Có thể đặt **Startup type → Automatic** để MySQL tự chạy khi bật máy.

## 2. Tải mã nguồn từ GitHub

Mở PowerShell tại thư mục muốn lưu dự án và chạy hai lệnh sau.

```powershell
git clone https://github.com/vuongvii2005/BTL_.NET-Nhom4.git MocCafe
cd MocCafe
```

Các lệnh bên dưới chạy tại thư mục chứa `MocCafe.csproj`. Nếu đã có mã nguồn, chỉ cần mở PowerShell tại thư mục đó.

## 3. Tạo database lần đầu

1. Mở MySQL Workbench và chọn kết nối MySQL trên máy. Nếu chưa có, bấm **+** cạnh **MySQL Connections**, đặt tên tùy ý, nhập Hostname `127.0.0.1`, Port `3306`, Username `root`. Chọn **Test Connection**, nhập mật khẩu quản trị đã đặt khi cài Server, rồi lưu và mở kết nối.
2. Trong cửa sổ SQL Editor, dùng **Ctrl + Shift + O** để mở file SQL. Nếu thấy **Open Model**, đóng hộp thoại đó và chọn **File → Open SQL Script**.
3. Mở từng file theo thứ tự dưới đây. Bỏ chọn văn bản rồi nhấn **Ctrl + Shift + Enter** để chạy toàn bộ file. Kiểm tra **Action Output** trước khi chuyển sang file tiếp theo.

| Thứ tự | File | Kết quả |
|---|---|---|
| 1 | [MySql.Schema.sql](Database/MySql.Schema.sql) | Tạo database `moccafe` và các bảng. |
| 2 | [MySql.Seed.sql](Database/MySql.Seed.sql) | Nạp 6 món, 7 nguyên liệu, công thức và ca làm mặc định. **Chỉ chạy một lần khi các bảng còn trống.** |
| 3 | [MySql.Grants.sql](Database/MySql.Grants.sql) | Tạo tài khoản `moccafe_app` và cấp quyền bán hàng, cập nhật kho. |

**Ngay sau bước 3**, sao chép giá trị ở cột **generated password** trong **Result Grid** để dùng ở phần tiếp theo. Nếu tài khoản đã tồn tại, script giữ mật khẩu cũ. Không chạy `SqlServer.Schema.sql` khi dùng MySQL.

## 4. Cấu hình kết nối

Tạo file riêng trên máy nếu chưa có.

```powershell
if (!(Test-Path .\appsettings.Local.json)) {
    Copy-Item .\appsettings.Local.example.json .\appsettings.Local.json
}
```

Mở `appsettings.Local.json` cạnh `MocCafe.csproj`, thay nội dung giữa hai dấu ngoặc kép bằng mật khẩu của **moccafe_app** vừa nhận.

```json
{
  "MySqlPassword": "DAN_MAT_KHAU_VAO_DAY"
}
```

- Giữ `UseMySqlCatalog` là `true` trong `appsettings.json`. Mặc định ứng dụng dùng `127.0.0.1:3306`, database `moccafe` và user `moccafe_app`.
- Nếu dùng cổng khác, sao chép cả mục `ConnectionStrings` từ `appsettings.json` sang `appsettings.Local.json` và sửa `Port` trong `MocCafe`. Thêm dấu phẩy giữa hai mục JSON.
- Chỉ dùng `root` khi quản trị. Giữ mật khẩu trong `appsettings.Local.json` trên máy cá nhân. File này đã được thêm vào `.gitignore`.

## 5. Build và chạy

```powershell
dotnet restore MocCafe.csproj
dotnet build MocCafe.csproj
dotnet run --project MocCafe.csproj
```

Kiểm tra góc trên bên phải có dòng **MySQL · Đơn hàng và kho**. Nếu thấy **Dữ liệu mẫu**, đơn chỉ lưu trong phiên. Kiểm tra kết nối trước khi bán hàng.

Để kiểm tra dữ liệu, mở [MySql.KiemTra.sql](Database/MySql.KiemTra.sql) trong Workbench và chạy toàn bộ. Trên máy mới, danh sách có 6 món và chưa có hóa đơn. Nếu muốn thử quyền ghi, thanh toán một đơn rồi mở lại ứng dụng và xem **Hóa đơn**. Thao tác này sẽ lưu hóa đơn và trừ kho thật trên database của máy.

## Cách chạy hằng ngày

Đảm bảo dịch vụ MySQL đang chạy rồi mở PowerShell trong thư mục dự án.

```powershell
dotnet run --project MocCafe.csproj
```

Không cần mở Workbench hay chạy lại các file SQL. Để xem bảng, vào **Schemas → moccafe → Tables**, nhấp phải vào bảng rồi chọn **Select Rows**. Mở lại ứng dụng sau khi sửa giá trong bảng `Mon`.

## Lỗi thường gặp

| Hiện tượng | Cách xử lý |
|---|---|
| Không tìm thấy `dotnet` | Cài .NET SDK rồi mở lại PowerShell. |
| Không kết nối được máy chủ | Kiểm tra dịch vụ MySQL và cổng trong Workbench trùng với cấu hình ứng dụng. |
| `1045 Access denied` | Xem tên user trong lỗi. Workbench dùng mật khẩu quản trị khi đăng nhập `root`. Ứng dụng dùng mật khẩu `moccafe_app`. |
| `1146 Table doesn't exist` | Kiểm tra đã chạy thành công file Schema trên đúng máy chủ và đang dùng database `moccafe`. |
| Thiếu quyền ghi khi thanh toán | Chạy lại file Grants bằng `root`, sau đó mở lại ứng dụng. |
| `1062 Duplicate entry` khi nạp mẫu | Dừng chạy Seed và dùng file KiemTra để xem dữ liệu hiện có. |

## Trước khi đẩy lên GitHub

Chạy `git status --short` để kiểm tra danh sách file. Đưa `appsettings.json`, `appsettings.Local.example.json`, `.gitignore` và các script trong `Database/` lên GitHub. Không đưa `appsettings.Local.json`, `bin/`, `obj/` hoặc mật khẩu vào commit.


## Cấu trúc dự án

```text
MocCafe/
├── Commands/             # Lệnh giao diện
│   └── RelayCommand.cs
├── Database/             # Script tạo bảng và nạp dữ liệu mẫu
│   ├── MySql.Schema.sql
│   ├── MySql.Seed.sql
│   ├── MySql.Grants.sql
│   ├── MySql.KiemTra.sql
│   └── SqlServer.Schema.sql
├── Helpers/              # Tiện ích dùng chung
│   ├── DbConnection.cs
│   └── ObservableObject.cs
├── Models/               # Đối tượng dữ liệu
│   ├── Ingredient.cs
│   ├── Order.cs
│   ├── OrderLine.cs
│   ├── OrderStatus.cs
│   ├── Product.cs
│   ├── ProductSales.cs
│   ├── Receipt.cs
│   ├── SalesReport.cs
│   └── StockDeduction.cs
├── Repositories/         # Truy xuất dữ liệu
│   ├── ICatalogRepository.cs
│   ├── ISalesRepository.cs
│   ├── MySqlCatalogRepository.cs
│   ├── MySqlSalesRepository.cs
│   └── SampleCatalogRepository.cs
├── Resources/            # Tài nguyên giao diện
│   ├── Icons/            # Biểu tượng
│   │   └── Brand.xaml
│   ├── Images/           # Hình minh họa
│   │   └── Drinks.xaml
│   └── Styles/           # Định dạng dùng chung
│       └── Controls.xaml
├── Services/             # Nghiệp vụ bán hàng và kho
│   ├── InventoryService.cs
│   └── PaymentService.cs
├── ViewModels/           # Dữ liệu và thao tác của từng màn hình
│   ├── Auth/             # Dành cho đăng nhập
│   ├── Dashboard/        # Điều phối dữ liệu giữa các màn hình
│   │   └── MainViewModel.cs
│   ├── Inventory/        # Theo dõi tồn kho
│   │   └── IngredientViewModel.cs
│   ├── Orders/           # Xử lý đơn hàng
│   │   ├── CashierViewModel.cs
│   │   └── ReceiptViewModel.cs
│   ├── Products/         # Thực đơn và công thức
│   │   └── RecipeViewModel.cs
│   └── Reports/          # Tổng hợp doanh thu
│       └── ReportViewModel.cs
├── Views/                # Giao diện XAML
│   ├── Auth/             # Dành cho đăng nhập
│   ├── Dashboard/        # Tóm tắt bán hàng
│   │   └── SessionSummary.xaml
│   ├── Inventory/        # Kho nguyên liệu
│   │   └── InventoryView.xaml
│   ├── Orders/           # Thu ngân, hóa đơn và pha chế
│   │   ├── CashierView.xaml
│   │   ├── HistoryView.xaml
│   │   └── KitchenView.xaml
│   ├── Products/         # Thực đơn
│   │   └── MenuView.xaml
│   └── Reports/          # Báo cáo doanh thu
│       └── ReportView.xaml
├── .gitignore
├── App.xaml
├── appsettings.json
├── appsettings.Local.example.json
├── appsettings.Local.json
├── MainWindow.xaml
├── MocCafe.csproj
├── MocCafe.slnx
└── README.md
```

