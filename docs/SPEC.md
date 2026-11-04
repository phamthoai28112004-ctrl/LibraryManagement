# SPEC – Đặc tả hệ thống quản lý thư viện

Nguồn: báo cáo đồ án (Chương II–III) + tài liệu Thiết kế kiến trúc chi tiết. Khi code, tên entity/cột/route phải khớp file này.

## 1. Vai trò

| Vai trò (role) | Mô tả |
|---|---|
| Khách (chưa đăng nhập) | Tra cứu, xem chi tiết sách, đăng ký tài khoản |
| `BanDoc` | Đặt trước, đăng ký mượn trực tuyến, gia hạn, xem sách đang mượn/lịch sử/phí/thông báo |
| `ThuThu` | Quản lý danh mục, đầu sách, bản sao, bạn đọc, thẻ; mượn, trả, gia hạn tại quầy, mất/hư hỏng, phí, kiểm kê, thống kê |
| `Admin` | Toàn bộ quyền ThuThu + quản lý tài khoản, phân quyền, cấu hình quy định, miễn phí |

## 2. Quy tắc nghiệp vụ (giá trị mặc định lưu trong bảng `CauHinh`)

| Mã | Quy tắc | Khóa CauHinh = mặc định |
|---|---|---|
| QD01 | Thẻ hiệu lực N tháng từ ngày cấp | `SoThangHieuLucThe` = 12 |
| QD02 | Số cuốn mượn đồng thời tối đa (tính cả cuốn quá hạn chưa trả) | `SoCuonToiDa` = 5 |
| QD03 | Hạn mượn = ngày mượn (ngày VN) + N ngày | `SoNgayMuon` = 14 |
| QD04 | Gia hạn tối đa N lần, mỗi lần M ngày; chỉ khi chưa quá hạn **và** đầu sách không có DatTruoc trạng thái `DangCho` | `SoLanGiaHanToiDa` = 1, `SoNgayGiaHan` = 7 |
| QD05 | Phí trễ hạn = min(max(0, NgàyTrả − HạnTrả) × đơn giá, GiáBìa) cho mỗi cuốn | `PhiTreHanMoiNgay` = 2000 |
| QD06 | Mất sách: bồi thường 100% giá bìa + phí trễ hạn tính đến ngày báo mất (2 khoản phí riêng) | – |
| QD07 | Hư hỏng: 10%–100% giá bìa, thủ thư nhập phần trăm khi nhận trả | – |
| QD08 | Điều kiện cho mượn: thẻ `HoatDong` và `NgayHetHan >= Today`; không có ChiTietPhieuMuon `QuaHan` hoặc (`DangMuon` và `HanTra < Today`); không có KhoanPhi `ChuaThanhToan`; số cuốn đang mượn < SoCuonToiDa | – |
| QD09 | Mỗi bạn đọc tối đa N DatTruoc đang hoạt động (`DangCho` + `DangGiuSach`); hàng chờ theo `NgayDat`; sách được giữ M ngày | `SoDatTruocToiDa` = 3, `SoNgayGiuDatTruoc` = 3 |
| QD10 | Yêu cầu mượn trực tuyến tự hủy nếu không nhận trong N ngày | `SoNgayNhanYeuCauMuon` = 2 |
| – | Ngày tác vụ nền chạy gần nhất | `NgayChayTacVuNen` = (rỗng) |

