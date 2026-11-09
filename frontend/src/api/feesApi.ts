import type { PagedResult } from '../types/api';
import type { FeeParams, KhoanPhi } from '../types/circulation';
import { http } from './http';

export const feesApi = {
  list: (params: FeeParams) => http.get<PagedResult<KhoanPhi>>('/fees', { params }),
  pay: (id: number) => http.put<KhoanPhi>(`/fees/${id}/pay`),
  waive: (id: number, lyDo: string) => http.put<KhoanPhi>(`/fees/${id}/waive`, { lyDo }),
};
