export interface ApiErrorItem {
  field: string | null;
  message: string;
}

export interface ApiResponse<T> {
  success: boolean;
  message: string | null;
  data: T | null;
  errors: ApiErrorItem[] | null;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalItems: number;
}

export interface PagingParams {
  page?: number;
  pageSize?: number;
}