Quy tắc bổ sung:
- Chỉ bản sao `SanSang` mới được cho mượn; ngoại lệ: bản sao `DangGiu` cho **chính** bạn đọc đó (theo DatTruoc `DangGiuSach` hoặc YeuCauMuon `ChoNhan`).
- Đặt trước chỉ được khi đầu sách **không còn** bản sao `SanSang`; không được đặt trùng đầu sách đang có DatTruoc hoạt động hoặc đang mượn đầu sách đó.
- Yêu cầu mượn trực tuyến chỉ khi đầu sách còn bản `SanSang`; khi tạo, hệ thống chọn 1 bản `SanSang` → chuyển `DangGiu`. Yêu cầu mượn cũng phải thỏa QD08 (tính cả yêu cầu đang chờ vào số cuốn).
- Nhận trả: nếu sách hư hỏng → bản sao `HuHong`, không chuyển cho người đặt trước. Ngược lại nếu đầu sách có DatTruoc `DangCho` sớm nhất → bản sao `DangGiu`, DatTruoc đó → `DangGiuSach`, `MaBanSaoGiu`, `HanGiu = UtcNow + SoNgayGiuDatTruoc ngày`, tạo ThongBao. Không có → `SanSang`.
- Khi mượn bản sao đang giữ cho DatTruoc/YeuCauMuon của bạn đọc → bản ghi đó chuyển `HoanTat`/`DaNhan`.
- PhieuMuon chuyển `DaTraHet` khi mọi ChiTiet ở trạng thái `DaTra` hoặc `Mat`.
- Xóa: danh mục đang được dùng → 409; DauSach đã từng có bản sao được mượn → xóa mềm (`DaXoa = true`), bị ẩn khỏi tra cứu.
- Khóa thẻ (`BiKhoa`) cần lý do. Cấp thẻ mới cho bạn đọc đã có thẻ → thẻ cũ `DaThayThe`.
- Gia hạn thẻ: `NgayHetHan = max(NgayHetHan, Today) + SoThangHieuLucThe tháng`.

## 3. Enum (giá trị số lưu `tinyint`)

| Enum | Giá trị |
|---|---|
| `TrangThaiBanSao` | 0 SanSang, 1 DangMuon, 2 DangGiu, 3 HuHong, 4 Mat, 5 ThanhLy |
| `TrangThaiThe` | 0 HoatDong, 1 BiKhoa, 2 DaThayThe |
| `LoaiBanDoc` | 0 SinhVien, 1 GiangVien, 2 Khac |
| `GioiTinh` | 0 Nam, 1 Nu, 2 Khac |
| `NguonPhieuMuon` | 0 TaiQuay, 1 TrucTuyen |
| `TrangThaiPhieuMuon` | 0 DangMuon, 1 DaTraHet |
| `TrangThaiChiTietMuon` | 0 DangMuon, 1 QuaHan, 2 DaTra, 3 Mat |
| `TinhTrangKhiTra` | 0 BinhThuong, 1 HuHong |
| `TrangThaiYeuCauMuon` | 0 ChoNhan, 1 DaNhan, 2 DaHuy, 3 HetHan |
| `TrangThaiDatTruoc` | 0 DangCho, 1 DangGiuSach, 2 HoanTat, 3 DaHuy, 4 HetHan |
| `LoaiPhi` | 0 TreHan, 1 HuHong, 2 MatSach |
| `TrangThaiPhi` | 0 ChuaThanhToan, 1 DaThanhToan, 2 Mien |
| `TrangThaiKiemKe` | 0 DangThucHien, 1 DaHoanTat |
| `KetQuaKiemKe` | 0 CoMat, 1 Thieu, 2 HuHong, 3 Thua |

## 4. Cơ sở dữ liệu (22 bảng, SQL Server)

Quy ước: PK `int IDENTITY` (trừ ghi chú khác); tiền `decimal(12,0)`; thời điểm `datetime2` (UTC); ngày `date` (`DateOnly`); mọi FK `ON DELETE NO ACTION` trừ ghi chú. NN = NOT NULL, UQ = unique.

**TacGia**: MaTacGia PK; TenTacGia nvarchar(150) NN; NamSinh smallint; QuocTich nvarchar(100); TieuSu nvarchar(max).

**TheLoai**: MaTheLoai PK; TenTheLoai nvarchar(100) NN UQ; MoTa nvarchar(500).

**NhaXuatBan**: MaNXB PK; TenNXB nvarchar(200) NN UQ; DiaChi nvarchar(300); SoDienThoai varchar(15); Email varchar(100).

**DauSach**: MaDauSach PK; ISBN varchar(17) UQ có lọc (khi NOT NULL); TenSach nvarchar(300) NN; MaTheLoai FK→TheLoai NN; MaNXB FK→NhaXuatBan NULL; NamXuatBan smallint; SoTrang int CHECK>0; NgonNgu nvarchar(50); GiaBia decimal(12,0) NN CHECK>=0; AnhBia varchar(500); MoTa nvarchar(max); NgayTao datetime2 NN; DaXoa bit NN default 0. Index: TenSach.

