// Enum khớp SPEC mục 3: API trả dạng số, nhãn tiếng Việt và màu Tag khai báo tại đây.

export interface EnumMeta {
  label: string;
  color: string;
}

type EnumMetaMap<V extends number> = Record<V, EnumMeta>;
type ValueOf<T> = T[keyof T];

/** Danh sách lựa chọn cho Select/Radio, theo thứ tự giá trị tăng dần. */
export function enumOptions<V extends number>(map: EnumMetaMap<V>, only?: readonly V[]) {
  const entries = Object.entries(map) as [string, EnumMeta][];
  const options = entries.map(([value, meta]) => ({ value: Number(value) as V, label: meta.label }));
  return only ? options.filter((o) => only.includes(o.value)) : options;
}

export const TrangThaiBanSao = { SanSang: 0, DangMuon: 1, DangGiu: 2, HuHong: 3, Mat: 4, ThanhLy: 5 } as const;
export type TrangThaiBanSao = ValueOf<typeof TrangThaiBanSao>;
export const trangThaiBanSaoMeta: EnumMetaMap<TrangThaiBanSao> = {
  0: { label: 'Sẵn sàng', color: 'green' },
  1: { label: 'Đang mượn', color: 'blue' },
  2: { label: 'Đang giữ', color: 'gold' },
  3: { label: 'Hư hỏng', color: 'orange' },
  4: { label: 'Mất', color: 'red' },
  5: { label: 'Thanh lý', color: 'default' },
};

export const TrangThaiThe = { HoatDong: 0, BiKhoa: 1, DaThayThe: 2 } as const;
export type TrangThaiThe = ValueOf<typeof TrangThaiThe>;
export const trangThaiTheMeta: EnumMetaMap<TrangThaiThe> = {
  0: { label: 'Hoạt động', color: 'green' },
  1: { label: 'Bị khóa', color: 'red' },
  2: { label: 'Đã thay thế', color: 'default' },
};

export const LoaiBanDoc = { SinhVien: 0, GiangVien: 1, Khac: 2 } as const;
export type LoaiBanDoc = ValueOf<typeof LoaiBanDoc>;
export const loaiBanDocMeta: EnumMetaMap<LoaiBanDoc> = {
  0: { label: 'Sinh viên', color: 'blue' },
  1: { label: 'Giảng viên', color: 'purple' },
  2: { label: 'Khác', color: 'default' },
};

export const GioiTinh = { Nam: 0, Nu: 1, Khac: 2 } as const;
export type GioiTinh = ValueOf<typeof GioiTinh>;
export const gioiTinhMeta: EnumMetaMap<GioiTinh> = {
  0: { label: 'Nam', color: 'blue' },
  1: { label: 'Nữ', color: 'magenta' },
  2: { label: 'Khác', color: 'default' },
};

export const NguonPhieuMuon = { TaiQuay: 0, TrucTuyen: 1 } as const;
export type NguonPhieuMuon = ValueOf<typeof NguonPhieuMuon>;
export const nguonPhieuMuonMeta: EnumMetaMap<NguonPhieuMuon> = {
  0: { label: 'Tại quầy', color: 'default' },
  1: { label: 'Trực tuyến', color: 'cyan' },
};

export const TrangThaiPhieuMuon = { DangMuon: 0, DaTraHet: 1 } as const;
export type TrangThaiPhieuMuon = ValueOf<typeof TrangThaiPhieuMuon>;
export const trangThaiPhieuMuonMeta: EnumMetaMap<TrangThaiPhieuMuon> = {
  0: { label: 'Đang mượn', color: 'blue' },
  1: { label: 'Đã trả hết', color: 'green' },
};

export const TrangThaiChiTietMuon = { DangMuon: 0, QuaHan: 1, DaTra: 2, Mat: 3 } as const;
export type TrangThaiChiTietMuon = ValueOf<typeof TrangThaiChiTietMuon>;
export const trangThaiChiTietMuonMeta: EnumMetaMap<TrangThaiChiTietMuon> = {
  0: { label: 'Đang mượn', color: 'blue' },
  1: { label: 'Quá hạn', color: 'red' },
  2: { label: 'Đã trả', color: 'green' },
  3: { label: 'Mất', color: 'volcano' },
};

