import type { PagedResult, PagingParams } from '../types/api';
import type {
  DotKiemKe,
  DotKiemKeChiTiet,
  HoanTatKiemKeRequest,
  KetQuaHoanTatKiemKe,
  KetQuaQuetKiemKe,
  QuetKiemKeRequest,
  TaoDotKiemKeRequest,
} from '../types/management';
import { http } from './http';

export const inventoryApi = {
  list: (params: PagingParams) => http.get<PagedResult<DotKiemKe>>('/inventories', { params }),
  create: (body: TaoDotKiemKeRequest) => http.post<DotKiemKe>('/inventories', body),
  get: (id: number, params: PagingParams) => http.get<DotKiemKeChiTiet>(`/inventories/${id}`, { params }),
  scan: (id: number, body: QuetKiemKeRequest) => http.post<KetQuaQuetKiemKe>(`/inventories/${id}/scan`, body),
  complete: (id: number, body: HoanTatKiemKeRequest) =>
    http.post<KetQuaHoanTatKiemKe>(`/inventories/${id}/complete`, body),
};
