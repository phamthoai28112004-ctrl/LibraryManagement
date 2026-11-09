import type { PagingParams } from './api';

export interface CatalogParams extends PagingParams {
  keyword?: string;
  all?: boolean;
}

export interface TacGia {
  maTacGia: number;
  tenTacGia: string;
  namSinh: number | null;
  quocTich: string | null;
  tieuSu: string | null;
  soDauSach: number;
}

export interface LuuTacGiaRequest {
  tenTacGia: string;
  namSinh?: number | null;
  quocTich?: string | null;
  tieuSu?: string | null;
}

export interface TheLoai {
  maTheLoai: number;
  tenTheLoai: string;
  moTa: string | null;
  soDauSach: number;
}

export interface LuuTheLoaiRequest {
  tenTheLoai: string;
  moTa?: string | null;
}

export interface NhaXuatBan {
  maNXB: number;
  tenNXB: string;
  diaChi: string | null;
  soDienThoai: string | null;
  email: string | null;
  soDauSach: number;
}

export interface LuuNhaXuatBanRequest {
  tenNXB: string;
  diaChi?: string | null;
  soDienThoai?: string | null;
  email?: string | null;
}