**DauSach_TacGia**: PK(MaDauSach, MaTacGia); MaDauSach FK→DauSach (cascade); MaTacGia FK→TacGia; ThuTu tinyint NN default 1.

**BanSao**: MaBanSao PK; MaCaBiet varchar(30) NN UQ; MaDauSach FK→DauSach NN; ViTriKe nvarchar(50); TrangThai tinyint NN CHECK 0–5; NgayNhap date NN; GhiChu nvarchar(300); **RowVersion rowversion**. Index (MaDauSach, TrangThai). MaCaBiet sinh tự động dạng `CB` + 6 chữ số.

**NguoiDung** (IdentityUser<int>, đổi tên bảng): MaNguoiDung (Id) PK; TenDangNhap (UserName) nvarchar(256) NN UQ; Email nvarchar(256) NN UQ; MatKhauBam (PasswordHash); HoTen nvarchar(150) NN; SoDienThoai varchar(15); AnhDaiDien varchar(500); SoLanSai (AccessFailedCount); KhoaDen (LockoutEnd); HoatDong bit NN default 1; NgayTao datetime2 NN. (Có thể giữ tên cột Identity gốc và chỉ map tên bảng; nếu đổi tên cột thì dùng `HasColumnName`.)

**VaiTro** (IdentityRole<int>): MaVaiTro PK; TenVaiTro nvarchar(256) UQ — Admin, ThuThu, BanDoc.

**NguoiDung_VaiTro**: PK(MaNguoiDung, MaVaiTro). Các bảng Identity phụ (claims, logins, tokens) giữ mặc định, đặt tên có tiền tố `NguoiDung_`.

**BanDoc**: MaBanDoc PK; MaNguoiDung FK→NguoiDung NULL, UQ có lọc; HoTen nvarchar(150) NN; NgaySinh date; GioiTinh tinyint; LoaiBanDoc tinyint NN; SoGiayTo varchar(20) NN UQ; Email varchar(100); SoDienThoai varchar(15); DiaChi nvarchar(300); NgayTao datetime2 NN.

**TheThuVien**: MaThe PK; SoThe varchar(20) NN UQ (sinh tự động `TV` + năm + 6 chữ số); MaBanDoc FK→BanDoc NN; NgayCap date NN; NgayHetHan date NN CHECK > NgayCap; TrangThai tinyint NN; LyDoKhoa nvarchar(300). UQ có lọc trên MaBanDoc WHERE TrangThai <> 2.

**PhieuMuon**: MaPhieuMuon PK; MaThe FK→TheThuVien NN; MaThuThu FK→NguoiDung NN; NgayMuon datetime2 NN; Nguon tinyint NN; TrangThai tinyint NN; GhiChu nvarchar(300).

**ChiTietPhieuMuon**: MaChiTiet PK; MaPhieuMuon FK→PhieuMuon NN (cascade); MaBanSao FK→BanSao NN; HanTra date NN; NgayTra datetime2 NULL; SoLanGiaHan tinyint NN default 0; TrangThai tinyint NN; TinhTrangKhiTra tinyint NULL; MaThuThuNhan FK→NguoiDung NULL. **UQ có lọc trên MaBanSao WHERE TrangThai IN (0,1)**. Index (TrangThai, HanTra).

**GiaHan**: MaGiaHan PK; MaChiTiet FK→ChiTietPhieuMuon NN; NgayGiaHan datetime2 NN; HanTraCu date NN; HanTraMoi date NN CHECK > HanTraCu; MaNguoiThucHien FK→NguoiDung NN.

**YeuCauMuon**: MaYeuCau PK; MaBanDoc FK→BanDoc NN; MaBanSao FK→BanSao NN; NgayYeuCau datetime2 NN; HanNhan datetime2 NN; TrangThai tinyint NN; MaPhieuMuon FK→PhieuMuon NULL.

**DatTruoc**: MaDatTruoc PK; MaBanDoc FK→BanDoc NN; MaDauSach FK→DauSach NN; NgayDat datetime2 NN; MaBanSaoGiu FK→BanSao NULL; HanGiu datetime2 NULL; TrangThai tinyint NN. Index (MaDauSach, TrangThai, NgayDat).

