import type { PagedResult } from '../types/api';
import type {
  Eligibility,
  KetQuaBaoMat,
  KetQuaGiaHan,
  KetQuaTraSach,
  LoanParams,
  PhieuMuon,
  ReturnPreview,
  TaoPhieuMuonRequest,
  TraSachRequest,
} from '../types/loans';
import { http } from './http';

export const loansApi = {
  eligibility: (soThe: string) => http.get<Eligibility>(`/loans/eligibility/${encodeURIComponent(soThe)}`),
  create: (body: TaoPhieuMuonRequest) => http.post<PhieuMuon>('/loans', body),
  list: (params: LoanParams) => http.get<PagedResult<PhieuMuon>>('/loans', { params }),
  get: (id: number) => http.get<PhieuMuon>(`/loans/${id}`),
  returnPreview: (maCaBiet: string) =>
    http.get<ReturnPreview>(`/loans/return-preview/${encodeURIComponent(maCaBiet)}`),
  returnBook: (body: TraSachRequest) => http.post<KetQuaTraSach>('/loans/return', body),
  renewItem: (maChiTiet: number) => http.post<KetQuaGiaHan>(`/loan-items/${maChiTiet}/renew`),
  reportLost: (maChiTiet: number) => http.post<KetQuaBaoMat>(`/loan-items/${maChiTiet}/report-lost`),
};
