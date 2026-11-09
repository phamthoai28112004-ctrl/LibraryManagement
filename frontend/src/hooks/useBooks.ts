import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { booksApi } from '../api/booksApi';
import type { BookSearchParams } from '../types/books';

export const useBookSearch = (params: BookSearchParams) =>
  useQuery({
    queryKey: ['books', 'search', params],
    queryFn: () => booksApi.search(params),
    placeholderData: keepPreviousData,
  });

export const useTopBooks = (top: number) =>
  useQuery({
    queryKey: ['books', 'top', top],
    queryFn: () => booksApi.top(top),
  });

export const useBook = (id: number | undefined) =>
  useQuery({
    queryKey: ['books', 'detail', id],
    queryFn: () => booksApi.get(id as number),
    enabled: id !== undefined,
  });

export const useBookCopies = (id: number | undefined) =>
  useQuery({
    queryKey: ['books', 'copies', id],
    queryFn: () => booksApi.listCopies(id as number),
    enabled: id !== undefined,
  });