**KhoanPhi**: MaKhoanPhi PK; MaBanDoc FK→BanDoc NN; MaChiTiet FK→ChiTietPhieuMuon NULL; LoaiPhi tinyint NN; SoTien decimal(12,0) NN CHECK>0; NgayLap datetime2 NN; TrangThai tinyint NN default 0; NgayThanhToan datetime2; MaThuThuThu FK→NguoiDung NULL; GhiChu nvarchar(300).

**CauHinh**: MaKhoa varchar(50) PK; GiaTri nvarchar(100) NN; MoTa nvarchar(300).

**DotKiemKe**: MaDotKiemKe PK; TenDot nvarchar(150) NN; PhamVi nvarchar(200) (lọc theo `ViTriKe` bắt đầu bằng chuỗi này, hoặc rỗng = toàn kho); NgayBatDau datetime2 NN; NgayKetThuc datetime2; TrangThai tinyint NN; MaNguoiTao FK→NguoiDung NN.

**ChiTietKiemKe**: PK(MaDotKiemKe, MaBanSao); MaDotKiemKe FK (cascade); MaBanSao FK; TrangThaiHeThong tinyint NN; KetQua tinyint NULL; ThoiGianQuet datetime2; GhiChu nvarchar(300). Khi tạo đợt: thêm mọi bản sao `SanSang`/`DangGiu` trong phạm vi. Quét mã không có trong danh sách → thêm dòng KetQua `Thua`. Khi hoàn tất: dòng chưa quét → `Thieu`; thủ thư xác nhận → bản `Thieu` chuyển BanSao `Mat`, bản `HuHong` chuyển BanSao `HuHong`.

**ThongBao**: MaThongBao PK; MaNguoiDung FK→NguoiDung NN; TieuDe nvarchar(200) NN; NoiDung nvarchar(1000) NN; DaDoc bit NN default 0; NgayTao datetime2 NN. (Bạn đọc không có tài khoản thì không tạo thông báo.)

**NhatKy**: MaNhatKy bigint PK; MaNguoiDung FK→NguoiDung NULL; HanhDong varchar(50) NN; DoiTuong varchar(50) NN; MaDoiTuong varchar(50); ThoiGian datetime2 NN; ChiTiet nvarchar(max) (JSON).

## 5. API

Tất cả trả `ApiResponse<T>`. "ThuThu+" = policy `ThuThuTroLen`. Danh sách nhận `page`, `pageSize`.

### Auth & cá nhân
| Method | Route | Quyền | Ghi chú |
|---|---|---|---|
| POST | /api/auth/login | Công khai | body `{tenDangNhap, matKhau}` (tên đăng nhập hoặc email) → `{token, expiresAt, user{maNguoiDung, hoTen, email, roles[]}}` |
| POST | /api/auth/register | Công khai | `{tenDangNhap, email, matKhau, hoTen, soGiayTo, loaiBanDoc, soDienThoai?, ngaySinh?}` → tạo NguoiDung(BanDoc) + BanDoc (hoặc liên kết BanDoc cùng SoGiayTo chưa có tài khoản) |
| POST | /api/auth/forgot-password | Công khai | luôn 200 |
| POST | /api/auth/reset-password | Công khai | `{email, token, matKhauMoi}` |
| PUT | /api/auth/change-password | Đăng nhập | `{matKhauCu, matKhauMoi}` |
| GET/PUT | /api/me | Đăng nhập | hồ sơ (kèm thông tin BanDoc + thẻ nếu là bạn đọc) |
| GET | /api/me/loans | BanDoc | chi tiết đang mượn/quá hạn, kèm `coTheGiaHan`, `lyDoKhongGiaHan` |
| GET | /api/me/history | BanDoc | phân trang |
| GET | /api/me/fees | BanDoc | |
| GET | /api/me/notifications | Đăng nhập | phân trang + `soChuaDoc` |
| PUT | /api/me/notifications/{id}/read | Đăng nhập | |
| PUT | /api/me/notifications/read-all | Đăng nhập | |

