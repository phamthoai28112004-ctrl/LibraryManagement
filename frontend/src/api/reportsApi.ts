import type { PagedResult, PagingParams } from '../types/api';
import type {
  BaoCaoPhi,
  BaoCaoQuaHan,
  BaoCaoSachMuonNhieu,
  Dashboard,
  LuotMuonTheoKy,
  ReportExportType,
  ReportGroupBy,
  ReportRangeParams,
} from '../types/management';
import { http } from './http';

export const reportsApi = {
  dashboard: () => http.get<Dashboard>('/dashboard'),
  loans: (params: ReportRangeParams & { groupBy: ReportGroupBy }) =>
    http.get<LuotMuonTheoKy[]>('/reports/loans', { params }),
  topBooks: (params: ReportRangeParams & { top: number }) =>
    http.get<BaoCaoSachMuonNhieu[]>('/reports/top-books', { params }),
  overdue: (params: PagingParams) => http.get<PagedResult<BaoCaoQuaHan>>('/reports/overdue', { params }),
  fees: (params: ReportRangeParams) => http.get<BaoCaoPhi>('/reports/fees', { params }),
  exportExcel: (params: ReportRangeParams & { type: ReportExportType; groupBy?: ReportGroupBy; top?: number }) =>
    http.download('/reports/export', { params }),
};
