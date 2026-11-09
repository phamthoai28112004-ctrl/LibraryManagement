import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { settingsApi, usersApi } from '../api/adminApi';
import { inventoryApi } from '../api/inventoryApi';
import { readersApi } from '../api/readersApi';
import { reportsApi } from '../api/reportsApi';
import type { PagingParams } from '../types/api';
import type { ReportGroupBy, ReportRangeParams, UserParams } from '../types/management';
import type { ReaderParams } from '../types/readers';

// ---- Bạn đọc ----
export const useReaderList = (params: ReaderParams) =>
  useQuery({
    queryKey: ['readers', 'list', params],
    queryFn: () => readersApi.list(params),
    placeholderData: keepPreviousData,
  });

export const useReader = (id: number | undefined) =>
  useQuery({
    queryKey: ['readers', 'detail', id],
    queryFn: () => readersApi.get(id as number),
    enabled: id !== undefined,
  });

// ---- Kiểm kê ----
export const useInventoryList = (params: PagingParams) =>
  useQuery({
    queryKey: ['inventories', 'list', params],
    queryFn: () => inventoryApi.list(params),
    placeholderData: keepPreviousData,
  });

export const useInventory = (id: number | undefined, params: PagingParams) =>
  useQuery({
    queryKey: ['inventories', 'detail', id, params],
    queryFn: () => inventoryApi.get(id as number, params),
    enabled: id !== undefined,
    placeholderData: keepPreviousData,
  });

// ---- Thống kê ----
export const useDashboard = () => useQuery({ queryKey: ['dashboard'], queryFn: reportsApi.dashboard });

export const useLoanReport = (params: ReportRangeParams & { groupBy: ReportGroupBy }) =>
  useQuery({
    queryKey: ['reports', 'loans', params],
    queryFn: () => reportsApi.loans(params),
    placeholderData: keepPreviousData,
  });

export const useTopBooksReport = (params: ReportRangeParams & { top: number }) =>
  useQuery({
    queryKey: ['reports', 'top-books', params],
    queryFn: () => reportsApi.topBooks(params),
    placeholderData: keepPreviousData,
  });

export const useOverdueReport = (params: PagingParams) =>
  useQuery({
    queryKey: ['reports', 'overdue', params],
    queryFn: () => reportsApi.overdue(params),
    placeholderData: keepPreviousData,
  });

export const useFeeReport = (params: ReportRangeParams) =>
  useQuery({
    queryKey: ['reports', 'fees', params],
    queryFn: () => reportsApi.fees(params),
    placeholderData: keepPreviousData,
  });

// ---- Quản trị ----
export const useUserList = (params: UserParams) =>
  useQuery({
    queryKey: ['users', 'list', params],
    queryFn: () => usersApi.list(params),
    placeholderData: keepPreviousData,
  });

export const useSettings = () => useQuery({ queryKey: ['settings'], queryFn: settingsApi.get });