### Danh mục & tài liệu
| Method | Route | Quyền | Ghi chú |
|---|---|---|---|
| GET | /api/authors, /api/categories, /api/publishers | Công khai | có `keyword`, phân trang; `?all=true` trả toàn bộ cho dropdown |
| POST/PUT/DELETE | /api/authors[/{id}], /api/categories[/{id}], /api/publishers[/{id}] | ThuThu+ | DELETE khi đang dùng → 409 |
| GET | /api/books | Công khai | `keyword` (tên, ISBN, tên tác giả), `authorId`, `categoryId`, `publisherId`, `year`, `available` (bool), `sort` (`newest`, `title`, `popular`); trả `soBanSanSang`, `tongSoBan` |
| GET | /api/books/{id} | Công khai | chi tiết + tác giả + số bản sẵn sàng + `soNguoiDangCho` |
| GET | /api/books/top | Công khai | top mượn nhiều 30 ngày (trang chủ) |
| POST | /api/books | ThuThu+ | `{isbn?, tenSach, maTheLoai, maNXB?, namXuatBan?, soTrang?, ngonNgu?, giaBia, moTa?, maTacGias[]}`, ISBN trùng → 409 |
| PUT | /api/books/{id} | ThuThu+ | |
| DELETE | /api/books/{id} | ThuThu+ | xóa cứng nếu chưa từng mượn, ngược lại xóa mềm |
| POST | /api/books/{id}/cover | ThuThu+ | multipart `file` |
| GET | /api/books/{id}/copies | ThuThu+ | |
| POST | /api/books/{id}/copies | ThuThu+ | `{soLuong (1–50), viTriKe?, ngayNhap?}` sinh MaCaBiet |
| PUT | /api/copies/{id} | ThuThu+ | `{viTriKe, ghiChu, trangThai}` — chỉ cho đổi giữa SanSang/HuHong/ThanhLy/Mat khi bản sao không đang mượn/giữ |
| GET | /api/copies/by-code/{maCaBiet} | ThuThu+ | |

### Bạn đọc & thẻ
| Method | Route | Quyền | Ghi chú |
|---|---|---|---|
| GET | /api/readers | ThuThu+ | `keyword` (tên, SoGiayTo, SoThe), `loaiBanDoc` |
| GET | /api/readers/{id} | ThuThu+ | hồ sơ + thẻ hiện tại + đang mượn + phí chưa trả |
| POST/PUT | /api/readers[/{id}] | ThuThu+ | |
| POST | /api/readers/{id}/cards | ThuThu+ | cấp thẻ mới |
| PUT | /api/cards/{id}/renew | ThuThu+ | |
| PUT | /api/cards/{id}/lock | ThuThu+ | `{lyDo}` |
| PUT | /api/cards/{id}/unlock | ThuThu+ | |

### Mượn – trả – đặt trước – phí
| Method | Route | Quyền | Ghi chú |
|---|---|---|---|
| GET | /api/loans/eligibility/{soThe} | ThuThu+ | `{eligible, reasons[], banDoc, the, soCuonDangMuon, soCuonConDuocMuon, banSaoDangGiu[]}` |
| POST | /api/loans | ThuThu+ | `{soThe, maCaBiet[], ghiChu?}` → 201 PhieuMuonDto |
| GET | /api/loans | ThuThu+ | `trangThai`, `maBanDoc`, `from`, `to`, `quaHan` |
| GET | /api/loans/{id} | ThuThu+ | |
| GET | /api/loans/return-preview/{maCaBiet} | ThuThu+ | thông tin cuốn, bạn đọc, hạn trả, số ngày trễ, phí dự kiến |
| POST | /api/loans/return | ThuThu+ | `{maCaBiet, tinhTrang, phanTramBoiThuong?}` → `{soNgayTre, phiTreHan, phiHuHong, chuyenChoDatTruoc}` |
| POST | /api/loan-items/{id}/renew | BanDoc (của mình), ThuThu+ | → `{hanTraMoi}` |
| POST | /api/loan-items/{id}/report-lost | ThuThu+ | tạo phí MatSach + TreHan (nếu có), ChiTiet `Mat`, BanSao `Mat` |
| POST | /api/borrow-requests | BanDoc | `{maDauSach}` |
| GET | /api/borrow-requests | ThuThu+ | `trangThai` |
| GET | /api/borrow-requests/me | BanDoc | |
| POST | /api/borrow-requests/{id}/fulfill | ThuThu+ | lập phiếu (Nguon TrucTuyen) |
| DELETE | /api/borrow-requests/{id} | BanDoc (của mình), ThuThu+ | → DaHuy, bản sao trả về/chuyển người đặt trước |
| POST | /api/reservations | BanDoc | `{maDauSach}` → `{datTruoc, viTri}` |
| GET | /api/reservations/me | BanDoc | kèm vị trí hàng chờ |
| GET | /api/reservations | ThuThu+ | `trangThai`, `maDauSach` |
| DELETE | /api/reservations/{id} | BanDoc (của mình), ThuThu+ | nếu đang giữ sách → xử lý như trả về (chuyển người kế tiếp) |
| GET | /api/fees | ThuThu+ | `trangThai`, `maBanDoc`, `loaiPhi` |
| PUT | /api/fees/{id}/pay | ThuThu+ | |
| PUT | /api/fees/{id}/waive | Admin | `{lyDo}` bắt buộc |

