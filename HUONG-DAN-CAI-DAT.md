# Hướng dẫn cài đặt và chạy

Tài liệu này hướng dẫn tải project về máy Windows và chạy thử. **Không cần chạy script SQL**: lần chạy đầu, chương trình tự tạo cơ sở dữ liệu `LibraryDb`, tạo bảng và nạp dữ liệu mẫu (150 đầu sách kèm ảnh bìa, tài khoản, phiếu mượn).

## 1. Cài phần mềm cần thiết

| Phần mềm | Ghi chú | Tải về |
|---|---|---|
| .NET 10 SDK | Bản 10.0.403 trở lên. Chọn **SDK**, không phải Runtime | <https://dotnet.microsoft.com/download/dotnet/10.0> |
| Node.js LTS | Bản 22.12 trở lên | <https://nodejs.org> |
| SQL Server Express | Bản 2019 trở lên. Chọn kiểu cài **Basic**, giữ tên instance mặc định `SQLEXPRESS` | <https://www.microsoft.com/sql-server/sql-server-downloads> |
| SSMS | Không bắt buộc, dùng để xem dữ liệu | <https://aka.ms/ssms> |

Kiểm tra bằng PowerShell sau khi cài:

```powershell
dotnet --version   # 10.0.403 trở lên
node --version     # v22.12 trở lên
```

## 2. Tải project

Cách 1, dùng Git:

```powershell
git clone https://github.com/phamthoai28112004-ctrl/LibraryManagement.git
cd LibraryManagement
```

Cách 2, không cần Git: trên trang GitHub bấm **Code → Download ZIP**, giải nén ra một thư mục, ví dụ `D:\LibraryManagement`.

## 3. Kiểm tra tên SQL Server

Project mặc định kết nối tới `localhost\SQLEXPRESS` bằng tài khoản Windows. Nếu SQL Server được cài với tên mặc định ở bước 1 thì **bỏ qua bước này**.

Nếu máy dùng tên khác (xem trong ô *Server name* khi mở SSMS), sửa dòng `Default` trong `backend/src/Library.Api/appsettings.json`:

```json
"ConnectionStrings": {
  "Default": "Server=localhost\\SQLEXPRESS;Database=LibraryDb;Trusted_Connection=True;TrustServerCertificate=True"
}
```

| SQL Server trên máy | Giá trị `Server=` |
|---|---|
| SQL Server Express (mặc định) | `localhost\\SQLEXPRESS` |
| SQL Server Developer/Standard, instance mặc định | `localhost` |
| Instance có tên riêng | `TEN-MAY\\TEN-INSTANCE` |
| LocalDB (đi kèm Visual Studio) | `(localdb)\\MSSQLLocalDB` |

Trong file JSON, dấu `\` phải viết thành `\\`.

## 4. Chạy

**Cách nhanh:** nhấp đúp file `run.bat` ở thư mục gốc.

Script sẽ cài thư viện cho giao diện (chỉ lần đầu, cần mạng), mở hai cửa sổ *Library API* và *Library Web*, rồi tự mở trình duyệt khi mọi thứ sẵn sàng. Lần đầu mất khoảng 1–3 phút để build và tạo CSDL.

**Cách thủ công:** mở hai cửa sổ PowerShell tại thư mục project.

```powershell
# Cửa sổ 1 – API
dotnet run --project backend/src/Library.Api --launch-profile http
```

```powershell
# Cửa sổ 2 – Giao diện
cd frontend
npm install      # chỉ lần đầu
npm run dev
```

Sau khi chạy:

| Địa chỉ | Nội dung |
|---|---|
| <http://localhost:5173> | Website |
| <http://localhost:5080/swagger> | Tài liệu và thử API (Swagger) |

Muốn dừng, đóng hai cửa sổ trên (hoặc nhấn `Ctrl+C` trong từng cửa sổ).

## 5. Tài khoản đăng nhập mẫu

| Tên đăng nhập | Mật khẩu | Vai trò | Ghi chú |
|---|---|---|---|
| `admin` | `Admin@123` | Admin | Toàn quyền thủ thư, thêm quản lý tài khoản, phân quyền, quy định, miễn phí |
| `thuthu` | `ThuThu@123` | Thủ thư | Quầy mượn trả, sách, bạn đọc, kiểm kê |
| `bandoc1` | `BanDoc@123` | Bạn đọc | Thẻ hoạt động, có thể mượn và đặt trước |
| `bandoc4` | `BanDoc@123` | Bạn đọc | Đang có 1 cuốn quá hạn |
| `bandoc5` | `BanDoc@123` | Bạn đọc | Thẻ hết hạn |
| `bandoc6` | `BanDoc@123` | Bạn đọc | Thẻ bị khóa |

Ngoài ra còn `bandoc2`, `bandoc3` (mật khẩu `BanDoc@123`), thẻ hoạt động.

## 6. Lỗi thường gặp

| Hiện tượng | Cách xử lý |
|---|---|
| Cửa sổ API báo `A network-related or instance-specific error` hoặc `Cannot open database` | SQL Server chưa chạy hoặc sai tên. Mở *Services* (`services.msc`), kiểm tra dịch vụ **SQL Server (SQLEXPRESS)** đang *Running*; nếu tên khác, làm lại bước 3 |
| `Login failed for user` | Tài khoản Windows chưa có quyền trên SQL Server. Cài lại SQL Server Express bằng tài khoản quản trị máy, hoặc thêm login trong SSMS |
| `A compatible .NET SDK was not found` | Cài .NET 10 SDK bản mới nhất (bước 1), sau đó mở lại cửa sổ PowerShell |
| `'npm' is not recognized` | Cài Node.js rồi mở lại cửa sổ PowerShell |
| `Address already in use` / cổng 5080 hoặc 5173 bận | Tắt chương trình đang dùng cổng đó, hoặc tắt các cửa sổ API/Web đang mở từ lần trước |
| Script `.ps1` bị chặn (*running scripts is disabled*) | Dùng `run.bat` thay vì chạy trực tiếp `run.ps1` |
| Trang web mở được nhưng không đăng nhập được | API chưa khởi động xong, chờ thêm và tải lại trang. Xem lỗi trong cửa sổ *Library API* |

Muốn làm lại dữ liệu mẫu từ đầu: xóa database `LibraryDb` trong SSMS rồi chạy lại, chương trình sẽ tạo lại.

## 7. Ghi chú

- Ở chế độ chạy thử, email (ví dụ quên mật khẩu) không gửi thật mà được ghi ra cửa sổ *Library API*, kể cả liên kết đặt lại mật khẩu.
- Khóa JWT trong `appsettings.Development.json` chỉ dùng để chạy thử. Bản triển khai thật (xem mục *Chạy bản demo* trong [README.md](README.md)) bắt buộc đặt khóa riêng qua biến môi trường.
