import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { meApi } from '../api/meApi';
import type { PagingParams } from '../types/api';

const BELL_REFRESH_MS = 60_000;

export const useProfile = () => useQuery({ queryKey: ['me', 'profile'], queryFn: meApi.profile });

export const useMyLoans = () => useQuery({ queryKey: ['me', 'loans'], queryFn: meApi.loans });

export const useMyHistory = (params: PagingParams) =>
  useQuery({
    queryKey: ['me', 'history', params],
    queryFn: () => meApi.history(params),
    placeholderData: keepPreviousData,
  });

export const useMyFees = (params: PagingParams) =>
  useQuery({ queryKey: ['me', 'fees', params], queryFn: () => meApi.fees(params) });

export const useMyNotifications = (params: PagingParams) =>
  useQuery({
    queryKey: ['me', 'notifications', 'list', params],
    queryFn: () => meApi.notifications(params),
    placeholderData: keepPreviousData,
  });

/** Số thông báo chưa đọc cho chuông trên header. */
export const useUnreadNotifications = (enabled: boolean) =>
  useQuery({
    queryKey: ['me', 'notifications', 'unread'],
    queryFn: () => meApi.notifications({ page: 1, pageSize: 1 }),
    select: (data) => data.soChuaDoc,
    enabled,
    refetchInterval: BELL_REFRESH_MS,
  });