### Kiểm kê, thống kê, quản trị
| Method | Route | Quyền | Ghi chú |
|---|---|---|---|
| GET/POST | /api/inventories | ThuThu+ | POST `{tenDot, phamVi?}` |
| GET | /api/inventories/{id} | ThuThu+ | tiến độ + danh sách chi tiết |
| POST | /api/inventories/{id}/scan | ThuThu+ | `{maCaBiet, ketQua?(CoMat/HuHong), ghiChu?}` |
| POST | /api/inventories/{id}/complete | ThuThu+ | `{apDungThayDoi: bool}` |
| GET | /api/reports/loans | ThuThu+ | `from`, `to`, `groupBy` (day/month) → [{ky, soLuot}] |
| GET | /api/reports/top-books | ThuThu+ | `from`, `to`, `top` |
| GET | /api/reports/overdue | ThuThu+ | |
| GET | /api/reports/fees | ThuThu+ | `from`, `to` → tổng đã thu/chưa thu/miễn theo loại |
| GET | /api/reports/export | ThuThu+ | `type` (loans/top-books/overdue/fees), `from`, `to` → file .xlsx |
| GET | /api/dashboard | ThuThu+ | tổng đầu sách, bản sao, bạn đọc, phiếu đang mượn, quá hạn, phí chưa thu; lượt mượn 30 ngày |
| GET/POST | /api/users | Admin | POST tạo tài khoản ThuThu `{tenDangNhap, email, hoTen, matKhau}` |
| PUT | /api/users/{id}/roles | Admin | `{roles[]}`; không được tự bỏ quyền Admin của chính mình |
| PUT | /api/users/{id}/lock, /unlock | Admin | không tự khóa chính mình |
| PUT | /api/users/{id}/reset-password | Admin | `{matKhauMoi}` |
| GET/PUT | /api/settings | Admin | đọc/ghi QD01–QD10 (validate số dương) |

Mã HTTP: 200, 201, 204, 400 (validation/nghiệp vụ), 401, 403, 404, 409, 500.

## 6. Màn hình (31)

**Public** (`PublicLayout`): `/` trang chủ (tìm kiếm, sách mới, mượn nhiều); `/books` tra cứu + lọc + sắp xếp + phân trang; `/books/:id` chi tiết (nút Đăng ký mượn khi còn sách / Đặt trước khi hết, chỉ hiện với BanDoc; khách bấm → /login); `/login`; `/register`; `/forgot-password`; `/reset-password`.

**Bạn đọc** (`AccountLayout`, role BanDoc): `/account` hồ sơ + thẻ + đổi mật khẩu; `/account/loans` (tô đỏ quá hạn, cam còn ≤ 2 ngày, nút Gia hạn); `/account/history`; `/account/reservations`; `/account/requests`; `/account/fees`; `/account/notifications` (chuông trên header hiện số chưa đọc).

