import type {
  LoaiBanDoc,
  NguonPhieuMuon,
  TinhTrangKhiTra,
  TrangThaiChiTietMuon,
  TrangThaiPhieuMuon,
} from '../utils/enums';
import type { PagingParams } from './api';
import type { TheThuVien } from './readers';

export interface LoanParams extends PagingParams {
  trangThai?: TrangThaiPhieuMuon;
  maBanDoc?: number;
  from?: string;
  to?: string;
  quaHan?: boolean;
}

export interface ChiTietMuon {
  maChiTiet: number;
  maBanSao: number;
  maCaBiet: string;
  maDauSach: number;
  tenSach: string;
  hanTra: string;
  ngayTra: string | null;
  soLanGiaHan: number;
  trangThai: TrangThaiChiTietMuon;
  tinhTrangKhiTra: TinhTrangKhiTra | null;
}

export interface PhieuMuon {
  maPhieuMuon: number;
  maThe: number;
  soThe: string;
  maBanDoc: number;
  hoTenBanDoc: string;
  maThuThu: number;
  tenThuThu: string;
  ngayMuon: string;
  nguon: NguonPhieuMuon;
  trangThai: TrangThaiPhieuMuon;
  ghiChu: string | null;
  chiTiets: ChiTietMuon[];
}

export interface SachDangMuon {
  maChiTiet: number;
  maPhieuMuon: number;
  maCaBiet: string;
  maDauSach: number;
  tenSach: string;
  anhBia: string | null;
  ngayMuon: string;
  hanTra: string;
  soLanGiaHan: number;
  trangThai: TrangThaiChiTietMuon;
  soNgayTre: number;
  coTheGiaHan: boolean;
  lyDoKhongGiaHan: string | null;
}

export interface LichSuMuon {
  maChiTiet: number;
  maPhieuMuon: number;
  maCaBiet: string;
  maDauSach: number;
  tenSach: string;
  anhBia: string | null;
  ngayMuon: string;
  hanTra: string;
  ngayTra: string | null;
  soLanGiaHan: number;
  trangThai: TrangThaiChiTietMuon;
  tinhTrangKhiTra: TinhTrangKhiTra | null;
}

export interface BanDocTomTat {
  maBanDoc: number;
  hoTen: string;
  loaiBanDoc: LoaiBanDoc;
  soGiayTo: string;
}

export interface BanSaoDangGiu {
  maBanSao: number;
  maCaBiet: string;
  maDauSach: number;
  tenSach: string;
  hanGiu: string | null;
}

export interface Eligibility {
  eligible: boolean;
  reasons: string[];
  banDoc: BanDocTomTat;
  the: TheThuVien;
  soCuonDangMuon: number;
  soCuonConDuocMuon: number;
  banSaoDangGiu: BanSaoDangGiu[];
  /** Hạn trả nếu lập phiếu hôm nay (QD03). */
  hanTraDuKien: string;
}

export interface TaoPhieuMuonRequest {
  soThe: string;
  maCaBiet: string[];
  ghiChu?: string | null;
}

export interface TraSachRequest {
  maCaBiet: string;
  tinhTrang: TinhTrangKhiTra;
  phanTramBoiThuong?: number | null;
}

export interface ReturnPreview {
  maChiTiet: number;
  maPhieuMuon: number;
  maCaBiet: string;
  maDauSach: number;
  tenSach: string;
  giaBia: number;
  banDoc: BanDocTomTat;
  soThe: string;
  ngayMuon: string;
  hanTra: string;
  soNgayTre: number;
  phiTreHanDuKien: number;
}

export interface KetQuaTraSach {
  maChiTiet: number;
  maCaBiet: string;
  tenSach: string;
  soNgayTre: number;
  phiTreHan: number;
  phiHuHong: number;
  chuyenChoDatTruoc: boolean;
  phieuDaTraHet: boolean;
}

export interface KetQuaGiaHan {
  maChiTiet: number;
  hanTraMoi: string;
  soLanGiaHan: number;
}

export interface KetQuaBaoMat {
  maChiTiet: number;
  maCaBiet: string;
  tenSach: string;
  soNgayTre: number;
  phiMatSach: number;
  phiTreHan: number;
  tongPhi: number;
}
