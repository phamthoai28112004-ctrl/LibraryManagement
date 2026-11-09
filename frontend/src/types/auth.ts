import type { GioiTinh, LoaiBanDoc, TrangThaiThe } from '../utils/enums';

export interface LoginRequest {
  tenDangNhap: string;
  matKhau: string;
}

export interface RegisterRequest {
  tenDangNhap: string;
  email: string;
  matKhau: string;
  hoTen: string;
  soGiayTo: string;
  loaiBanDoc: LoaiBanDoc;
  soDienThoai?: string;
  ngaySinh?: string;
}

export interface ForgotPasswordRequest {
  email: string;
}

export interface ResetPasswordRequest {
  email: string;
  token: string;
  matKhauMoi: string;
}

export interface ChangePasswordRequest {
  matKhauCu: string;
  matKhauMoi: string;
}

export interface UserInfo {
  maNguoiDung: number;
  hoTen: string;
  email: string;
  roles: string[];
}

export interface LoginResponse {
  token: string;
  expiresAt: string;
  user: UserInfo;
}

export interface UpdateProfileRequest {
  hoTen: string;
  soDienThoai?: string | null;
  ngaySinh?: string | null;
  gioiTinh?: GioiTinh | null;
  diaChi?: string | null;
}

export interface BanDocInfo {
  maBanDoc: number;
  hoTen: string;
  ngaySinh: string | null;
  gioiTinh: GioiTinh | null;
  loaiBanDoc: LoaiBanDoc;
  soGiayTo: string;
  diaChi: string | null;
}

export interface TheInfo {
  maThe: number;
  soThe: string;
  ngayCap: string;
  ngayHetHan: string;
  trangThai: TrangThaiThe;
  lyDoKhoa: string | null;
}

export interface Profile {
  maNguoiDung: number;
  tenDangNhap: string;
  hoTen: string;
  email: string;
  soDienThoai: string | null;
  anhDaiDien: string | null;
  roles: string[];
  banDoc: BanDocInfo | null;
  the: TheInfo | null;
}