**Quản trị** (`AdminLayout`, ThuThu+): `/admin` dashboard (thẻ số liệu + biểu đồ cột lượt mượn 30 ngày); `/admin/circulation/borrow` quầy mượn; `/admin/circulation/return` quầy trả (+ Báo mất); `/admin/loans`; `/admin/borrow-requests`; `/admin/reservations`; `/admin/books`, `/admin/books/new`, `/admin/books/:id` (tab Thông tin, tab Bản sao); `/admin/catalog` (3 tab); `/admin/readers`, `/admin/readers/:id`; `/admin/fees`; `/admin/inventories`, `/admin/inventories/:id`; `/admin/reports`; chỉ Admin: `/admin/users`, `/admin/settings`.

Quầy mượn: nhập số thẻ → hiện thẻ bạn đọc + điều kiện (đỏ nếu không đủ, kèm lý do) + bản sao đang giữ cho họ → ô nhập mã cá biệt (autofocus, Enter để thêm) → danh sách cuốn + hạn trả dự kiến → nút Lập phiếu → modal phiếu có nút In.
Quầy trả: ô nhập mã (autofocus) → preview (bạn đọc, hạn trả, số ngày trễ, phí dự kiến) → chọn tình trạng (+ % bồi thường nếu hư hỏng) → Xác nhận → thông báo kết quả, ô nhập sẵn sàng cho cuốn tiếp theo.

## 7. Unit test bắt buộc

- `FeeService.TinhPhiTreHan`: đúng hạn = 0; trễ 1 ngày = 2.000; trễ 6 ngày = 12.000; vượt giá bìa → bằng giá bìa; đọc đơn giá từ QuyDinh.
- `LoanService.CheckEligibility`: từng lý do QD08 (thẻ hết hạn, thẻ bị khóa, có sách quá hạn, nợ phí, đủ 5 cuốn) + trường hợp hợp lệ.
- `LoanService.CreateLoan`: thành công (HanTra = Today + 14, BanSao DangMuon, NhatKy); bản sao không SanSang; bản sao DangGiu cho người khác; bản sao DangGiu cho chính họ (thành công, DatTruoc → HoanTat); vượt số cuốn.
- `LoanService.Return`: không người chờ → SanSang; có người chờ → DangGiu + DatTruoc DangGiuSach + ThongBao; hư hỏng → KhoanPhi HuHong + BanSao HuHong; trả trễ → KhoanPhi TreHan; cuốn cuối → PhieuMuon DaTraHet.
- `LoanService.Renew`: thành công (+7 ngày, GiaHan, SoLanGiaHan+1); quá hạn; hết lượt; có DatTruoc DangCho; không phải sách của mình → 403.
- `ReservationService`: còn bản SanSang → lỗi; vượt 3 → lỗi; trùng đầu sách → lỗi; vị trí hàng chờ đúng thứ tự NgayDat; hết hạn giữ → chuyển người kế tiếp; hàng chờ trống → SanSang.
- `DailyJobService`: đánh dấu quá hạn; chạy 2 lần cùng ngày không tạo thông báo trùng.

## 8. Dữ liệu mẫu (Development, chỉ seed khi bảng trống)

- Roles: Admin, ThuThu, BanDoc. Tài khoản: `admin`/`Admin@123` (Admin), `thuthu`/`ThuThu@123` (ThuThu), `bandoc1`…`bandoc6`/`BanDoc@123` (BanDoc, có BanDoc + thẻ; `bandoc5` thẻ hết hạn, `bandoc6` thẻ bị khóa, `bandoc4` có 1 cuốn quá hạn).
- 30 bạn đọc không tài khoản, có thẻ.
- 12 thể loại, 40 tác giả, 10 NXB, 150 đầu sách (tên sách/giáo trình có thật thuộc CNTT, kinh tế, văn học; giá bìa 50.000–300.000 đ), mỗi đầu 1–5 bản sao; vài đầu chỉ 1 bản và đang được mượn để demo đặt trước.
- ~80 phiếu mượn rải trong 90 ngày gần nhất (tính lùi từ `IClock.Today`): trả đúng hạn, trả trễ có phí (một số đã thu), đang mượn, đang quá hạn.
- Vài DatTruoc, YeuCauMuon, KhoanPhi ở đủ trạng thái; CauHinh 9 tham số mặc định.
- Dữ liệu danh mục/đầu sách để trong `Infrastructure/Persistence/Seed/data/*.json`.
