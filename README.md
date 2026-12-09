# Website quản lý thư viện

Đồ án chuyên ngành: hệ thống quản lý thư viện cho ba vai trò **Admin**, **Thủ thư** và **Bạn đọc** (tra cứu, mượn – trả, đặt trước, phí, kiểm kê, thống kê).

Đặc tả nghiệp vụ, CSDL, API và màn hình nằm trong [docs/SPEC.md](docs/SPEC.md).

## Công nghệ

| Phần | Công nghệ |
|---|---|
| Backend | .NET 10, ASP.NET Core Web API (Controllers), EF Core 10, ASP.NET Core Identity + JWT, FluentValidation, Serilog, ClosedXML, MailKit |
| CSDL | SQL Server (Express trở lên) |
| Frontend | React 19, TypeScript, Vite, Ant Design 6, React Router, TanStack Query, Axios, Recharts, Day.js |
| Kiểm thử | xUnit + SQLite in-memory |

## Yêu cầu cài đặt

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (phiên bản ghi trong `global.json`)
- [Node.js LTS](https://nodejs.org) (22.12 trở lên)
- SQL Server Express (2019 trở lên) và SSMS
- Git

## Chạy môi trường phát triển

> **Tải về và chạy thử nhanh:** xem [HUONG-DAN-CAI-DAT.md](HUONG-DAN-CAI-DAT.md). Cài phần mềm ở trên, nhấp đúp `run.bat` là xong, không cần chạy script SQL.

Cấu hình mặc định dùng `localhost\SQLEXPRESS` và khóa JWT riêng cho Development trong `appsettings.Development.json`. Máy dùng instance SQL Server khác thì sửa `appsettings.json`, hoặc ghi đè bằng user-secrets để không phải sửa file:

```powershell
dotnet user-secrets set "ConnectionStrings:Default" "Server=TEN-MAY\TEN-INSTANCE;Database=LibraryDb;Trusted_Connection=True;TrustServerCertificate=True" --project backend/src/Library.Api
```

Cài thư viện giao diện một lần:

```powershell
cd frontend
npm install
cd ..
```

Chạy `run.bat`, hoặc mở hai terminal:

```powershell
# Terminal 1 – API tại http://localhost:5080, Swagger tại /swagger
dotnet run --project backend/src/Library.Api --launch-profile http
```

```powershell
# Terminal 2 – Giao diện tại http://localhost:5173
cd frontend
npm run dev
```

Lần chạy API đầu tiên sẽ tự áp dụng migration và nạp dữ liệu mẫu. Ở môi trường này email không được gửi thật mà ghi ra log của API, kể cả liên kết đặt lại mật khẩu.

### Lệnh kiểm tra

```powershell
dotnet test                 # Unit test backend
cd frontend
npm run build               # Kiểm tra kiểu và build giao diện
npm run lint
```

## Chạy bản demo

Bản demo gói giao diện vào API, chạy trên một cổng duy nhất. CSDL phải có sẵn: hãy chạy môi trường phát triển ít nhất một lần để tạo dữ liệu, vì bản demo không tự migrate và không nạp dữ liệu mẫu.

```powershell
# Build frontend, chép vào Api/wwwroot, dotnet publish ra thư mục publish/
powershell -ExecutionPolicy Bypass -File scripts/build-demo.ps1

# Chạy (user-secrets chỉ có hiệu lực ở Development nên phải đặt Jwt__Key bằng biến môi trường)
$env:Jwt__Key = "<chuoi-ngau-nhien-it-nhat-32-ky-tu>"
$env:ASPNETCORE_URLS = "http://localhost:5080"
cd publish
dotnet Library.Api.dll
```

Mở <http://localhost:5080>. Nếu máy dùng instance SQL Server khác, đặt thêm biến `ConnectionStrings__Default` trước khi chạy.

Bản demo tắt Swagger, không nạp dữ liệu mẫu và gửi header Content-Security-Policy. Muốn dùng chức năng quên mật khẩu, cấu hình mục `Smtp` qua biến môi trường (`Smtp__Host`, `Smtp__User`, `Smtp__Password`, `Smtp__From`).

## Ảnh bìa mẫu

Dữ liệu mẫu có sẵn ảnh bìa cho 109/150 đầu sách (nguồn: [Open Library](https://openlibrary.org), dùng để minh họa). Ảnh nằm trong `backend/src/Library.Infrastructure/Persistence/Seed/covers/`, được nhúng vào assembly và phục vụ tại `/seed-covers/...`; trường `anhBia` trong `Seed/data/dau-sach.json` chỉ ra tệp của từng sách. Sách chưa có ảnh hiển thị bìa màu tự sinh.

Khi chạy ở Development, seeder gán ảnh mẫu cho các đầu sách còn trống ảnh (kể cả CSDL đã seed từ trước) và không ghi đè ảnh do thủ thư tải lên. Ảnh tải lên qua giao diện vẫn lưu ở `wwwroot/uploads/covers`.

```powershell
# Tìm và tải ảnh cho sách mới thêm vào dau-sach.json (cần Python 3.10+ và Pillow)
python scripts/fetch-covers.py
```

Nên xem lại ảnh sau khi tải vì tìm theo tên đôi khi lấy nhầm bìa. Ảnh sai thì xóa tệp và đặt `"anhBia": ""` để script bỏ qua; muốn dùng ảnh tự chọn thì chép tệp `.jpg` vào thư mục trên và ghi tên tệp vào `anhBia`.

## Tài khoản mẫu

| Tên đăng nhập | Mật khẩu | Vai trò | Ghi chú |
|---|---|---|---|
| `admin` | `Admin@123` | Admin | |
| `thuthu` | `ThuThu@123` | Thủ thư | |
| `bandoc1`, `bandoc2`, `bandoc3` | `BanDoc@123` | Bạn đọc | Thẻ hoạt động |
| `bandoc4` | `BanDoc@123` | Bạn đọc | Có 1 cuốn quá hạn |
| `bandoc5` | `BanDoc@123` | Bạn đọc | Thẻ hết hạn |
| `bandoc6` | `BanDoc@123` | Bạn đọc | Thẻ bị khóa |

## Cấu trúc thư mục

```text
backend/
  src/
    Library.Domain/          Entity, enum, exception nghiệp vụ
    Library.Application/     Service, DTO, validator theo từng module trong Features/
    Library.Infrastructure/  DbContext, migration, seed, Identity, tác vụ nền
    Library.Api/             Controller, middleware, Program.cs, wwwroot/
  tests/Library.UnitTests/   Unit test
frontend/
  src/
    api/                     Axios và hàm gọi API theo nhóm
    types/                   Kiểu TypeScript khớp DTO
    hooks/                   useAuth và hook TanStack Query
    contexts/                AuthContext
    routes/                  Bảng định tuyến, ProtectedRoute
    layouts/                 PublicLayout, AccountLayout, AdminLayout
    pages/                   public/, account/, admin/
    components/              Thành phần dùng chung
    utils/                   Định dạng, enum, kiểm tra dữ liệu
scripts/build-demo.ps1       Đóng gói bản demo
scripts/fetch-covers.py      Tải ảnh bìa cho dữ liệu mẫu
docs/SPEC.md                 Đặc tả nghiệp vụ, CSDL, API, màn hình
```
