import type { PagedResult, PagingParams } from '../types/api';
import type { BorrowRequestParams, YeuCauMuon } from '../types/circulation';
import type { PhieuMuon } from '../types/loans';
import { http } from './http';

export const borrowRequestsApi = {
  create: (maDauSach: number) => http.post<YeuCauMuon>('/borrow-requests', { maDauSach }),
  listMine: (params: PagingParams) => http.get<PagedResult<YeuCauMuon>>('/borrow-requests/me', { params }),
  list: (params: BorrowRequestParams) => http.get<PagedResult<YeuCauMuon>>('/borrow-requests', { params }),
  fulfill: (id: number) => http.post<PhieuMuon>(`/borrow-requests/${id}/fulfill`),
  cancel: (id: number) => http.delete<void>(`/borrow-requests/${id}`),
};