export const TinhTrangKhiTra = { BinhThuong: 0, HuHong: 1 } as const;
export type TinhTrangKhiTra = ValueOf<typeof TinhTrangKhiTra>;
export const tinhTrangKhiTraMeta: EnumMetaMap<TinhTrangKhiTra> = {
  0: { label: 'Bình thường', color: 'green' },
  1: { label: 'Hư hỏng', color: 'orange' },
};

export const TrangThaiYeuCauMuon = { ChoNhan: 0, DaNhan: 1, DaHuy: 2, HetHan: 3 } as const;
export type TrangThaiYeuCauMuon = ValueOf<typeof TrangThaiYeuCauMuon>;
export const trangThaiYeuCauMuonMeta: EnumMetaMap<TrangThaiYeuCauMuon> = {
  0: { label: 'Chờ nhận', color: 'gold' },
  1: { label: 'Đã nhận', color: 'green' },
  2: { label: 'Đã hủy', color: 'default' },
  3: { label: 'Hết hạn', color: 'red' },
};

export const TrangThaiDatTruoc = { DangCho: 0, DangGiuSach: 1, HoanTat: 2, DaHuy: 3, HetHan: 4 } as const;
export type TrangThaiDatTruoc = ValueOf<typeof TrangThaiDatTruoc>;
export const trangThaiDatTruocMeta: EnumMetaMap<TrangThaiDatTruoc> = {
  0: { label: 'Đang chờ', color: 'blue' },
  1: { label: 'Đang giữ sách', color: 'gold' },
  2: { label: 'Hoàn tất', color: 'green' },
  3: { label: 'Đã hủy', color: 'default' },
  4: { label: 'Hết hạn', color: 'red' },
};

export const LoaiPhi = { TreHan: 0, HuHong: 1, MatSach: 2 } as const;
export type LoaiPhi = ValueOf<typeof LoaiPhi>;
export const loaiPhiMeta: EnumMetaMap<LoaiPhi> = {
  0: { label: 'Trễ hạn', color: 'orange' },
  1: { label: 'Hư hỏng', color: 'gold' },
  2: { label: 'Mất sách', color: 'red' },
};

export const TrangThaiPhi = { ChuaThanhToan: 0, DaThanhToan: 1, Mien: 2 } as const;
export type TrangThaiPhi = ValueOf<typeof TrangThaiPhi>;
export const trangThaiPhiMeta: EnumMetaMap<TrangThaiPhi> = {
  0: { label: 'Chưa thanh toán', color: 'red' },
  1: { label: 'Đã thanh toán', color: 'green' },
  2: { label: 'Miễn', color: 'default' },
};

export const TrangThaiKiemKe = { DangThucHien: 0, DaHoanTat: 1 } as const;
export type TrangThaiKiemKe = ValueOf<typeof TrangThaiKiemKe>;
export const trangThaiKiemKeMeta: EnumMetaMap<TrangThaiKiemKe> = {
  0: { label: 'Đang thực hiện', color: 'blue' },
  1: { label: 'Đã hoàn tất', color: 'green' },
};

export const KetQuaKiemKe = { CoMat: 0, Thieu: 1, HuHong: 2, Thua: 3 } as const;
export type KetQuaKiemKe = ValueOf<typeof KetQuaKiemKe>;
export const ketQuaKiemKeMeta: EnumMetaMap<KetQuaKiemKe> = {
  0: { label: 'Có mặt', color: 'green' },
  1: { label: 'Thiếu', color: 'red' },
  2: { label: 'Hư hỏng', color: 'orange' },
  3: { label: 'Thừa', color: 'purple' },
};

export const Role = { Admin: 'Admin', ThuThu: 'ThuThu', BanDoc: 'BanDoc' } as const;
export type Role = ValueOf<typeof Role>;
export const roleMeta: Record<Role, EnumMeta> = {
  Admin: { label: 'Quản trị viên', color: 'volcano' },
  ThuThu: { label: 'Thủ thư', color: 'geekblue' },
  BanDoc: { label: 'Bạn đọc', color: 'green' },
};
