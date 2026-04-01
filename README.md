# Hướng dẫn sử dụng — QuanLyGiuXe

Tệp này hướng dẫn nhanh cách cấu hình và chạy project trên máy dev (nhiều dev dùng chung cấu hình).

## Yêu cầu
- .NET 8 SDK
- Visual Studio 2022/2026 (hoặc VS Code với WPF hỗ trợ)
- SQL Server / LocalDB (mặc định dùng `(localdb)\\MSSQLLocalDB`)
- (Tùy chọn) Camera và thiết bị RFID (mặc định RFIDService mở `COM3`)

## Cấu hình kết nối cơ sở dữ liệu
Project đọc chuỗi kết nối theo thứ tự ưu tiên:
1. Biến môi trường `DB_CONNECTION` (override cao nhất)
2. `appsettings.Development.json` (mỗi dev có thể tạo file này, file này được .gitignore)
3. `appsettings.json` (mặc định trong repo)
4. Các chuỗi mặc định (LocalDB, SQLExpress)

- Ví dụ `appsettings.Development.json` (không commit):
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=BaiXe;Trusted_Connection=True;"
  }
}
```

- Đặt biến môi trường (PowerShell, tạm thời cho session hiện tại):
```powershell
$env:DB_CONNECTION = 'Server=(localdb)\\MSSQLLocalDB;Database=BaiXe;Trusted_Connection=True;'
```
- Đặt biến môi trường vĩnh viễn cho user:
```powershell
[Environment]::SetEnvironmentVariable('DB_CONNECTION','Server=(localdb)\\MSSQLLocalDB;Database=BaiXe;Trusted_Connection=True;','User')
```
- Trong Visual Studio: Project -> Properties -> Debug -> Environment variables: thêm `DB_CONNECTION=...` nếu muốn override khi debug.
- Sơ đồ flow thứ tự ưu tiên khi app đọc connection string

          ┌───────────────────────────────┐
          │   Start: DatabaseService       │
          └───────────────┬───────────────┘
                          │
                          ▼
        ┌─────────────────────────────────┐
        │ Có biến môi trường DB_CONNECTION?│
        └───────────────┬─────────────────┘
            Yes         │        No
            ▼           │
┌─────────────────────┐ │
│  Dùng DB_CONNECTION │ │
└─────────────┬───────┘ │
              │           ▼
              │   ┌───────────────────────────────┐
              │   │ Có file appsettings.Development│
              │   │ .json không?                  │
              │   └───────────────┬───────────────┘
              │       Yes       │       No
              │       ▼         │
              │  Dùng connection│
              │  string trong    │
              │  appsettings.   │
              │  Development.json│
              │                  ▼
              │        ┌───────────────────────┐
              │        │ Dùng appsettings.json │
              │        │ (file chung trong repo)│
              │        └───────────────┬───────┘
              │                        ▼
              │            ┌───────────────────┐
              │            │ Dùng connection   │
              │            │ string hardcode   │
              │            └───────────────────┘
              ▼
           Finish: connectionString đã xác định
## Tạo database và bảng (chạy trên SSMS hoặc sqlcmd)
Nếu chưa có database `BaiXe`, chạy script sau để tạo cơ sở dữ liệu và các bảng cần thiết:

```sql
CREATE DATABASE BaiXe;
GO
USE BaiXe;
GO

CREATE TABLE RFIDCards (
    Id INT IDENTITY PRIMARY KEY,
    CardUID VARCHAR(100) NOT NULL UNIQUE,
    BienSo NVARCHAR(50) NULL,
    LoaiThe NVARCHAR(50) NULL,
    CreatedAt DATETIME DEFAULT GETDATE(),
    Status INT DEFAULT 1
);

CREATE TABLE XeTrongBai (
    Id INT IDENTITY PRIMARY KEY,
    CardUID VARCHAR(100) NULL,
    BienSo NVARCHAR(50) NULL,
    ThoiGianVao DATETIME NULL,
    AnhXe NVARCHAR(MAX) NULL
);

CREATE TABLE LichSuXe (
    Id INT IDENTITY PRIMARY KEY,
    BienSo NVARCHAR(50) NULL,
    ThoiGianVao DATETIME NULL,
    ThoiGianRa DATETIME NULL,
    Tien DECIMAL(18,2) NULL,
    AnhXe NVARCHAR(MAX) NULL
);
GO
```

### Chạy script bằng PowerShell / sqlcmd

Nếu bạn sử dụng LocalDB (mặc định):

- Khởi LocalDB (nếu cần):
```powershell
sqllocaldb start MSSQLLocalDB
```

- Chạy file `create_baixe.sql` bằng `sqlcmd` (Windows Authentication):
```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -i .\create_baixe.sql
```

Nếu bạn sử dụng SQL Server (instance tên khác hoặc remote):

- Kết nối tới instance và chạy script:
```powershell
sqlcmd -S "SERVER_NAME\INSTANCE_NAME" -E -i .\create_baixe.sql
# Hoặc nếu cần dùng SQL login:
sqlcmd -S "server.address,1433" -U your_user -P your_password -i .\create_baixe.sql
```

Gợi ý thay thế PowerShell: nếu bạn có module `SqlServer` cài đặt, có thể dùng `Invoke-Sqlcmd`:
```powershell
Invoke-Sqlcmd -InputFile .\create_baixe.sql -ServerInstance "(localdb)\MSSQLLocalDB"
```

Hoặc mở `create_baixe.sql` trong SQL Server Management Studio (SSMS) và click Execute.


## Chạy ứng dụng
1. Mở solution trong Visual Studio.
2. Đảm bảo `DB_CONNECTION` hoặc `appsettings.Development.json` trỏ tới instance có database `BaiXe`.
3. Build rồi chạy (F5).

## Lưu ý phần cứng
- RFID: mặc định `Services/RFIDService.cs` mở `COM3`. Nếu máy bạn dùng cổng khác, chỉnh `SerialPort("COM3", 9600)` trong `RFIDService`.
- Camera: nếu không có camera, một số chức năng liên quan camera sẽ không hoạt động; app đã có thông báo khi không tìm thấy camera.

## Debug / Chẩn đoán
- Nếu xuất hiện `XamlParseException` -> xem `InnerException` trong debugger (bật Break on Thrown CLR exceptions để dừng chỗ ném exception gốc).
- Nếu lỗi kết nối DB: `DatabaseService` sẽ liệt kê candidate connection strings và thông báo lỗi chi tiết — dùng thông báo đó để chỉnh cấu hình.

## Bảo mật
- Không commit chuỗi kết nối chứa mật khẩu vào Git.
- Sử dụng `Integrated Security` (Windows auth) hoặc biến môi trường/secret store cho credentials.

