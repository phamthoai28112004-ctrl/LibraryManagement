import { useCallback, useState } from 'react';

const DEFAULT_PAGE_SIZE = 20;

/** Trạng thái phân trang cho bảng dùng phân trang phía server. */
export function usePaging(defaultPageSize = DEFAULT_PAGE_SIZE) {
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(defaultPageSize);

  const reset = useCallback(() => setPage(1), []);

  const tablePagination = useCallback(
    (total: number | undefined) => ({
      current: page,
      pageSize,
      total: total ?? 0,
      showSizeChanger: true,
      pageSizeOptions: [10, 20, 50, 100],
      showTotal: (count: number) => `Tổng ${count} dòng`,
      onChange: (nextPage: number, nextSize: number) => {
        setPage(nextSize === pageSize ? nextPage : 1);
        setPageSize(nextSize);
      },
    }),
    [page, pageSize],
  );

  return { page, pageSize, reset, tablePagination };
}
