import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { authorsApi, categoriesApi, publishersApi } from '../api/catalogApi';
import type { CatalogParams } from '../types/catalog';

// Danh sách đầy đủ cho dropdown đổi rất ít nên giữ lâu hơn mặc định.
const DROPDOWN_STALE_TIME = 5 * 60_000;

export const useAllAuthors = () =>
  useQuery({
    queryKey: ['authors', 'all'],
    queryFn: () => authorsApi.list({ all: true }),
    select: (data) => data.items,
    staleTime: DROPDOWN_STALE_TIME,
  });

export const useAllCategories = () =>
  useQuery({
    queryKey: ['categories', 'all'],
    queryFn: () => categoriesApi.list({ all: true }),
    select: (data) => data.items,
    staleTime: DROPDOWN_STALE_TIME,
  });

export const useAllPublishers = () =>
  useQuery({
    queryKey: ['publishers', 'all'],
    queryFn: () => publishersApi.list({ all: true }),
    select: (data) => data.items,
    staleTime: DROPDOWN_STALE_TIME,
  });

export const useAuthors = (params: CatalogParams) =>
  useQuery({
    queryKey: ['authors', 'list', params],
    queryFn: () => authorsApi.list(params),
    placeholderData: keepPreviousData,
  });

export const useCategories = (params: CatalogParams) =>
  useQuery({
    queryKey: ['categories', 'list', params],
    queryFn: () => categoriesApi.list(params),
    placeholderData: keepPreviousData,
  });

export const usePublishers = (params: CatalogParams) =>
  useQuery({
    queryKey: ['publishers', 'list', params],
    queryFn: () => publishersApi.list(params),
    placeholderData: keepPreviousData,
  });
