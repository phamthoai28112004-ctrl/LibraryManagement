import { keepPreviousData, useQuery, type QueryKey } from '@tanstack/react-query';
import { borrowRequestsApi } from '../api/borrowRequestsApi';
import { reservationsApi } from '../api/reservationsApi';
import type { PagingParams } from '../types/api';
import type { BorrowRequestParams, ReservationParams } from '../types/circulation';

/** Mọi màn hình bị ảnh hưởng khi trạng thái mượn/trả/đặt trước thay đổi. */
export const CIRCULATION_KEYS: QueryKey[] = [
  ['me'],
  ['books'],
  ['loans'],
  ['borrow-requests'],
  ['reservations'],
  ['fees'],
  ['readers'],
  ['dashboard'],
  ['reports'],
];

export const useMyReservations = (params: PagingParams) =>
  useQuery({
    queryKey: ['reservations', 'me', params],
    queryFn: () => reservationsApi.listMine(params),
    placeholderData: keepPreviousData,
  });

export const useReservations = (params: ReservationParams) =>
  useQuery({
    queryKey: ['reservations', 'list', params],
    queryFn: () => reservationsApi.list(params),
    placeholderData: keepPreviousData,
  });

export const useMyBorrowRequests = (params: PagingParams) =>
  useQuery({
    queryKey: ['borrow-requests', 'me', params],
    queryFn: () => borrowRequestsApi.listMine(params),
    placeholderData: keepPreviousData,
  });

export const useBorrowRequests = (params: BorrowRequestParams) =>
  useQuery({
    queryKey: ['borrow-requests', 'list', params],
    queryFn: () => borrowRequestsApi.list(params),
    placeholderData: keepPreviousData,
  });
